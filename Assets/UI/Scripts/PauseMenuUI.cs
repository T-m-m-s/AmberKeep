using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuUI : MonoBehaviour
{
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private CollectibleMenuUI collectibleMenu;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private StarterAssets.StarterAssetsInputs starterAssetsInputs;

    private bool isPaused;
    public bool IsPaused => isPaused;

    private void Start()
    {
        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        isPaused = false;
    }

    private void Update()
    {
        // East closes the open menu; it never opens one.
        bool back = (isPaused || (collectibleMenu != null && collectibleMenu.IsOpen)) &&
                    Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;

        if (!back && !(GameInput.Find("Pause")?.WasPressedThisFrame() ?? false))
            return;

        if (collectibleMenu != null && collectibleMenu.IsOpen)
        {
            collectibleMenu.CloseMenu();
            return;
        }

        if (isPaused)
            ResumeGame();
        else
            OpenPauseMenu();
    }

    private void SetLookInputEnabled(bool enabled)
    {
      if (starterAssetsInputs == null)
        return;

      starterAssetsInputs.look = Vector2.zero;
      starterAssetsInputs.cursorInputForLook = enabled;
    }

    public void OpenPauseMenu()
    {
      // Only the screen that paused the game may unpause it, so never open on top of one.
      if (Time.timeScale == 0f)
        return;

      isPaused = true;

      if (pauseRoot != null)
        pauseRoot.SetActive(true);

      Time.timeScale = 0f;
      Cursor.lockState = CursorLockMode.None;
      Cursor.visible = true;
      SetLookInputEnabled(false);
    }

    public void ResumeGame()
    {
      isPaused = false;

      if (pauseRoot != null)
        pauseRoot.SetActive(false);

      Time.timeScale = 1f;
      Cursor.lockState = CursorLockMode.Locked;
      Cursor.visible = false;
      SetLookInputEnabled(true);
    }

    public void SaveAndExit()
{
    Debug.Log("PauseMenuUI.SaveAndExit() chiamato");

    SaveGame();

    Time.timeScale = 1f;
    Debug.Log($"Carico scena: {mainMenuSceneName}");
    SceneManager.LoadScene(mainMenuSceneName);
}

    private void SaveGame()
    {
      SaveSystem.SaveGame();
    }
}


