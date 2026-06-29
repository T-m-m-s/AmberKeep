using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
  [Header("Panels")]
  [SerializeField] private GameObject menuBox;
  [SerializeField] private GameObject optionsPanel;
  [SerializeField] private GameObject loadGamePanel;

  [Header("Scenes")]
  [SerializeField] private string firstGameplaySceneName = "Tutorial";
  [SerializeField] private StorySequenceUI storySequenceUI;
  [SerializeField] private StorySequenceData newGameSequence;

  private void Start()
  {
    GameSettings.Apply();
    ShowMainMenu();
  }

  public void ShowMainMenu()
  {
    menuBox.SetActive(true);
    optionsPanel.SetActive(false);
    loadGamePanel.SetActive(false);
  }

  public void OpenOptions()
  {
    menuBox.SetActive(false);
    optionsPanel.SetActive(true);
    loadGamePanel.SetActive(false);
  }

  public void OpenLoadGame()
  {
    if (!SaveSystem.HasSave())
      return;

    SaveSystem.RequestLoad();
    SceneManager.LoadScene(SaveSystem.GetSavedScene());
  }

  public void NewGame()
  {
    SaveSystem.ClearSave();

    if (CollectiblesInventory.Instance != null)
        CollectiblesInventory.Instance.ClearAll();

    if (storySequenceUI != null && newGameSequence != null)
    {
      storySequenceUI.ShowSequence(newGameSequence, () =>
          {
          SceneManager.LoadScene(firstGameplaySceneName);
          });
      return;
    }

    SceneManager.LoadScene(firstGameplaySceneName);
  }

  public void QuitGame()
  {
    Application.Quit();
  }
}
