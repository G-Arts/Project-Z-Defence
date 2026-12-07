using UnityEngine;

public class Shotgun : WeaponBase
{
    [Header("Pompalı Tüfek Ayarları")]
    [SerializeField] protected int pelletCount = 5;
    [SerializeField] protected float spreadAngle = 6f;
    [SerializeField] protected LayerMask hitMask = ~0;
    [SerializeField] protected Transform firePoint;

    protected override void Fire(Vector3 aimDirection)
    {
        Transform shootOrigin = firePoint != null ? firePoint : transform;
        ownerInventory.ResolveShot(
            ownerInventory.PlayerCamera.transform.position,
            aimDirection,
            shootOrigin.position,
            damage,
            range,
            impactForce,
            hitMask.value,
            pelletCount,
            spreadAngle);
    }
}