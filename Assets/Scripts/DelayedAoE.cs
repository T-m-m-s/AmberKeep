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
    public GameObject telegraphVisual;
    public GameObject explosionVisual;

    private GameObject owner;

public void SetOwner(GameObject newOwner)
{
    owner = newOwner;
}
    void Start()
    {
        if (telegraphVisual != null) telegraphVisual.SetActive(true);
        if (explosionVisual != null) explosionVisual.SetActive(false);

        StartCoroutine(ExplosionSequence());
    }

    IEnumerator ExplosionSequence()
    {
        yield return new WaitForSeconds(delayBeforeExplosion);

        if (telegraphVisual != null) telegraphVisual.SetActive(false);
        if (explosionVisual != null) explosionVisual.SetActive(true);

        Vector3 bottomPoint = transform.position;
        Vector3 topPoint = transform.position + Vector3.up * columnHeight;

        Collider[] hits = Physics.OverlapCapsule(bottomPoint, topPoint, radius, playerLayer);
        PlayerStats.HitArea(hits, damage, transform.position, owner != null ? owner : gameObject);

        Destroy(gameObject, 2f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        
        Gizmos.DrawWireSphere(transform.position, radius);
        
        Gizmos.DrawWireSphere(transform.position + Vector3.up * columnHeight, radius);
        
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * columnHeight);
    }
}
