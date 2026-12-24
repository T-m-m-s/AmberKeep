using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveGameLoader : MonoBehaviour
{
  private IEnumerator Start()
  {
    string currentScene = SceneManager.GetActiveScene().name;

    if (!SaveSystem.ShouldApplyLoad(currentScene))
      yield break;

    yield return null;

    if (CollectiblesInventory.Instance != null)
    {
      CollectiblesInventory.Instance.LoadFromIds(SaveSystem.GetSavedCollectibleIds());

      var pickups = FindObjectsByType<CollectiblePickup>();
      foreach (var pickup in pickups)
      {
        if (!string.IsNullOrEmpty(pickup.CollectibleId) &&
            CollectiblesInventory.Instance.HasCollectible(pickup.CollectibleId))
        {
          Destroy(pickup.gameObject);
        }
      }
    }

    yield return null;

    PlayerStats player = FindAnyObjectByType<PlayerStats>();
    if (player != null)
    {
      CharacterController controller = player.GetComponent<CharacterController>();
      if (controller != null)
        controller.enabled = false;

      player.transform.SetPositionAndRotation(
          SaveSystem.GetSavedPosition(),
          SaveSystem.GetSavedRotation()
          );

      player.RestoreFull();

      if (controller != null)
        controller.enabled = true;
    }

    CheckpointManager.Instance?.RestoreCheckpoint(SaveSystem.GetSavedPosition());

    SaveSystem.FinishLoad();
  }
}
