using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class Target : NetworkBehaviour
{
    [Header("Zombi/Hedef Özellikleri")]
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private int goldReward = 10;
    [SerializeField] private float damageToCenter = 10f;

    [Header("Hit Effect Settings")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;

    private NetworkVariable<float> currentHealth = new NetworkVariable<float>(
        50f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private bool isDead = false;
    private Color originalColor;
    private Coroutine flashCoroutine;

    private void Awake()
    {
        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<Renderer>();
        }

        if (targetRenderer != null)
        {
            originalColor = targetRenderer.material.color;
        }
    }

    public override void OnNetworkSpawn()
    {
        isDead = false;

        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }

        if (targetRenderer != null)
        {
            targetRenderer.material.color = originalColor;
        }
    }

    public void TakeDamage(float amount, ulong attackerClientId = ulong.MaxValue)
    {
        if (!IsServer || isDead || amount <= 0f) return;

        currentHealth.Value = Mathf.Clamp(currentHealth.Value - amount, 0f, maxHealth);
        TriggerHitFlashClientRpc();

        if (currentHealth.Value <= 0f)
        {
            isDead = true;
            DieServer(attackerClientId);
        }
    }

    [ClientRpc]
    private void TriggerHitFlashClientRpc()
    {
        if (targetRenderer == null || !gameObject.activeInHierarchy) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        targetRenderer.material.color = hitColor;
        yield return new WaitForSeconds(flashDuration);
        targetRenderer.material.color = originalColor;
    }

    private void DieServer(ulong attackerClientId)
    {
        if (attackerClientId != ulong.MaxValue &&
            NetworkManager.Singleton != null &&
            NetworkManager.Singleton.ConnectedClients.TryGetValue(attackerClientId, out NetworkClient client) &&
            client.PlayerObject != null)
        {
            PlayerEconomy economy = client.PlayerObject.GetComponent<PlayerEconomy>();
            if (economy != null)
            {
                economy.AddGold(goldReward);
            }
        }

        DespawnToPool();
    }

    public void ReachCenter()
    {
        if (!IsServer || isDead) return;

        isDead = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.DamageBase(damageToCenter);
        }

        DespawnToPool();
    }

    private void DespawnToPool()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }

        if (targetRenderer != null)
        {
            targetRenderer.material.color = originalColor;
        }

        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn(false);
        }

        gameObject.SetActive(false);
    }
}