using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerInputHandler : NetworkBehaviour
{
    [Header("Bileşen Bağlantıları")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerLook look;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Input Ayarları")]
    [SerializeField] private float scrollSensitivityThreshold = 0.1f;

    private void Awake()
    {
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (look == null) look = GetComponentInChildren<PlayerLook>(true);
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        if (playerHealth == null) playerHealth = GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        if (!IsOwner) return;

        // Tab tuşu ile fare imlecini serbest bırak / kilitle (Test UI ve menüler için)
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && look != null)
        {
            look.ToggleCursorLock();
        }

        if (playerHealth != null && playerHealth.IsDead.Value)
        {
            if (movement != null)
            {
                movement.SetMoveInput(Vector2.zero);
                movement.SetSprinting(false);
            }
            return;
        }

        HandleMovementInput();
        HandleLookInput();
        HandleWeaponInput();
        HandleSlotInput();
    }

    private void HandleMovementInput()
    {
        if (movement == null) return;

        Vector2 moveInput = Vector2.zero;
        if (Keyboard.current != null)
        {
            float x = 0f;
            float y = 0f;
            if (Keyboard.current.wKey.isPressed) y += 1f;
            if (Keyboard.current.sKey.isPressed) y -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.aKey.isPressed) x -= 1f;
            moveInput = new Vector2(x, y).normalized;
        }

        movement.SetMoveInput(moveInput);

        bool isSprinting = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        movement.SetSprinting(isSprinting);

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            movement.RequestJump();
        }
    }

    private void HandleLookInput()
    {
        if (look == null || Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 lookDelta = Mouse.current.delta.ReadValue();
        look.ProcessLook(lookDelta);
    }

    private void HandleWeaponInput()
    {
        if (inventory == null || Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        WeaponBase activeWeapon = inventory.GetActiveWeapon();
        if (activeWeapon != null)
        {
            bool wantsToShoot = activeWeapon.isAutomatic
                ? Mouse.current.leftButton.isPressed
                : Mouse.current.leftButton.wasPressedThisFrame;

            if (wantsToShoot)
            {
                inventory.ExecuteShoot();
            }
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            inventory.ExecuteReload();
        }
    }

    private void HandleSlotInput()
    {
        if (inventory == null) return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) inventory.SwitchSlot(0);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) inventory.SwitchSlot(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) inventory.SwitchSlot(2);
            if (Keyboard.current.digit4Key.wasPressedThisFrame) inventory.SwitchSlot(3);
            if (Keyboard.current.digit5Key.wasPressedThisFrame) inventory.SwitchSlot(4);
        }

        if (Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;

            if (scrollY > scrollSensitivityThreshold)
            {
                inventory.NextSlot();
            }
            else if (scrollY < -scrollSensitivityThreshold)
            {
                inventory.PreviousSlot();
            }
        }
    }
}