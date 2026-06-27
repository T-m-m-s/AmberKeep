using UnityEngine;

public class ShardToStoryTransition : MonoBehaviour
{
    [SerializeField] private StoryTransitionUI storyUI;
    [SerializeField] private string targetShardId = "shard_present";
    [SerializeField] private string nextSceneName = "Future";

    private void Start()
    {
        // Ci iscriviamo all'inventario
        if (CollectiblesInventory.Instance != null)
            CollectiblesInventory.Instance.OnCollectibleAdded += HandleCollectibleAdded;
    }

    private void OnDestroy()
    {
        if (CollectiblesInventory.Instance != null)
            CollectiblesInventory.Instance.OnCollectibleAdded -= HandleCollectibleAdded;
    }

    private void HandleCollectibleAdded(CollectibleData data)
    {
        if (data != null && data.id == targetShardId)
        {
            // Chiamiamo la funzione che sappiamo funzionare!
            storyUI.Show("Livello Completato", "Frammento Temporale raccolto", "Prossima Era", () => {
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
            });
        }
    }
}