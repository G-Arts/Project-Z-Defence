using System;
using UnityEngine;
using Unity.Netcode;

public class PlayerEconomy : NetworkBehaviour
{
    public NetworkVariable<int> Gold { get; } = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public event Action<int> OnGoldChanged;

    private bool uiInitialized = false;

    public override void OnNetworkSpawn()
    {
        Gold.OnValueChanged += HandleGoldChanged;
        uiInitialized = false;

        if (IsOwner)
        {
            TrySyncUI(Gold.Value);
        }
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner || uiInitialized) return;
        TrySyncUI(Gold.Value);
    }

    public override void OnNetworkDespawn()
    {
        Gold.OnValueChanged -= HandleGoldChanged;
    }

    public void AddGold(int amount)
    {
        if (!IsServer || amount <= 0) return;

        Gold.Value += amount;
    }

    public bool TrySpendGold(int amount)
    {
        if (!IsServer || amount <= 0) return false;
        if (Gold.Value < amount) return false;

        Gold.Value -= amount;
        return true;
    }

    private void TrySyncUI(int value)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateGoldUI(value);
            uiInitialized = true;
        }
    }

    private void HandleGoldChanged(int oldValue, int newValue)
    {
        OnGoldChanged?.Invoke(newValue);

        if (IsOwner && GameManager.Instance != null)
        {
            GameManager.Instance.UpdateGoldUI(newValue);
            uiInitialized = true;
        }
    }
}