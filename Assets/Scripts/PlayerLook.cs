using UnityEngine;
using Unity.Netcode;

public class PlayerLook : NetworkBehaviour
{
    [Header("Hassasiyet Ayarları")]
    [SerializeField] private float mouseSensitivity = 15f;

    [Header("Referanslar")]
    [SerializeField] private Transform playerBody;
    [SerializeField] private Transform GunHolder;

    private float xRotation = 0f;
    private Camera playerCamera;
    private AudioListener audioListener;

    private NetworkVariable<float> syncedXRotation = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private void Awake()
    {
        playerCamera = GetComponent<Camera>();
        audioListener = GetComponent<AudioListener>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            if (playerCamera != null) playerCamera.enabled = true;
            if (audioListener != null) audioListener.enabled = true;

            if (NetworkConnectionManager.Instance != null)
            {
                NetworkConnectionManager.Instance.SetLobbyCameraActive(false);
            }

            SetCursorLock(true);
        }
        else
        {
            if (playerCamera != null) playerCamera.enabled = false;
            if (audioListener != null) audioListener.enabled = false;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            SetCursorLock(false);

            if (NetworkConnectionManager.Instance != null)
            {
                NetworkConnectionManager.Instance.SetLobbyCameraActive(true);
            }
        }
    }

    public void ToggleCursorLock()
    {
        SetCursorLock(Cursor.lockState != CursorLockMode.Locked);
    }

    public void SetCursorLock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void Update()
    {
        if (!IsSpawned || IsOwner) return;

        Quaternion remoteRot = Quaternion.Euler(syncedXRotation.Value, 0f, 0f);
        transform.localRotation = remoteRot;
        if (GunHolder != null)
        {
            GunHolder.localRotation = remoteRot;
        }
    }

    public void ProcessLook(Vector2 lookInput)
    {
        if (!IsOwner) return;

        float mouseX = lookInput.x * mouseSensitivity * Time.deltaTime;
        float mouseY = lookInput.y * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        Quaternion rot = Quaternion.Euler(xRotation, 0f, 0f);
        transform.localRotation = rot;
        if (GunHolder != null)
        {
            GunHolder.localRotation = rot;
        }

        if (Mathf.Abs(xRotation - syncedXRotation.Value) > 0.5f)
        {
            syncedXRotation.Value = xRotation;
        }

        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }
}