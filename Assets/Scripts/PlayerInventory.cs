using UnityEngine;
using System;
using Unity.Netcode;

public class PlayerInventory : NetworkBehaviour
{
    [Header("Envanter Ayarları")]
    [SerializeField] private int maxSlots = 5;
    [SerializeField] private Transform weaponHolderTransform;
    [SerializeField] private Transform dropPoint;
    [SerializeField] private Camera playerCamera;

    [Header("Başlangıç Silahları (Opsiyonel)")]
    [SerializeField] private WeaponData startingWeaponData;
    [SerializeField] private WeaponData secondaryStartingWeaponData;

    private WeaponBase[] weaponSlots;
    private GameObject[] instantiatedWeaponObjects;
    private int activeSlotIndex = 0;
    private PlayerHealth playerHealth;

    private readonly NetworkVariable<int> syncedActiveSlotIndex = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public int ActiveSlotIndex => activeSlotIndex;
    public Camera PlayerCamera => playerCamera;
    private bool CanUseWeapon => IsSpawned && (playerHealth == null || !playerHealth.IsDead.Value);

    public static PlayerInventory LocalInventory { get; private set; }
    public static event Action<PlayerInventory> LocalInventoryChanged;

    public event Action<int> OnActiveSlotChanged;
    public event Action<int, string, Sprite> OnSlotDataChanged;

