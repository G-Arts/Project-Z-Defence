using UnityEngine;

public class StandardRaycastWeapon : WeaponBase
{
    [Header("Raycast Silah Ayarları")]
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
            1,
            0f);
    }
}