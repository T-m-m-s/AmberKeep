using UnityEngine;
using StarterAssets;

public class EnemySpawnPoint : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool respawnOnRest = true;

    [Header("Boss HUD opzionale")]
    [SerializeField] private BossHealthHUD bossHealthHUD;
    [SerializeField] private string bossName = "Boss";

    private GameObject currentEnemy;

    private void Start()
    {
        SpawnEnemy();
    }

    public void RespawnEnemy()
    {
        if (!respawnOnRest)
            return;

        if (currentEnemy != null)
            Destroy(currentEnemy);

        SpawnEnemy();
    }

    private void SpawnEnemy()
    {
        if (enemyPrefab == null)
            return;

        Transform point = spawnPoint != null ? spawnPoint : transform;
        currentEnemy = Instantiate(enemyPrefab, point.position, point.rotation);

        EnemyHealth enemyHealth = currentEnemy.GetComponent<EnemyHealth>();
        if (bossHealthHUD != null && enemyHealth != null)
        {
            bossHealthHUD.SetBoss(enemyHealth, bossName);
        }
    }
}
