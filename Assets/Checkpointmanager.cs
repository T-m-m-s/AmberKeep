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
}
