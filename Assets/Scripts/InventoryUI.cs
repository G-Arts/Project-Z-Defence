using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }

    [System.Serializable]
    public struct SlotUI
    {
        public Image slotBackground;
        public Image weaponIcon;
        public TextMeshProUGUI ammoText;
    }

    [Header("Bağlantılar")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private SlotUI[] slots;

    [Header("Renk Ayarları")]
    [SerializeField] private Color normalColor = Color.gray;
    [SerializeField] private Color selectedColor = Color.yellow;

    private bool isSubscribed = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (playerInventory != null)
        {
            BindInventory(playerInventory);
        }
        else
        {
            TryBindLocalPlayerInventory();
        }
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        // Sahne senkronizasyonu veya geç spawn durumlarında yerel oyuncuyu otomatik yakala
        if (playerInventory == null)
        {
            TryBindLocalPlayerInventory();
        }
    }

    private void TryBindLocalPlayerInventory()
    {
        PlayerInventory[] inventories = FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None);
        foreach (PlayerInventory inv in inventories)
        {
            if (inv.IsSpawned && inv.IsOwner)
            {
                BindInventory(inv);
                break;
            }
        }
    }

    public void BindInventory(PlayerInventory inventory)
    {
        if (inventory == null) return;

        Unsubscribe();
        playerInventory = inventory;
        Subscribe();

        HandleSlotChanged(playerInventory.ActiveSlotIndex);
        playerInventory.NotifyWeaponDataChanged();
    }

    private void Subscribe()
    {
        if (playerInventory == null || isSubscribed) return;

        playerInventory.OnActiveSlotChanged += HandleSlotChanged;
        playerInventory.OnSlotDataChanged += HandleDataChanged;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (playerInventory == null || !isSubscribed) return;

        playerInventory.OnActiveSlotChanged -= HandleSlotChanged;
        playerInventory.OnSlotDataChanged -= HandleDataChanged;
        isSubscribed = false;
    }

    private void HandleSlotChanged(int activeIndex)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].slotBackground != null)
            {
                slots[i].slotBackground.color = (i == activeIndex) ? selectedColor : normalColor;
            }
        }
    }

    private void HandleDataChanged(int index, string ammoString, Sprite icon)
    {
        if (index < 0 || index >= slots.Length) return;

        if (slots[index].ammoText != null)
        {
            slots[index].ammoText.text = ammoString;
        }

        if (slots[index].weaponIcon != null)
        {
            if (icon != null)
            {
                slots[index].weaponIcon.gameObject.SetActive(true);
                slots[index].weaponIcon.sprite = icon;
            }
            else
            {
                // Silah olmayan slotlarda ikon kutusunu gizliyoruz
                slots[index].weaponIcon.gameObject.SetActive(false);
            }
        }
    }
}