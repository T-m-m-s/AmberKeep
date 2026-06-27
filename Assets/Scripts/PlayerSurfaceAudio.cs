using UnityEngine;

public class PlayerSurfaceAudio : MonoBehaviour
{
    private enum SurfaceType
    {
        Stone,
        Wood
    }

    [Header("References")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Transform rayOrigin;
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private CharacterController characterController;

    [Header("Stone")]
    [SerializeField] private AudioClip[] stoneWalkClips;
    [SerializeField] private AudioClip[] stoneRunClips;
    [SerializeField] private AudioClip stoneJumpUpClip;
    [SerializeField] private AudioClip stoneJumpDownClip;

    [Header("Wood")]
    [SerializeField] private AudioClip[] woodWalkClips;
    [SerializeField] private AudioClip[] woodRunClips;
    [SerializeField] private AudioClip woodJumpUpClip;
    [SerializeField] private AudioClip woodJumpDownClip;

    [Header("Variation")]
    [SerializeField] private float volume = 1f;
    [SerializeField] private float walkMinPitch = 0.96f;
    [SerializeField] private float walkMaxPitch = 1.04f;
    [SerializeField] private float runMinPitch = 0.98f;
    [SerializeField] private float runMaxPitch = 1.06f;
    [SerializeField] private float jumpPitch = 1f;

    [Header("Raycast")]
    [SerializeField] private float rayDistance = 1.6f;
    [SerializeField] private float rayStartOffset = 0.15f;

    [Header("Safety")]
    [SerializeField] private float minEventInterval = 0.08f;

    [Header("Run Detection")]
    [SerializeField] private float runSpeedThreshold = 4f;

    [Header("Debug")]
    [SerializeField] private bool debugSurfaceDetection = false;

    private float lastPlayTime = -999f;

    private int lastStoneWalkIndex = -1;
    private int lastStoneRunIndex = -1;
    private int lastWoodWalkIndex = -1;
    private int lastWoodRunIndex = -1;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (rayOrigin == null)
            rayOrigin = transform;

        if (characterController == null)
            characterController = GetComponent<CharacterController>();
    }

    public void OnFootstep(AnimationEvent animationEvent)
    {
        if (animationEvent.animatorClipInfo.weight < 0.5f)
            return;

        bool isRunning = IsRunning();

        if (isRunning)
            PlayRunStep();
        else
            PlayWalkStep();
    }

    public void OnLand(AnimationEvent animationEvent)
    {
        if (animationEvent.animatorClipInfo.weight < 0.5f)
            return;

        PlayJumpDown();
    }

    public void PlayWalkStep()
    {
        if (!CanPlay())
            return;

        SurfaceType surface = GetCurrentSurface();
        AudioClip clip = surface == SurfaceType.Wood
            ? GetRandomClipNoRepeat(woodWalkClips, ref lastWoodWalkIndex)
            : GetRandomClipNoRepeat(stoneWalkClips, ref lastStoneWalkIndex);

        PlayClip(clip, Random.Range(walkMinPitch, walkMaxPitch));
    }

    public void PlayRunStep()
    {
        if (!CanPlay())
            return;

        SurfaceType surface = GetCurrentSurface();
        AudioClip clip = surface == SurfaceType.Wood
            ? GetRandomClipNoRepeat(woodRunClips, ref lastWoodRunIndex)
            : GetRandomClipNoRepeat(stoneRunClips, ref lastStoneRunIndex);

        PlayClip(clip, Random.Range(runMinPitch, runMaxPitch));
    }

    public void PlayJumpUp()
    {
        if (!CanPlay())
            return;

        SurfaceType surface = GetCurrentSurface();
        AudioClip clip = surface == SurfaceType.Wood ? woodJumpUpClip : stoneJumpUpClip;

        PlayClip(clip, jumpPitch);
    }

    public void PlayJumpDown()
    {
        if (!CanPlay())
            return;

        SurfaceType surface = GetCurrentSurface();
        AudioClip clip = surface == SurfaceType.Wood ? woodJumpDownClip : stoneJumpDownClip;

        PlayClip(clip, jumpPitch);
    }

    private bool IsRunning()
    {
        if (characterController == null)
            return false;

        Vector3 horizontalVelocity = characterController.velocity;
        horizontalVelocity.y = 0f;

        return horizontalVelocity.magnitude >= runSpeedThreshold;
    }

    private bool CanPlay()
    {
        if (Time.time - lastPlayTime < minEventInterval)
            return false;

        lastPlayTime = Time.time;
        return true;
    }

    private void PlayClip(AudioClip clip, float pitch)
    {
        if (audioSource == null || clip == null)
            return;

        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, volume);
    }

    private SurfaceType GetCurrentSurface()
    {
        if (rayOrigin == null)
            return SurfaceType.Stone;

        Vector3 origin = rayOrigin.position + Vector3.up * rayStartOffset;
        Vector3 direction = Vector3.down;

        Debug.DrawRay(origin, direction * rayDistance, Color.green, 0.1f);

        RaycastHit[] hits = Physics.RaycastAll(origin, direction, rayDistance, groundMask);

        if (hits == null || hits.Length == 0)
            return SurfaceType.Stone;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (debugSurfaceDetection)
            {
                Debug.Log(
                    $"[SurfaceAudio] Hit: {hit.collider.name} | tag: {hit.collider.tag} | layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)} | distance: {hit.distance}"
                );
            }

            Transform t = hit.collider.transform;

            while (t != null)
            {
                if (debugSurfaceDetection)
                    Debug.Log($"[SurfaceAudio] Check: {t.name} | tag: {t.tag}");

                if (t.CompareTag("SurfaceWood"))
                    return SurfaceType.Wood;

                if (t.CompareTag("SurfaceStone"))
                    return SurfaceType.Stone;

                t = t.parent;
            }
        }

        return SurfaceType.Stone;
    }

    private AudioClip GetRandomClipNoRepeat(AudioClip[] clips, ref int lastIndex)
    {
        if (clips == null || clips.Length == 0)
            return null;

        if (clips.Length == 1)
        {
            lastIndex = 0;
            return clips[0];
        }

        int newIndex;
        do
        {
            newIndex = Random.Range(0, clips.Length);
        }
        while (newIndex == lastIndex);

        lastIndex = newIndex;
        return clips[newIndex];
    }
}
