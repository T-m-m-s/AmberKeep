using UnityEngine;
using UnityEngine.SceneManagement;

public class PrologueBossTransition : MonoBehaviour
{
    [SerializeField] private StoryTransitionUI transitionUI;
    [SerializeField] private string nextSceneName = "Present";

    [Header("Testi")]
    [SerializeField] private string screenTitle = "Amber Keep";
    [TextArea(2, 6)]
    [SerializeField] private string screenMessage =
        "You were not meant to win this battle.\nYour fall fractures time.";
    [SerializeField] private string buttonLabel = "Wake Up";

    private bool triggered;

    public bool TryHandlePlayerDeath(PlayerStats player)
    {
        if (triggered)
            return false;

        triggered = true;

        // SFUMA LA MUSICA DEL BOSS!
        MusicManager.Instance?.StopMusic();

        if (transitionUI == null)
        {
            SceneManager.LoadScene(nextSceneName);
            return true;
        }

        transitionUI.Show(screenTitle, screenMessage, buttonLabel, LoadNextScene);
        return true;
    }

    private void LoadNextScene()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
