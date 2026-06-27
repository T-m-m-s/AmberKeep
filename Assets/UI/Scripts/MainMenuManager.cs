using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject menuBox;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject loadGamePanel;

    private void Start()
    {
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
        menuBox.SetActive(false);
        optionsPanel.SetActive(false);
        loadGamePanel.SetActive(true);
    }

    public void NewGame()
    {
        Debug.Log("New Game premuto");
    }

    public void QuitGame()
    {
        Debug.Log("Quit premuto");
        Application.Quit();
    }
}
