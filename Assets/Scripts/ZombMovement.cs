using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
public class ZombMovement : NetworkBehaviour
{
    [Header("Hareket Ayarları")]
    public float moveSpeed = 3.5f;

    private Transform targetTransform;
    private float stoppingDistance = 3.0f;
    private bool isMoving = false;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    public override void OnNetworkSpawn()
    {
        rb.isKinematic = !IsServer;
        if (IsServer)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    public override void OnNetworkDespawn()
    {
        targetTransform = null;
        isMoving = false;
    }

    public void SetTarget(Transform newTarget)
    {
        if (!IsServer) return;

        targetTransform = newTarget;
        isMoving = true;

        if (targetTransform != null)
        {
            CenterBase centerBase = targetTransform.GetComponent<CenterBase>();
            if (centerBase != null)
            {
                stoppingDistance = centerBase.Radius;
            }

            Vector3 direction = (targetTransform.position - transform.position).normalized;
            direction.y = 0f;

            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer || !isMoving || targetTransform == null) return;

        Vector3 targetPosition = targetTransform.position;
        targetPosition.y = transform.position.y;

        Vector3 newPosition = Vector3.MoveTowards(rb.position, targetPosition, moveSpeed * Time.fixedDeltaTime);
        rb.MovePosition(newPosition);

        if (Vector3.Distance(rb.position, targetPosition) <= stoppingDistance)
        {
            ReachCenter();
        }
    }

    private void ReachCenter()
    {
        isMoving = false;

        Target myTargetComponent = GetComponent<Target>();
        if (myTargetComponent != null)
        {
            myTargetComponent.ReachCenter();
        }
        else
        {
            if (NetworkObject != null && NetworkObject.IsSpawned)
                NetworkObject.Despawn(false);
            gameObject.SetActive(false);
        }
    }
}