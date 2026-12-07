using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class Spawner : NetworkBehaviour
{
    [Header("Spawn Ayarları")]
    public GameObject enemyPrefab;
    [Tooltip("Saniyede üretilecek düşman sayısı (Örn: 1 = sn'de 1, 0.5 = 2 sn'de 1)")]
    [Min(0f)]
    public float spawnRate = 1f;
    public float spawnRadius = 5f;
    [Tooltip("Bu spawner'ın toplamda canlandıracağı maksimum zombi sayısı")]
    [Min(0)]
    public int totalZombiesToSpawn = 10;

    [Header("Havuz ve Performans Sınırları")]
    public int initialPoolSize = 20;
    public int maxActiveZombies = 50;
    public bool allowDynamicGrowth = true;

    [Header("Hedef Ayarları")]
    public Transform targetTransform;

    private List<GameObject> enemyPool;
    private float spawnTimer;
    private int spawnedCount = 0;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        spawnedCount = 0;
        spawnTimer = 0f;
        InitializePool();
    }

    public override void OnNetworkDespawn()
    {
        if (enemyPool == null) return;

        foreach (GameObject enemy in enemyPool)
        {
            if (enemy == null) continue;

            NetworkObject networkEnemy = enemy.GetComponent<NetworkObject>();
            if (networkEnemy != null && networkEnemy.IsSpawned)
            {
                if (!NetworkManager.ShutdownInProgress)
                {
                    networkEnemy.Despawn();
                }
            }
            else
            {
                Destroy(enemy);
            }
        }

        enemyPool = null;
    }

    private void Update()
    {
        if (!IsServer) return;
        if (enemyPool == null) return;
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

    private void InitializePool()
    {
        enemyPool = new List<GameObject>();

        for (int i = 0; i < initialPoolSize; i++)
        {
            GameObject enemy = Instantiate(enemyPrefab);
            enemy.SetActive(false);
            enemyPool.Add(enemy);
        }
    }

    private void TrySpawnEnemy()
    {
        int currentActiveCount = GetActiveZombieCount();
        if (currentActiveCount >= maxActiveZombies) return;

        GameObject enemyToSpawn = null;
        foreach (GameObject enemy in enemyPool)
        {
            if (enemy != null && !enemy.activeInHierarchy)
            {
                enemyToSpawn = enemy;
                break;
            }
        }

        if (enemyToSpawn == null)
        {
            if (allowDynamicGrowth)
            {
                enemyToSpawn = Instantiate(enemyPrefab);
                enemyPool.Add(enemyToSpawn);
            }
            else
            {
                return;
            }
        }

        Vector2 randomPoint2D = Random.insideUnitCircle * spawnRadius;
        Vector3 spawnPosition = transform.position + new Vector3(randomPoint2D.x, 0f, randomPoint2D.y);

        enemyToSpawn.transform.position = spawnPosition;
        enemyToSpawn.SetActive(true);

        NetworkObject netObj = enemyToSpawn.GetComponent<NetworkObject>();
        if (netObj != null && !netObj.IsSpawned)
        {
            netObj.Spawn(true);
        }

        spawnedCount++;

        ZombMovement movement = enemyToSpawn.GetComponent<ZombMovement>();
        if (movement != null && targetTransform != null)
        {
            movement.SetTarget(targetTransform);
        }
    }

    private int GetActiveZombieCount()
    {
        int count = 0;
        foreach (GameObject enemy in enemyPool)
        {
            if (enemy != null && enemy.activeInHierarchy)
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