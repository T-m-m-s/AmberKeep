using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StarterAssets;

public class LevelCompleteUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailsText;
    [SerializeField] private Button nextLevelButton;

    [Header("Trigger")]
    [SerializeField] private string watchedCollectibleId = "shard_present";

    [Header("Next Scene")]
    [SerializeField] private string nextSceneName = "Future";

    [Header("Input")]
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;

    [SerializeField] private StorySequenceUI storySequenceUI;
    [SerializeField] private StorySequenceData storySequence;

    private bool shown;

    private void Start()
    {
        if (root != null)
            root.SetActive(false);

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.RemoveAllListeners();
            nextLevelButton.onClick.AddListener(GoToNextLevel);
        }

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
        if (shown || data == null)
            return;

        // AGGIUNGI QUESTO DEBUG PER VEDERE COSA ARRIVA
        Debug.Log($"Confronto: '{data.id}' con '{watchedCollectibleId}'");

        if (data.id != watchedCollectibleId)
            return;

        Show();
    }

public void Show()
{
    shown = true;

    MusicManager.Instance?.StopMusic();

    if (storySequenceUI != null && storySequence != null)
    {
        storySequenceUI.ShowSequence(storySequence, GoToNextLevel);
        return;
    }

    if (titleText != null)
        titleText.text = "Level Completed";

    if (detailsText != null)
        detailsText.text = "Time Shard collected";

    if (root != null)
        root.SetActive(true);

    Time.timeScale = 0f;
    Cursor.lockState = CursorLockMode.None;
    Cursor.visible = true;
    SetLookInputEnabled(false);
}
    public void GoToNextLevel()
    {
        Debug.Log("--- IL BOTTONE FUNZIONA! Tentativo di caricamento scena: " + nextSceneName); // <--- AGGIUNGI QUESTO
        
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetLookInputEnabled(true);

        if (!string.IsNullOrWhiteSpace(nextSceneName))
            SceneManager.LoadScene(nextSceneName);
        else
            Debug.LogWarning("Next scene name non impostato.", this);
    }

    private void SetLookInputEnabled(bool enabled)
    {
        if (starterAssetsInputs == null)
            return;

        starterAssetsInputs.look = Vector2.zero;
        starterAssetsInputs.cursorInputForLook = enabled;
    }
}
