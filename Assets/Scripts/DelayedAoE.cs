using UnityEngine;
using System.Collections;
using StarterAssets;

public class DelayedAoE : MonoBehaviour
{
    [Header("Impostazioni Tempo e Danno")]
    public float delayBeforeExplosion = 2f;
    public float radius = 4f;
    public float columnHeight = 15f;
    public int damage = 40;
    public LayerMask playerLayer;

    [Header("Riferimenti Grafici (Figli)")]
    public GameObject telegraphVisual; // L'oggetto con il mirino/cerchio rosso
    public GameObject explosionVisual; // L'oggetto con il particellare del botto

    private GameObject owner;

public void SetOwner(GameObject newOwner)
{
    owner = newOwner;
}
    void Start()
    {
        // All'inizio, assicurati che il mirino sia acceso e l'esplosione spenta
        if (telegraphVisual != null) telegraphVisual.SetActive(true);
        if (explosionVisual != null) explosionVisual.SetActive(false);

        StartCoroutine(ExplosionSequence());
    }

    IEnumerator ExplosionSequence()
    {
        // 1. ATTESA (Il giocatore vede il mirino e scappa)
        yield return new WaitForSeconds(delayBeforeExplosion);

        // 2. ESPLOSIONE (Cambio grafico)
        if (telegraphVisual != null) telegraphVisual.SetActive(false);
        if (explosionVisual != null) explosionVisual.SetActive(true);

        // 3. CALCOLO DANNI
        Vector3 bottomPoint = transform.position; // Base della colonna
        Vector3 topPoint = transform.position + Vector3.up * columnHeight; // Cima della colonna

        Collider[] hits = Physics.OverlapCapsule(bottomPoint, topPoint, radius, playerLayer);
        foreach (Collider hit in hits)
        {
            PlayerStats pStats = hit.GetComponent<PlayerStats>();
            if (pStats == null) pStats = hit.GetComponentInParent<PlayerStats>();
            if (pStats == null) pStats = hit.GetComponentInChildren<PlayerStats>();

            if (pStats != null)
            {
                PlayerRoll rollScript = pStats.GetComponent<PlayerRoll>();
                Animator playerAnimator = pStats.GetComponent<Animator>();

                if (rollScript != null && rollScript.IsRolling) continue;

                bool isBlocking = playerAnimator != null && playerAnimator.GetBool("Blocking");
                if (isBlocking)
                {
                    Vector3 dirToExplosion = (transform.position - pStats.transform.position).normalized;
                    if (Vector3.Angle(pStats.transform.forward, dirToExplosion) < 90f)
                    {
                        playerAnimator.SetTrigger("HitBlock");
                        continue;
                    }
                }

                pStats.TakeDamage(damage, owner != null ? owner : gameObject);
            }
        }

        // 4. AUTODISTRUZIONE (Dopo 2 secondi per far svanire il fumo)
        Destroy(gameObject, 2f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f); // Arancione semitrasparente
        
        // Disegna la base del cilindro a terra
        Gizmos.DrawWireSphere(transform.position, radius);
        
        // Disegna la cima del cilindro in alto
        Gizmos.DrawWireSphere(transform.position + Vector3.up * columnHeight, radius);
        
        // Disegna una linea per capire l'altezza
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * columnHeight);
    }
}
