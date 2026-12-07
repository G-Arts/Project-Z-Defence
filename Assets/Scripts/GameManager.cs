using UnityEngine;
using TMPro;
using Unity.Netcode;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Merkez (Base) Can Ayarları")]
    [SerializeField] private float maxBaseHealth = 500f;

    [Header("Oyun Kuralları")]
    [SerializeField] private bool defaultFriendlyFire = false;

    [Header("Performans Ayarları")]
    [SerializeField] private int targetFrameRate = 90;

    [Header("UI (Arayüz) Bağlantıları")]
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI goldText;

    private NetworkVariable<float> currentBaseHealth = new NetworkVariable<float>(
        500f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> isGameOver = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> friendlyFireEnabled = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public bool IsGameOver => isGameOver.Value;
    public bool IsFriendlyFireEnabled => friendlyFireEnabled.Value;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFrameRate;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            currentBaseHealth.Value = maxBaseHealth;
            isGameOver.Value = false;
            friendlyFireEnabled.Value = defaultFriendlyFire;
        }

        currentBaseHealth.OnValueChanged += HandleBaseHealthChanged;
        isGameOver.OnValueChanged += HandleGameOverChanged;

        UpdateBaseHealthUI(currentBaseHealth.Value);
    }

    public override void OnNetworkDespawn()
    {
        currentBaseHealth.OnValueChanged -= HandleBaseHealthChanged;
        isGameOver.OnValueChanged -= HandleGameOverChanged;
    }

    public void SetFriendlyFire(bool enabled)
    {
        if (!IsServer) return;
        friendlyFireEnabled.Value = enabled;
        Debug.Log($"<color=orange>[GameManager]</color> Friendly Fire: {(enabled ? "AÇIK" : "KAPALI")}");
    }

    // Merkeze hasar geldiğinde yalnızca sunucu üzerinde işlenir
    public void DamageBase(float amount)
    {
        if (!IsServer || isGameOver.Value || amount <= 0f) return;

        currentBaseHealth.Value = Mathf.Clamp(currentBaseHealth.Value - amount, 0f, maxBaseHealth);

        if (currentBaseHealth.Value <= 0f)
        {
            isGameOver.Value = true;
        }
    }

    public void UpdateGoldUI(int localPlayerGold)
    {
        if (goldText != null)
        {
            goldText.text = "Altın: " + localPlayerGold.ToString();
        }
    }

    private void HandleBaseHealthChanged(float oldValue, float newValue)
    {
        UpdateBaseHealthUI(newValue);
    }

    private void HandleGameOverChanged(bool oldValue, bool newValue)
    {
        if (newValue)
        {
            Debug.Log("Oyun Bitti! Merkez Yıkıldı.");
        }
    }

    private void UpdateBaseHealthUI(float healthValue)
    {
        if (healthText != null)
        {
            healthText.text = "Merkez Canı: " + healthValue.ToString("F0");
        }
    }
}