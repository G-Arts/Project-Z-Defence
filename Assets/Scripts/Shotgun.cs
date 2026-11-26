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
        Camera mainCam = Camera.main;
        if (mainCam == null) return;

        Vector3 rayOrigin = mainCam.transform.position;
        Vector3 rayDirection = mainCam.transform.forward;

        // Ekran merkezinden hedef noktasını belirle
        Vector3 targetPoint;
        if (Physics.Raycast(rayOrigin, rayDirection, out RaycastHit screenCenterHit, range, hitMask))
        {
            targetPoint = screenCenterHit.point;
        }
        else
        {
            targetPoint = rayOrigin + (rayDirection * range);
        }

        Transform shootOrigin = firePoint != null ? firePoint : transform;

        // Her saçma için ayrı raycast at
        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 directionToTarget = (targetPoint - shootOrigin.position).normalized;

            // Rastgele sapma uygula
            Vector2 randomSpread = Random.insideUnitCircle * spreadAngle;
            Quaternion spreadRotation = Quaternion.Euler(randomSpread.y, randomSpread.x, 0f);
            Vector3 spreadDirection = spreadRotation * directionToTarget;

            if (Physics.Raycast(shootOrigin.position, spreadDirection, out RaycastHit shotHit, range, hitMask))
            {
                Debug.Log($"[{weaponName}] Saçma #{i + 1} vurulan obje: {shotHit.collider.name}");

                Target enemyTarget = shotHit.collider.GetComponent<Target>();
                if (enemyTarget != null)
                {
                    enemyTarget.TakeDamage(damage);
                }

                if (shotHit.rigidbody != null)
                {
                    shotHit.rigidbody.AddForce(-shotHit.normal * impactForce, ForceMode.Impulse);
                }
            }
        }
    }
}