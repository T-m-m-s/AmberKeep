using UnityEngine;

public class FinalGameController : MonoBehaviour
{
  [SerializeField] private GameObject finalScreenRoot;

  [SerializeField] private StorySequenceUI storySequenceUI;
  [SerializeField] private StorySequenceData endingSequence;

  private bool endingShown;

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
    if (CollectiblesInventory.Instance == null || endingShown)
      return;

    bool hasAllShards =
      CollectiblesInventory.Instance.HasCollectible("shard_past") &&
      CollectiblesInventory.Instance.HasCollectible("shard_present") &&
      CollectiblesInventory.Instance.HasCollectible("shard_future");

    if (!hasAllShards)
      return;

    endingShown = true;

    if (storySequenceUI != null && endingSequence != null)
    {
      storySequenceUI.ShowSequence(endingSequence, ShowFinalScreen);
      return;
    }

    ShowFinalScreen();
  }

  private void ShowFinalScreen()
{
    Time.timeScale = 0f;
    Cursor.lockState = CursorLockMode.None;
    Cursor.visible = true;

    if (finalScreenRoot != null)
        finalScreenRoot.SetActive(true);
}
}
