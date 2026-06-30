using System.Collections;
using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [SerializeField] private AudioSource musicSource;
    [SerializeField] private float defaultFadeDuration = 1.5f;
    [SerializeField] [Range(0f, 1f)] private float musicVolume = 0.2f;

    private Coroutine fadeCoroutine;
    private AudioClip currentClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PlayBossMusic(AudioClip clip, float fadeDuration = -1f)
    {
        if (clip == null)
            return;

        if (currentClip == clip && musicSource.isPlaying)
            return;

        if (fadeDuration < 0f)
            fadeDuration = defaultFadeDuration;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(SwitchTrackRoutine(clip, fadeDuration));
    }

    public void StopMusic(float fadeDuration = -1f)
    {
        if (fadeDuration < 0f)
            fadeDuration = defaultFadeDuration;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeOutRoutine(fadeDuration));
    }

    private IEnumerator SwitchTrackRoutine(AudioClip newClip, float fadeDuration)
    {
        yield return FadeTo(0f, fadeDuration * 0.5f);

        musicSource.clip = newClip;
        musicSource.loop = true;
        musicSource.Play();
        currentClip = newClip;

        yield return FadeTo(musicVolume, fadeDuration * 0.5f);
    }

    private IEnumerator FadeOutRoutine(float fadeDuration)
    {
        yield return FadeTo(0f, fadeDuration);

        musicSource.Stop();
        musicSource.clip = null;
        currentClip = null;
    }

    private IEnumerator FadeTo(float targetVolume, float duration)
    {
        float startVolume = musicSource.volume;
        float time = 0f;

        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(startVolume, targetVolume, time / duration);
            yield return null;
        }

        musicSource.volume = targetVolume;
    }
}
