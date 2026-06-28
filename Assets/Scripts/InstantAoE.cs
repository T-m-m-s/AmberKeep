using UnityEngine;
using StarterAssets;

public class InstantAoE : MonoBehaviour
{
    [Header("Impostazioni Esplosione")]
    public float radius = 5f;
    public int damage = 30;
    public float visualLifeTime = 2f;
    public LayerMask playerLayer;

    void Start()
    {
        Detonate();
        
        Destroy(gameObject, visualLifeTime);
    }

    private GameObject owner;

public void SetOwner(GameObject newOwner)
{
    owner = newOwner;
}

    void Detonate()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, radius, playerLayer);

        foreach (Collider hit in hits)
        {
            PlayerStats pStats = hit.GetComponent<PlayerStats>();
            if (pStats == null) pStats = hit.GetComponentInParent<PlayerStats>();
            if (pStats == null) pStats = hit.GetComponentInChildren<PlayerStats>();

            if (pStats != null)
            {
                PlayerRoll rollScript = pStats.GetComponent<PlayerRoll>();
                Animator playerAnimator = pStats.GetComponent<Animator>();

                if (rollScript != null && rollScript.IsRolling)
                {
                    Debug.Log($"[{Time.time}] Esplosione schivata con il roll!");
                    continue;
                }

                bool isBlocking = playerAnimator != null && playerAnimator.GetBool("Blocking");
                if (isBlocking)
                {
                    Vector3 dirToExplosion = (transform.position - pStats.transform.position).normalized;
                    float angle = Vector3.Angle(pStats.transform.forward, dirToExplosion);

                    if (angle < 90f) 
                    {
                        Debug.Log($"[{Time.time}] Esplosione parata con lo scudo!");
                        playerAnimator.SetTrigger("HitBlock");
                        continue;
                    }
                }

                pStats.TakeDamage(damage, owner != null ? owner : gameObject);
                Debug.Log($"[{Time.time}] Il Player è stato travolto dall'AoE per {damage} danni!");
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
