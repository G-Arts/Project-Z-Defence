using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Spawn Ayarlar�")]
    public GameObject enemyPrefab;
    [Tooltip("Saniyede üretilecek düşman sayısı (Örn: 1 = sn'de 1, 0.5 = 2 sn'de 1)")]
    [Min(0f)]
    public float spawnRate = 1f;
    public float spawnRadius = 5f;
    [Tooltip("Bu spawner'ın toplamda canlandıracağı maksimum zombi sayısı")]
    [Min(0)]
    public int totalZombiesToSpawn = 10;

    [Header("Havuz ve Performans S�n�rlar�")]
    public int initialPoolSize = 20;        // Ba�lang��ta havuzda ka� zombi olsun?
    public int maxActiveZombies = 50;       // Ekranda ayn� anda bulunabilecek maksimum zombi s�n�r�
    public bool allowDynamicGrowth = true;  // Havuz tamamen dolarsa yeni zombi �retilsin mi?

    [Header("Hedef Ayarlar�")]
    public Transform targetTransform;

    private List<GameObject> enemyPool;
    private float spawnTimer;
    private int spawnedCount = 0;

    void Start()
    {
        InitializePool();
    }

    void Update()
    {
        if (spawnedCount >= totalZombiesToSpawn) return;
        if (spawnRate <= 0f) return;

        spawnTimer += Time.deltaTime;
        float spawnInterval = 1f / spawnRate;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            TrySpawnEnemy();
        }
    }

    void InitializePool()
    {
        enemyPool = new List<GameObject>();

        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject enemy = Instantiate(enemyPrefab);
            enemy.SetActive(false);
            enemyPool.Add(enemy);
        }
    }

    void TrySpawnEnemy()
    {
        // 1. ADIM: Ekranda �u an aktif olan zombi say�s�n� hesapla
        int currentActiveCount = GetActiveZombieCount();

        // E�er maksimum s�n�ra ula��ld�ysa yeni zombi spawn etme (Performans� korur)
        if (currentActiveCount >= maxActiveZombies)
        {
            return;
        }

        // 2. ADIM: Havuzda bo�ta (pasif) zombi ara
        GameObject enemyToSpawn = null;

        foreach (GameObject enemy in enemyPool)
        {
            if (!enemy.activeInHierarchy)
            {
                enemyToSpawn = enemy;
                break;
            }
        }

        // 3. ADIM: Havuzda bo� yoksa ve dinamik b�y�me a��ksa yeni �ret
        if (enemyToSpawn == null)
        {
            if (allowDynamicGrowth)
            {
                enemyToSpawn = Instantiate(enemyPrefab);
                enemyPool.Add(enemyToSpawn);
            }
            else
            {
                return; // Dinamik b�y�me kapal�ysa ��k
            }
        }

        // Pozisyonu belirle ve aktif et
        Vector2 randomPoint2D = Random.insideUnitCircle * spawnRadius;
        Vector3 spawnPosition = transform.position + new Vector3(randomPoint2D.x, 0f, randomPoint2D.y);

        enemyToSpawn.transform.position = spawnPosition;
        enemyToSpawn.SetActive(true);
        spawnedCount++;

        // Hedefi bildir
        ZombMovement movement = enemyToSpawn.GetComponent<ZombMovement>();
        if (movement != null && targetTransform != null)
        {
            movement.SetTarget(targetTransform);
        }
    }

    // Sahnedeki o an aktif olan zombileri sayan yard�mc� fonksiyon
    int GetActiveZombieCount()
    {
        int count = 0;
        foreach (GameObject enemy in enemyPool)
        {
            if (enemy.activeInHierarchy)
            {
                count++;
            }
        }
        return count;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}