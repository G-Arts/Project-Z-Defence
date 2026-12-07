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
    [SerializeField] private SlotUI[] slots;

    [Header("Renk Ayarları")]
    [SerializeField] private Color normalColor = Color.gray;
    [SerializeField] private Color selectedColor = Color.yellow;

    private PlayerInventory playerInventory;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        PlayerInventory.LocalInventoryChanged += BindInventory;
        BindInventory(PlayerInventory.LocalInventory);
    }

    private void OnDisable()
    {
        PlayerInventory.LocalInventoryChanged -= BindInventory;
        Unsubscribe();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void BindInventory(PlayerInventory inventory)
    {
        Unsubscribe();

        if (inventory == null || !inventory.IsSpawned || !inventory.IsOwner)
        {
            HandleSlotChanged(-1);
            for (int i = 0; i < slots.Length; i++)
            {
                HandleDataChanged(i, "", null);
            }

            return;
        }

        playerInventory = inventory;
        playerInventory.OnActiveSlotChanged += HandleSlotChanged;
        playerInventory.OnSlotDataChanged += HandleDataChanged;

        HandleSlotChanged(playerInventory.ActiveSlotIndex);
        playerInventory.NotifyWeaponDataChanged();
    }

    private void Unsubscribe()
    {
        if (ReferenceEquals(playerInventory, null)) return;

        playerInventory.OnActiveSlotChanged -= HandleSlotChanged;
        playerInventory.OnSlotDataChanged -= HandleDataChanged;
        playerInventory = null;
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