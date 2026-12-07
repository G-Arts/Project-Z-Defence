using System;
using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class PlayerHealth : NetworkBehaviour
{
    [Header("Can ve Yeniden Doğma Ayarları")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnDelay = 10f;

    [Header("Görsel ve Fizik Referansları")]
    [SerializeField] private GameObject bodyMeshObject;
    [SerializeField] private GameObject gunHolderObject;
    [SerializeField] private CharacterController characterController;

    public NetworkVariable<float> CurrentHealth { get; } = new NetworkVariable<float>(
        100f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> IsDead { get; } = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public float MaxHealth => maxHealth;
    public float RespawnDelay => respawnDelay;
    public float LocalRespawnRemaining { get; private set; }

    public event Action<float, float> OnHealthChanged;
    public event Action<bool> OnDeathStateChanged;

    private PlayerMovement playerMovement;
    private ClientNetworkTransform playerNetworkTransform;
    private Coroutine respawnCoroutine;
    private Coroutine respawnTimerVisualCoroutine;

    private void Awake()
    {
        if (characterController == null) characterController = GetComponent<CharacterController>();
        playerMovement = GetComponent<PlayerMovement>();
        playerNetworkTransform = GetComponent<ClientNetworkTransform>();

        if (bodyMeshObject == null)
        {
            Transform body = transform.Find("BodyMesh");
            if (body != null) bodyMeshObject = body.gameObject;
        }

        if (gunHolderObject == null)
        {
            Transform gunHolder = transform.Find("GunHolder");
            if (gunHolder != null) gunHolderObject = gunHolder.gameObject;
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            CurrentHealth.Value = maxHealth;
            IsDead.Value = false;
        }

        CurrentHealth.OnValueChanged += HandleHealthChanged;
        IsDead.OnValueChanged += HandleDeadStateChanged;

        HandleHealthChanged(0f, CurrentHealth.Value);
        HandleDeadStateChanged(false, IsDead.Value);
    }

    public override void OnNetworkDespawn()
    {
        CurrentHealth.OnValueChanged -= HandleHealthChanged;
        IsDead.OnValueChanged -= HandleDeadStateChanged;

        if (respawnCoroutine != null)
        {
            StopCoroutine(respawnCoroutine);
            respawnCoroutine = null;
        }

        StopVisualCountdown();
    }

    public void TakeDamage(float amount)
    {
        if (!IsSpawned || !IsServer || IsDead.Value || amount <= 0f) return;

        CurrentHealth.Value = Mathf.Clamp(CurrentHealth.Value - amount, 0f, maxHealth);

        if (CurrentHealth.Value <= 0f)
        {
            DieServer();
        }
    }

    private void DieServer()
    {
        if (!IsServer || IsDead.Value) return;

        IsDead.Value = true;
        Debug.Log($"<color=red>[PlayerHealth]</color> Oyuncu {OwnerClientId} öldü! {respawnDelay} sn sonra yeniden doğacak.");
        respawnCoroutine = StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(respawnDelay);

        respawnCoroutine = null;
        if (!IsSpawned) yield break;

        Vector3 spawnPos = NetworkConnectionManager.Instance != null
            ? NetworkConnectionManager.Instance.GetSpawnPosition(OwnerClientId)
            : new Vector3(0f, 2f, 0f);

        RespawnClientRpc(spawnPos);
        CurrentHealth.Value = maxHealth;
        IsDead.Value = false;
        Debug.Log($"<color=green>[PlayerHealth]</color> Oyuncu {OwnerClientId} yeniden doğdu: {spawnPos}");
    }

    [ClientRpc]
    private void RespawnClientRpc(Vector3 spawnPos)
    {
        if (!IsOwner) return;

        if (characterController != null) characterController.enabled = false;
        if (playerNetworkTransform != null)
        {
            playerNetworkTransform.Teleport(spawnPos, transform.rotation, transform.localScale);
        }
        else
        {
            transform.position = spawnPos;
        }

        if (playerMovement != null) playerMovement.ResetVelocity();
        if (characterController != null) characterController.enabled = !IsDead.Value;
    }

    private void HandleHealthChanged(float oldValue, float newValue)
    {
        OnHealthChanged?.Invoke(newValue, maxHealth);
    }

    private void HandleDeadStateChanged(bool oldValue, bool newValue)
    {
        if (bodyMeshObject != null) bodyMeshObject.SetActive(!newValue);
        if (gunHolderObject != null) gunHolderObject.SetActive(!newValue);
        if (characterController != null) characterController.enabled = !newValue;

        StopVisualCountdown();

        if (IsOwner && newValue)
        {
            LocalRespawnRemaining = respawnDelay;
            respawnTimerVisualCoroutine = StartCoroutine(LocalRespawnCountdownRoutine());
        }
        else
        {
            LocalRespawnRemaining = 0f;
        }

        OnDeathStateChanged?.Invoke(newValue);
    }

    private void StopVisualCountdown()
    {
        if (respawnTimerVisualCoroutine != null)
        {
            StopCoroutine(respawnTimerVisualCoroutine);
            respawnTimerVisualCoroutine = null;
        }

        LocalRespawnRemaining = 0f;
    }

    private IEnumerator LocalRespawnCountdownRoutine()
    {
        while (LocalRespawnRemaining > 0f && IsDead.Value)
        {
            yield return null;
            LocalRespawnRemaining = Mathf.Max(0f, LocalRespawnRemaining - Time.deltaTime);
        }
    }

    private void OnGUI()
    {
        if (!IsSpawned || !IsOwner) return;

        GUI.Label(new Rect(15, Screen.height - 40, 220, 30),
            $"Can: {CurrentHealth.Value:F0} / {maxHealth:F0}", GUI.skin.box);

        if (IsDead.Value)
        {
            float w = 320f;
            float h = 60f;
            GUI.Box(new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h),
                $"ÖLDÜNÜZ!\nYeniden doğma: {Mathf.CeilToInt(LocalRespawnRemaining)} sn");
        }
    }
}