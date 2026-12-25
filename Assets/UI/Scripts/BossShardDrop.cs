using UnityEngine;
using StarterAssets;

public class BossShardDrop : MonoBehaviour
{
    [SerializeField] private GameObject shardPrefab;
    [SerializeField] private Transform spawnPoint;

    private bool dropped;

    public void DropShard()
    {
        if (!enabled || dropped || shardPrefab == null)
            return;

        dropped = true;

        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position + Vector3.up;
        Instantiate(shardPrefab, pos, Quaternion.identity);
    }
}
