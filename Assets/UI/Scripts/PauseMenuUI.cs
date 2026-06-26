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
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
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
        SaveGame();

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void SaveGame()
    {
        PlayerPrefs.SetInt("HasSave", 1);
        PlayerPrefs.SetString("SavedScene", SceneManager.GetActiveScene().name);

        if (CheckpointManager.Instance != null)
        {
            Vector3 pos = CheckpointManager.Instance.GetRespawnPosition();
            Quaternion rot = CheckpointManager.Instance.GetRespawnRotation();

            PlayerPrefs.SetFloat("SavePosX", pos.x);
            PlayerPrefs.SetFloat("SavePosY", pos.y);
            PlayerPrefs.SetFloat("SavePosZ", pos.z);
            PlayerPrefs.SetFloat("SaveRotY", rot.eulerAngles.y);
        }

        PlayerPrefs.Save();
    }
}
