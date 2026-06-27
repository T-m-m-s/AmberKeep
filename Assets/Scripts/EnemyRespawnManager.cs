using System.Collections.Generic;
using UnityEngine;

public class EnemyRespawnManager : MonoBehaviour
{
    public static EnemyRespawnManager Instance { get; private set; }

    [SerializeField] private List<EnemySpawnPoint> spawnPoints = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void RespawnAllEnemies()
    {
        foreach (var spawnPoint in spawnPoints)
        {
            if (spawnPoint != null)
                spawnPoint.RespawnEnemy();
        }
    }
}
