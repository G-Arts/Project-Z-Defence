using System.Collections;
using UnityEngine;

public abstract class WeaponBase : MonoBehaviour
{
    [Header("Temel Bilgiler")]
    public string weaponName;
    public WeaponRarity rarity = WeaponRarity.Common;
    public Sprite weaponIcon;
    public float damage = 20f;
    public float fireRate = 0.15f;
    public float impactForce = 30f;
    public float range = 50f;
    public bool isAutomatic = false;

    [Header("Mermi & Þarjör Yönetimi")]
    public int magazineSize = 30;
    public int currentAmmo;
    public int totalAmmoReserve;
    public float reloadTime = 2.0f;     // Þarjör deðiþtirme süresi
    public bool hasInfiniteAmmo = false;

    public bool isReloading { get; protected set; } = false; // Þarjör dolduruluyor mu?
    private Coroutine reloadCoroutine;

    [Header("Namlu Efekti")]
    [SerializeField] private ParticleSystem muzzleFlash;

    private float nextFireTime;
    private float nextShotRequestTime;

    [HideInInspector] public PlayerInventory ownerInventory;

    public Color GetRarityColor()
    {
        switch (rarity)
        {
            case WeaponRarity.Common: return Color.white;
            case WeaponRarity.Uncommon: return new Color(0.2f, 0.6f, 1f);
            case WeaponRarity.Rare: return new Color(1f, 0.2f, 0.2f);
            case WeaponRarity.Epic: return new Color(1f, 0.84f, 0f);
            case WeaponRarity.Legendary: return new Color(1f, 0.5f, 0f);
            default: return Color.white;
        }
    }

    public virtual void Initialize()
    {
        currentAmmo = magazineSize;
    }

    public bool CanSendShotRequest()
    {
        if (!isAutomatic) return true;
        if (Time.time < nextShotRequestTime) return false;

        // Sample held fire more often than the server's shot interval to tolerate packet timing.
        nextShotRequestTime = Time.time + Mathf.Max(0.01f, fireRate * 0.5f);
        return true;
    }

    public bool HasMuzzleFlash => muzzleFlash != null;

    public void PlayMuzzleFlash()
    {
        if (muzzleFlash != null && muzzleFlash.gameObject.activeInHierarchy)
        {
            muzzleFlash.Emit(1);
        }
    }

    public void Shoot(Vector3 aimDirection)
    {
        if (ownerInventory == null || !ownerInventory.IsServer) return;
        if (isReloading || currentAmmo <= 0 || Time.time < nextFireTime) return;

        nextFireTime = Time.time + fireRate;
        currentAmmo--;
        Fire(aimDirection);
        ownerInventory.PublishAmmo(this);
        ownerInventory.PublishShotEffect(this);
    }

    protected abstract void Fire(Vector3 aimDirection);

    public virtual void Reload()
    {
        if (ownerInventory == null || !ownerInventory.IsServer) return;
        if (isReloading || currentAmmo >= magazineSize)
            return;

        if (!hasInfiniteAmmo && totalAmmoReserve <= 0)
            return;

        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
        }

        reloadCoroutine = StartCoroutine(ReloadRoutine());
    }

    protected virtual IEnumerator ReloadRoutine()
    {
        isReloading = true;
        Debug.Log($"<color=yellow>[{weaponName}]</color> Þarjör deðiþtiriliyor... ({reloadTime} sn)");

        yield return new WaitForSeconds(reloadTime);

        if (hasInfiniteAmmo)
        {
            currentAmmo = magazineSize;
        }
        else
        {
            int bulletsNeeded = magazineSize - currentAmmo;
            int bulletsToReload = Mathf.Min(bulletsNeeded, totalAmmoReserve);
            currentAmmo += bulletsToReload;
            totalAmmoReserve -= bulletsToReload;
        }

        reloadCoroutine = null;
        isReloading = false;
        Debug.Log($"<color=green>[{weaponName}]</color> Þarjör yenilendi! Kalan: {currentAmmo} / {totalAmmoReserve}");

        if (ownerInventory != null)
        {
            ownerInventory.PublishAmmo(this);
        }
    }

    public virtual void Equip()
    {
        gameObject.SetActive(true);
    }

    public virtual void Unequip()
    {
        CancelReload();
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        CancelReload();
    }

    private void CancelReload()
    {
        if (reloadCoroutine == null) return;

        StopCoroutine(reloadCoroutine);
        reloadCoroutine = null;
        isReloading = false;
    }
}
