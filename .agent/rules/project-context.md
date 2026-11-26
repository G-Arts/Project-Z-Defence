1. PROJE GENEL BAKIŞI
Motor ve Dil: Unity 6 (URP / Standart 3D) — C#

Oyun Türü: 3D First-Person (FPS) Zombi Hayatta Kalma ve Üs Savunma (Base Defense).

Temel Oyun Döngüsü: Düşmanlar (Zombiler) haritadaki merkez üsse doğru ilerler. Oyuncu düşmanları vurarak altın kazanır (GameManager), kazandığı altınlarla yeni silahlar (Mystery Box / Silah Kutusu) açar ve artan dalgalara karşı hayatta kalmaya çalışır.

Kamera ve Perspektif: Birinci şahıs (FPS) kamera açısı; ekran merkezinden namlu ucuna hibrit Raycast hedefleme sistemi.

2. MİMARİ VE TEKNİK STANDARTLAR
Girdi Sistemi (New Input System): UnityEngine.InputSystem (Keyboard.current, Mouse.current) kullanılır. Tüm klavye ve fare okumaları yalnızca PlayerInputHandler.cs içerisinde yapılır. Silah, envanter, hareket veya kamera script'lerinin içinde doğrudan tuş/fare dinlemesi yapılmaz.

UI Haberleşme Yapısı (Event-Driven): UI katmanı oyun mantığından tamamen izoledir. PlayerInventory, C# System.Action event'leri (OnActiveSlotChanged, OnSlotDataChanged) yayınlar; InventoryUI bu event'lere abone olarak arayüzü günceller.

Veri Odaklı Silah Mimarisi: Silah istatistikleri ScriptableObject (WeaponData) kartlarında tutulur; davranışlar ise WeaponBase soyut sınıfından kalıtımla türetilir.

Klasör ve Kodlama Standartları:

Klasör Yapısı: Assets/Scripts/ (Core, Player, Weapons, UI, Enemies), Assets/ScriptableObjects/Weapons/, Assets/Prefabs/.

İsimlendirme: Sınıflar, metotlar ve public alanlar PascalCase, private/serialized alanlar camelCase İngilizce isimlendirilir; Inspector başlıkları ([Header]) ve debug logları Türkçe olabilir.

Zamanlayıcılar için Update() içinde sayaç tutmak yerine Coroutine (IEnumerator) yapısı tercih edilir.

3. TAMAMLANAN SİSTEMLER VE SINIFLAR
Oyuncu ve Girdi Katmanı
PlayerInputHandler.cs: Oyuncunun tek girdi merkezidir. Update() içinde WASD, Left Shift, Space, Fare Delta, Sol Tık (otomatik için isPressed, yarı otomatik için wasPressedThisFrame), R (Reload), 1-5 slot tuşları ve Fare Scroll girdilerini okuyarak ilgili bileşenlerin metotlarını çağırır.

PlayerMovement.cs: [RequireComponent(typeof(CharacterController))] gerektirir. Yürüme, koşma (sprintSpeed), dayanıklılık (Stamina tüketimi/yenilenmesi), yerçekimi, zıplama ve Physics.CheckSphere ile zemin kontrolü yapar. Girdileri SetMoveInput(Vector2), SetSprinting(bool) ve RequestJump() metotlarıyla alır.

PlayerLook.cs: ProcessLook(Vector2) metodu ile dikey bakış açısını (xRotation, -90 ile +90 derece arası sınırlı) hem kameraya hem de GunHolder objesine uygular; yatay dönüşü playerBody üzerinde gerçekleştirir.

Silah ve Envanter Katmanı
WeaponData.cs (ScriptableObject): Menü yolu Weapon System/Weapon Data. Alanlar: weaponName, rarity (WeaponRarity enum: Common, Uncommon, Rare, Epic, Legendary), weaponIcon (Sprite), weaponPrefab, damage, fireRate, impactForce, range, isAutomatic, magazineSize, totalAmmoReserve, reloadTime, hasInfiniteAmmo.

WeaponBase.cs (abstract MonoBehaviour): Tüm silahların ata sınıfıdır. Şarjör/yedek mermi takibini, Reload() ve ReloadRoutine() coroutine zamanlayıcısını, isReloading kilidini, Equip() / Unequip() durumlarını ve GetRarityColor() renk dönüşümünü yönetir. Shoot() metodu abstract olarak tanımlıdır.

StandardRaycastWeapon.cs (WeaponBase alt sınıfı): Tek mermi atan hitscan silahlar (Tabanca, Otomatik Tüfek, SMG, Sniper) için ortak sınıftır. PerformHybridShootRaycast() metodu ile önce Camera.main merkezinden hedef noktasını bulur, ardından firePoint noktasından o hedefe fiziksel Raycast atarak Target.TakeDamage() ve Rigidbody.AddForce() uygular.

Pistol.cs: Mevcut tabanca prefab referanslarını korumak için StandardRaycastWeapon sınıfından türetilmiş boş alt sınıftır (public class Pistol : StandardRaycastWeapon { }).

Shotgun.cs (WeaponBase alt sınıfı): Tek atışta 1 mermi harcar; pelletCount (varsayılan 8) adet saçmayı spreadAngle (varsayılan 6 derece) konisi içinde rastgele sapmalarla Raycast olarak fırlatır.

PlayerInventory.cs: maxSlots = 5 kapasiteli silah dizisini (weaponSlots[]) yönetir. SpawnAndAddWeapon(WeaponData) ile silah prefab'ini weaponHolderTransform altında üretir ve WeaponData verilerini WeaponBase bileşenine kopyalar. SwitchSlot(int), NextSlot(), PreviousSlot(), ExecuteShoot(), ExecuteReload() ve tüm 5 slotu UI'a bildiren NotifyWeaponDataChanged() metotlarını barındırır.

