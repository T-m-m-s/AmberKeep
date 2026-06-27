using UnityEngine;

public class FinalGameController : MonoBehaviour
{
    [SerializeField] private GameObject finalScreenRoot;

    private void Start()
    {
        if (finalScreenRoot != null)
            finalScreenRoot.SetActive(false);

        if (CollectiblesInventory.Instance != null)
            CollectiblesInventory.Instance.OnCollectibleAdded += HandleCollectibleAdded;

        CheckEndCondition();
    }

    private void OnDestroy()
    {
        if (CollectiblesInventory.Instance != null)
            CollectiblesInventory.Instance.OnCollectibleAdded -= HandleCollectibleAdded;
    }

    private void HandleCollectibleAdded(CollectibleData data)
    {
        CheckEndCondition();
    }

    private void CheckEndCondition()
    {
        if (CollectiblesInventory.Instance == null)
            return;

        bool hasAllShards =
            CollectiblesInventory.Instance.HasCollectible("shard_past") &&
            CollectiblesInventory.Instance.HasCollectible("shard_present") &&
            CollectiblesInventory.Instance.HasCollectible("shard_future");

        if (!hasAllShards)
            return;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (finalScreenRoot != null)
            finalScreenRoot.SetActive(true);
    }
}
