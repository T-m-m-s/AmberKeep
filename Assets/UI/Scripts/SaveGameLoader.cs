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
            CollectiblesInventory.Instance.LoadFromIds(SaveSystem.GetSavedCollectibleIds());

        yield return null;

        PlayerStats player = FindFirstObjectByType<PlayerStats>();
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

        SaveSystem.FinishLoad();
    }
}