InventoryUI.cs: PlayerInventory event'lerini dinler. Aktif slotun arka plan rengini (selectedColor / normalColor) değiştirir, TextMeshProUGUI üzerinden mermi bilgisini (currentAmmo / totalAmmoReserve veya ∞) yazar ve boş slotlarda ikon objesini gizler.

Düşman ve Ekonomi Katmanı
Target.cs & GameManager.cs: Zombi can değerini (maxHealth), hasar anında kısa süreli beyaz parlama geri bildirimini, ölüm (Die()) ve merkez üsse ulaşma (ReachCenter()) durumlarını yönetir. Zombi öldüğünde GameManager üzerinden oyuncuya altın kazandırır.

4. SAHNE VE PREFAB KURULUMU
Oyuncu (Player) Hiyerarşisi
Karakter fiziği, görsel beden ve silah ölçeklerinin bozulmaması için hiyerarşi şu şekilde yapılandırılmıştır:

Plaintext
Player (Scale: 1, 1, 1 | CharacterController, PlayerInputHandler, PlayerMovement, PlayerLook, PlayerInventory)
 ├── BodyMesh (Scale: 1, 2, 1 | Sadece görsel MeshRenderer — BoxCollider YOK)
 ├── Main Camera (Player'ın doğrudan çocuğu | Göz hizası yüksekliğinde, PlayerLook bağlı)
 ├── GunHolder (Player'ın doğrudan çocuğu, Scale: 1, 1, 1 | Silah prefab'lerinin spawn noktası)
 └── GroundCheck (CharacterController taban hizasında | Zemin kontrol noktası)
Kritik Inspector Referansları ve Prefab Kuralları
CharacterController: Height: 2, Radius: 0.5, Center: (0, 0, 0) olarak ayarlıdır (ekstra BoxCollider bulunmaz).

Silah Prefab'leri: Kök objenin Scale değeri (1, 1, 1) olmalıdır. Görsel alt mesh'lerin üzerindeki BoxCollider bileşenleri silinmelidir (silahın kendi namlusunu vurmasını önlemek için). Namlu ucunda boş bir FirePoint çocuğu bulunmalı ve silah script'indeki firePoint alanına atanmalıdır.

InventoryUI: Inspector'da playerInventory referansı sahnedeki Player objesine, slots dizisi (5 eleman) ise Canvas üzerindeki slot UI elemanlarına (slotBackground, weaponIcon, ammoText) bağlı olmalıdır.

5. ÇÖZÜLEN KRİTİK HATALAR VE KISITLAR (DO NOT BREAK)
Girdi İzolasyonu: WeaponBase, StandardRaycastWeapon, Shotgun veya PlayerInventory içine asla Update() veya InputSystem kodu ekleme. Tüm girdiler PlayerInputHandler üzerinden akmalıdır.

Ölçek ve Hiyerarşi Kısıtı: GunHolder veya Main Camera objelerini asla ölçeklenmiş (1, 2, 1) BodyMesh altına taşıma; aksi halde yukarı-aşağı bakışlarda (PlayerLook) silah modelleri yamulur (skewing).

Çoklu Vuruş / Fazla Altın Hatası (Target.isDead): Pompalı tüfek (8 saçma) veya yüksek atış hızlı otomatik tüfekler aynı frame içinde ölmüş bir zombiye birden fazla kez vurabilir. Target.TakeDamage() başında if (isDead) return; kontrolü korunmalı ve ölüm/merkeze ulaşma anında isDead = true yapılmalıdır.

UI Boş Slot Beyaz Kare Sorunu: Unity UI'da sprite = null atanan açık bir Image bileşeni ekranda boş beyaz kare oluşturur. InventoryUI.HandleDataChanged içindeki slots[index].weaponIcon.gameObject.SetActive(icon != null) yapısı kesinlikle korunmalıdır.

Fare Scroll Eşiği: Farklı fare sürücülerinde Mouse.current.scroll.ReadValue().y değeri ±1 veya ±120 dönebildiğinden PlayerInputHandler içindeki scrollSensitivityThreshold değeri düşük (0.1f) tutulmalıdır.

Silah Değişiminde Reload İptali: WeaponBase.Unequip() metodu aktif reloadCoroutine işlemini durdurup isReloading = false yapmalıdır; aksi halde yarım kalan şarjör değişimi silahı kalıcı olarak ateş edemez hale getirir.

6. MEVCUT DURUM VE SONRAKİ ADIM
Mevcut Durum: Oyuncu hareket/bakış fiziği, merkezi PlayerInputHandler, 5 slotlu envanter ve UI senkronizasyonu, WeaponData ScriptableObject altyapısı, Pistol ve tam otomatik makineli tüfek (StandardRaycastWeapon + isAutomatic = true) çalışır durumdadır. Shotgun.cs script'i yazılmıştır ancak henüz sahnede prefab/asset olarak bağlanmamıştır. Namlu ateşi (Muzzle Flash) ve vuruş efektleri bilinçli olarak sonraya bırakılmıştır.

Sıradaki Adımlar:

Shotgun.cs için silah prefab'i ve ShotgunData (WeaponData) kartı oluşturularak test edilmesi.

Kazanılan altınların harcanacağı etkileşimli Mystery Box (Rastgele Silah Kutusu) sisteminin (WeaponRarity ağırlıklı çekiliş + E tuşu etkileşimi) kodlanması.

5 slot doluyken yeni silah alındığında veya G tuşuna basıldığında silah bırakma/değiştirme (dropPoint) mekaniğinin eklenmesi.

Dalga tabanlı düşman üretim sisteminin (Wave Spawner) kurulması.