    private void Awake()
    {
        weaponSlots = new WeaponBase[maxSlots];
        instantiatedWeaponObjects = new GameObject[maxSlots];
        playerHealth = GetComponent<PlayerHealth>();

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>(true);
        }
    }

    public override void OnNetworkSpawn()
    {
        if (startingWeaponData != null)
        {
            SpawnAndAddWeapon(startingWeaponData);
        }

        if (secondaryStartingWeaponData != null)
        {
            SpawnAndAddWeapon(secondaryStartingWeaponData);
        }

        syncedActiveSlotIndex.OnValueChanged += HandleActiveSlotChanged;
        ApplyActiveSlot(syncedActiveSlotIndex.Value);

        if (IsOwner)
        {
            LocalInventory = this;
            LocalInventoryChanged?.Invoke(this);
        }
    }

    public override void OnNetworkDespawn()
    {
        syncedActiveSlotIndex.OnValueChanged -= HandleActiveSlotChanged;

        if (LocalInventory == this)
        {
            LocalInventory = null;
            LocalInventoryChanged?.Invoke(null);
        }
    }

    public WeaponBase GetActiveWeapon()
    {
        return weaponSlots[activeSlotIndex];
    }

    public void ExecuteShoot()
    {
        if (!IsOwner || !CanUseWeapon || playerCamera == null) return;

        WeaponBase weapon = GetActiveWeapon();
        if (weapon == null) return;

        Vector3 aimDirection = playerCamera.transform.forward;
        if (IsServer)
        {
            TryShootOnServer(activeSlotIndex, aimDirection);
        }
        else if (weapon.CanSendShotRequest())
        {
            ShootServerRpc(activeSlotIndex, aimDirection);
        }
    }

    public void ExecuteReload()
    {
        if (!IsOwner || !CanUseWeapon || GetActiveWeapon() == null) return;

        if (IsServer)
        {
            TryReloadOnServer(activeSlotIndex);
        }
        else
        {
            ReloadServerRpc(activeSlotIndex);
        }
    }

    [ServerRpc]
    private void ShootServerRpc(int slotIndex, Vector3 aimDirection)
    {
        TryShootOnServer(slotIndex, aimDirection);
    }

    private void TryShootOnServer(int slotIndex, Vector3 aimDirection)
    {
        if (!CanUseWeapon || slotIndex != activeSlotIndex || playerCamera == null) return;

        float squaredLength = aimDirection.sqrMagnitude;
        if (!(squaredLength > 0.5f && squaredLength < 1.5f)) return;

        GetActiveWeapon()?.Shoot(aimDirection.normalized);
    }

    [ServerRpc]
    private void ReloadServerRpc(int slotIndex)
    {
        TryReloadOnServer(slotIndex);
    }

    private void TryReloadOnServer(int slotIndex)
    {
        if (!CanUseWeapon || slotIndex != activeSlotIndex) return;

        GetActiveWeapon()?.Reload();
    }

    public void PublishShotEffect(WeaponBase weapon)
    {
        if (!IsServer || !IsSpawned || GetActiveWeapon() != weapon || !weapon.HasMuzzleFlash) return;

        PlayMuzzleFlashClientRpc(activeSlotIndex);
    }

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    private void PlayMuzzleFlashClientRpc(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= maxSlots) return;

        WeaponBase weapon = weaponSlots[slotIndex];
        if (weapon != null)
        {
            weapon.PlayMuzzleFlash();
        }
    }

    public void PublishAmmo(WeaponBase weapon)
    {
        if (!IsServer || !CanUseWeapon || GetActiveWeapon() != weapon) return;

        if (IsOwner)
        {
            NotifySlotDataChanged(activeSlotIndex);
        }
        else
        {
            UpdateAmmoRpc(activeSlotIndex, weapon.currentAmmo, weapon.totalAmmoReserve);
        }
    }

    [Rpc(SendTo.Owner)]
    private void UpdateAmmoRpc(int slotIndex, int currentAmmo, int totalAmmoReserve, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != Unity.Netcode.NetworkManager.ServerClientId ||
            slotIndex < 0 || slotIndex >= maxSlots) return;

        WeaponBase weapon = weaponSlots[slotIndex];
        if (weapon == null) return;

        weapon.currentAmmo = currentAmmo;
        weapon.totalAmmoReserve = totalAmmoReserve;
        NotifySlotDataChanged(slotIndex);
    }

    public void NextSlot()
    {
        int nextIndex = (activeSlotIndex + 1) % maxSlots;
        SwitchSlot(nextIndex);
    }

    public void PreviousSlot()
    {
        int prevIndex = (activeSlotIndex - 1 + maxSlots) % maxSlots;
        SwitchSlot(prevIndex);
    }

    public void SwitchSlot(int index)
    {
        if (!IsSpawned || !IsOwner || index < 0 || index >= maxSlots || index == activeSlotIndex) return;

        ApplyActiveSlot(index);

        if (IsServer)
        {
            syncedActiveSlotIndex.Value = index;
        }
        else
        {
            SelectSlotServerRpc(index);
        }
    }

    [ServerRpc]
    private void SelectSlotServerRpc(int index)
    {
        if (index < 0 || index >= maxSlots) return;

        syncedActiveSlotIndex.Value = index;
    }

    private void HandleActiveSlotChanged(int previousIndex, int newIndex)
    {
        if (!IsOwner)
        {
            ApplyActiveSlot(newIndex);
        }
    }

    private void ApplyActiveSlot(int index)
    {
        if (index == activeSlotIndex) return;

        if (weaponSlots[activeSlotIndex] != null)
        {
            weaponSlots[activeSlotIndex].Unequip();
        }

        activeSlotIndex = index;

        if (weaponSlots[activeSlotIndex] != null)
        {
            weaponSlots[activeSlotIndex].Equip();
        }

        OnActiveSlotChanged?.Invoke(activeSlotIndex);
        NotifyWeaponDataChanged();
    }

    public void ResolveShot(
        Vector3 camPos,
        Vector3 camForward,
        Vector3 firePointPos,
        float damage,
        float range,
        float impactForce,
        int hitMaskValue,
        int pelletCount,
        float spreadAngle)
    {
        if (!IsServer || !CanUseWeapon) return;

        LayerMask mask = hitMaskValue;
        Vector3 targetPoint;

        if (FindClosestHitIgnoringSelf(camPos, camForward, range, mask, out RaycastHit screenCenterHit))
        {
            targetPoint = screenCenterHit.point;
        }
        else
        {
            targetPoint = camPos + (camForward * range);
        }

        Vector3 baseDirection = (targetPoint - firePointPos).normalized;
        int shots = Mathf.Max(1, pelletCount);

        for (int i = 0; i < shots; i++)
        {
            Vector3 shotDirection = baseDirection;
            if (spreadAngle > 0f)
            {
                Vector2 randomSpread = UnityEngine.Random.insideUnitCircle * spreadAngle;
                Quaternion spreadRot = Quaternion.Euler(randomSpread.y, randomSpread.x, 0f);
                shotDirection = spreadRot * baseDirection;
            }

            if (FindClosestHitIgnoringSelf(firePointPos, shotDirection, range, mask, out RaycastHit shotHit))
            {
                Target enemyTarget = shotHit.collider.GetComponentInParent<Target>();
                if (enemyTarget != null)
                {
                    enemyTarget.TakeDamage(damage, OwnerClientId);
                }
                else
                {
                    PlayerHealth otherPlayer = shotHit.collider.GetComponentInParent<PlayerHealth>();
                    if (otherPlayer != null && otherPlayer != playerHealth &&
                        GameManager.Instance != null && GameManager.Instance.IsFriendlyFireEnabled)
                    {
                        otherPlayer.TakeDamage(damage);
                    }
                }

                if (shotHit.rigidbody != null)
                {
                    shotHit.rigidbody.AddForce(-shotHit.normal * impactForce, ForceMode.Impulse);
                }
            }
        }
    }

    private bool FindClosestHitIgnoringSelf(Vector3 origin, Vector3 direction, float maxDistance, LayerMask mask, out RaycastHit closestHit)
    {
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, maxDistance, mask);
        closestHit = default;
        float minDistance = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.distance < minDistance)
            {
                minDistance = hit.distance;
                closestHit = hit;
                found = true;
            }
        }

        return found;
    }

    public bool SpawnAndAddWeapon(WeaponData data)
    {
        for (int i = 0; i < maxSlots; i++)
        {
            if (weaponSlots[i] == null)
            {
                GameObject weaponObj = Instantiate(data.weaponPrefab, weaponHolderTransform, false);

                weaponObj.transform.localPosition = Vector3.zero;
                weaponObj.transform.localRotation = Quaternion.identity;
                weaponObj.transform.localScale = Vector3.one;

                WeaponBase weaponComponent = weaponObj.GetComponent<WeaponBase>();
                if (weaponComponent != null)
                {
                    weaponComponent.weaponName = data.weaponName;
                    weaponComponent.rarity = data.rarity;
                    weaponComponent.weaponIcon = data.weaponIcon;
                    weaponComponent.damage = data.damage;
                    weaponComponent.fireRate = data.fireRate;
                    weaponComponent.impactForce = data.impactForce;
                    weaponComponent.range = data.range;
                    weaponComponent.magazineSize = data.magazineSize;
                    weaponComponent.totalAmmoReserve = data.totalAmmoReserve;
                    weaponComponent.reloadTime = data.reloadTime;
                    weaponComponent.isAutomatic = data.isAutomatic;
                    weaponComponent.hasInfiniteAmmo = data.hasInfiniteAmmo;

                    weaponComponent.ownerInventory = this;
                    weaponComponent.Initialize();
                }

                weaponSlots[i] = weaponComponent;
                instantiatedWeaponObjects[i] = weaponObj;

                if (i == activeSlotIndex)
                {
                    weaponComponent.Equip();
                }
                else
                {
                    weaponComponent.Unequip();
                }

                NotifyWeaponDataChanged();
                return true;
            }
        }

        Debug.Log("Envanter tamamen dolu!");
        return false;
    }

    public void NotifyWeaponDataChanged()
    {
        for (int i = 0; i < maxSlots; i++)
        {
            NotifySlotDataChanged(i);
        }
    }

    private void NotifySlotDataChanged(int index)
    {
        if (OnSlotDataChanged == null) return;

        WeaponBase weapon = weaponSlots[index];
        if (weapon == null)
        {
            OnSlotDataChanged.Invoke(index, "", null);
            return;
        }

        string ammo = weapon.hasInfiniteAmmo ? "∞" : $"{weapon.currentAmmo} / {weapon.totalAmmoReserve}";
        OnSlotDataChanged.Invoke(index, ammo, weapon.weaponIcon);
    }
}
