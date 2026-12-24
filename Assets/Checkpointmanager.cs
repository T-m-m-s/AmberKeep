using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [SerializeField] private Transform defaultSpawnPoint;

    private Checkpoint currentCheckpoint;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void SetCheckpoint(Checkpoint newCheckpoint)
    {
        if (newCheckpoint == null)
            return;

        if (currentCheckpoint == newCheckpoint)
            return;

        if (currentCheckpoint != null)
            currentCheckpoint.SetCurrent(false);

        currentCheckpoint = newCheckpoint;
        currentCheckpoint.SetCurrent(true);
    }

    // A save stores the current checkpoint's spawn position, so the position identifies it, also in old saves.
    public void RestoreCheckpoint(Vector3 savedSpawnPosition)
    {
        foreach (Checkpoint checkpoint in FindObjectsByType<Checkpoint>())
        {
            if ((checkpoint.GetSpawnPosition() - savedSpawnPosition).sqrMagnitude < 0.01f)
            {
                SetCheckpoint(checkpoint);
                return;
            }
        }
    }

    public Vector3 GetRespawnPosition()
    {
        if (currentCheckpoint != null)
            return currentCheckpoint.GetSpawnPosition();

        if (defaultSpawnPoint != null)
            return defaultSpawnPoint.position;

        return Vector3.zero;
    }


    public Quaternion GetRespawnRotation()
    {
        if (currentCheckpoint != null)
            return currentCheckpoint.GetSpawnRotation();

        if (defaultSpawnPoint != null)
            return defaultSpawnPoint.rotation;

        return Quaternion.identity;
    }

    public void RespawnPlayer(PlayerStats player)
{
    if (player == null)
        return;

    CharacterController controller = player.GetComponent<CharacterController>();
    if (controller != null)
        controller.enabled = false;

    player.transform.SetPositionAndRotation(GetRespawnPosition(), GetRespawnRotation());
    player.RestoreFull();

    if (controller != null)
        controller.enabled = true;

    EnemyRespawnManager.Instance?.RespawnAllEnemies();
}
}
