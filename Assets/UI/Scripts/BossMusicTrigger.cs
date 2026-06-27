using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BossMusicTrigger : MonoBehaviour
{
    [SerializeField] private AudioClip bossTrack;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnce = true;

    private bool used;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (used && triggerOnce)
            return;

        if (!other.CompareTag(playerTag))
            return;

        MusicManager.Instance?.PlayBossMusic(bossTrack);

        if (triggerOnce)
            used = true;
    }
}
