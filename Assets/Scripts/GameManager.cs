using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Merkez (Base) Can Ayarlar�")]
    [SerializeField] private float maxBaseHealth = 500f; // Inspector'dan kolayca ayarlanabilir
    private float currentBaseHealth;

    [Header("Para (Alt�n) Ayarlar�")]
    [SerializeField] private int totalGold = 0;

    [Header("UI (Aray�z) Ba�lant�lar�")]
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI goldText;

    [Header("Performans Ayarları")]
    [SerializeField] private int targetFrameRate = 90;

    private bool isGameOver = false;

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

        currentBaseHealth = maxBaseHealth;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFrameRate;
    }

    void Start()
    {
        UpdateUI();
    }

    // Merkeze hasar geldi�inde buras� tetiklenir
    public void DamageBase(float amount)
    {
        if (isGameOver) return;

        currentBaseHealth -= amount;
        currentBaseHealth = Mathf.Clamp(currentBaseHealth, 0f, maxBaseHealth);

        UpdateUI();

        if (currentBaseHealth <= 0f)
        {
            GameOver();
        }
    }

    // Alt�n ekleme fonksiyonu
    public void AddGold(int amount)
    {
        totalGold += amount;
        UpdateUI();
    }

    void UpdateUI()
    {
        if (healthText != null)
        {
            healthText.text = "Merkez Can�: " + currentBaseHealth.ToString("F0");
        }

        if (goldText != null)
        {
            goldText.text = "Alt�n: " + totalGold.ToString();
        }
    }

    private void GameOver()
    {
        isGameOver = true;
        Debug.Log("Oyun Bitti! Merkez Y�k�ld�.");

        // �leride buraya Game Over Paneli a�ma, zaman� durdurma vb. ekleyebilirsin
        // Time.timeScale = 0f;
    }
}