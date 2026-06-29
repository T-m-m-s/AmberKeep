using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Player")]
    public AudioClip rollClip;
    public AudioClip getHitClip;
    public AudioClip attackHitClip;
    public AudioClip pickUpClip;
    public AudioClip enemyKillClip;

    [Header("Boss/Enemy Casts")]
    public AudioClip spitCastClip;
    public AudioClip dragonCastClip;
    public AudioClip casterProjectileClip;
    public AudioClip casterAoeMarkerClip;
    public AudioClip casterAoeCastClip;
    public AudioClip casterAoeExplosionClip;

    private AudioSource _sfxSource;

    private void Awake()
    {
        Instance = this;
        _sfxSource = GetComponent<AudioSource>();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null) _sfxSource.PlayOneShot(clip);
    }

    public void PlaySFXVaried(AudioClip clip, float volume = 1.0f)
    {
        if (clip == null) return;
        
        _sfxSource.pitch = Random.Range(0.9f, 1.1f); // Varia il pitch
        _sfxSource.PlayOneShot(clip, volume);
        _sfxSource.pitch = 1.0f; // Resetta il pitch
    }
}