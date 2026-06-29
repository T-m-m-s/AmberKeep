using UnityEngine;
using UnityEngine.SceneManagement;

public class PrologueBossTransition : MonoBehaviour
{
    [SerializeField] private StorySequenceUI storySequenceUI;
    [SerializeField] private StorySequenceData storySequence;
    [SerializeField] private string nextSceneName = "Present";

    private bool triggered;

    public bool TryHandlePlayerDeath(PlayerStats player)
    {
        if (triggered)
            return false;

        triggered = true;

        MusicManager.Instance?.StopMusic();

        if (storySequenceUI != null && storySequence != null)
        {
            storySequenceUI.ShowSequence(storySequence, LoadNextScene);
            return true;
        }

        LoadNextScene();
        return true;
    }

    private void LoadNextScene()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
