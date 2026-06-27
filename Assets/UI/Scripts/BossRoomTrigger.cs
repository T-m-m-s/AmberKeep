using UnityEngine;
using UnityEngine.Events; // Necessario per gli UnityEvent

[RequireComponent(typeof(Collider))]
public class BossRoomTrigger : MonoBehaviour // Se vuoi puoi rinominarlo in BossArenaTrigger
{
    [Header("Musica")]
    [SerializeField] private AudioClip bossTrack;

    [Header("UI Boss")]
    [Tooltip("Trascina qui il GameObject della barra della vita del Boss (es. il Canvas o il Panel intero)")]
    [SerializeField] private GameObject bossHealthBarUI;

    [Header("Impostazioni Trigger")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool triggerOnce = true;

    [Header("Eventi Extra (Opzionali)")]
    [Tooltip("Qui puoi collegare altri eventi, come chiudere la porta dell'arena o svegliare l'IA del Boss")]
    public UnityEvent OnArenaEnter;

    private bool used;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;

        // Sicurezza: ci assicuriamo che la barra della vita sia spenta all'avvio del gioco
        if (bossHealthBarUI != null)
        {
            bossHealthBarUI.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 1. Ci dice CHIUNQUE entri nel cubo
        Debug.Log($"[Boss Trigger] Qualcosa è entrato: {other.gameObject.name} | Tag: {other.tag}");

        if (used && triggerOnce)
            return;

        if (!other.CompareTag(playerTag))
        {
            // 2. Ci avvisa se ha scartato l'oggetto perché il tag è sbagliato
            Debug.Log($"[Boss Trigger] Oggetto scartato! Il tag non è {playerTag}");
            return;
        }

        // 3. Ci conferma che il passaggio è autorizzato
        Debug.Log("[Boss Trigger] PLAYER RILEVATO! Accendo musica e UI.");

        MusicManager.Instance?.PlayBossMusic(bossTrack);

        if (bossHealthBarUI != null)
        {
            bossHealthBarUI.SetActive(true);
        }

        OnArenaEnter?.Invoke();

        if (triggerOnce)
            used = true;
    }
}