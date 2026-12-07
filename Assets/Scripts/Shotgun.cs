using UnityEngine;

public class Shotgun : WeaponBase
{
    [Header("Pompalı Tüfek Ayarları")]
    [SerializeField] protected int pelletCount = 5;
    [SerializeField] protected float spreadAngle = 6f;
    [SerializeField] protected LayerMask hitMask = ~0;
    [SerializeField] protected Transform firePoint;

    public override void Shoot()
    {
        if (isReloading || Time.time < nextFireTime) return;

        if (currentAmmo <= 0)
        {
            Debug.Log($"[{weaponName}] Şarjör bitti! R tuşuna basarak şarjör değiştirin.");
            return;
        }

        nextFireTime = Time.time + fireRate;
        currentAmmo--;

        if (ownerInventory != null)
        {
            ownerInventory.NotifyWeaponDataChanged();
        }

        PerformShotgunBlast();
    }

    protected virtual void PerformShotgunBlast()
    {
        Camera playerCam = (ownerInventory != null && ownerInventory.PlayerCamera != null)
            ? ownerInventory.PlayerCamera
            : Camera.main;

        if (playerCam == null || ownerInventory == null) return;

        Transform shootOrigin = firePoint != null ? firePoint : transform;
        ownerInventory.FireRaycastServerRpc(
            playerCam.transform.position,
            playerCam.transform.forward,
            shootOrigin.position,
            damage,
            range,
            impactForce,
            hitMask.value,
            pelletCount,
            spreadAngle);
    }
}