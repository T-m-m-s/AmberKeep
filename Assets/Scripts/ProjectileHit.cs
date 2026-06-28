using UnityEngine;
using StarterAssets;

public class ProjectileHit : MonoBehaviour
{
    [Header("Impostazioni Movimento")]
    public float speed = 12f;
    public float lifeTime = 4f;

    [Header("Impostazioni Danno")]
    public int damage = 15;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private GameObject owner;

public void SetOwner(GameObject newOwner)
{
    owner = newOwner;
}

    void OnTriggerEnter(Collider other)
    {
        PlayerStats pStats = other.GetComponent<PlayerStats>();
        if (pStats == null) pStats = other.GetComponentInParent<PlayerStats>();
        if (pStats == null) pStats = other.GetComponentInChildren<PlayerStats>();

        bool isPlayerTag = other.CompareTag("Player");

        if (isPlayerTag || pStats != null)
        {
            if (pStats == null)
            {
                Debug.LogWarning($"[{Time.time}] BUG SCOVERTO: Il proiettile ha colpito '{other.name}' (ha il Tag Player, ma non ha PlayerStats!).");
                Destroy(gameObject);
                return;
            }

            PlayerRoll rollScript = pStats.GetComponent<PlayerRoll>();
            Animator playerAnimator = pStats.GetComponent<Animator>();

            if (rollScript != null && rollScript.IsRolling)
            {
                Debug.Log($"[{Time.time}] Sputo schivato magistralmente!");
                Destroy(gameObject); 
                return;
            }

            bool isBlocking = playerAnimator != null && playerAnimator.GetBool("Blocking");
            if (isBlocking)
            {
                Vector3 directionToProjectile = (transform.position - other.transform.position).normalized;
                float angle = Vector3.Angle(pStats.transform.forward, directionToProjectile);

                if (angle < 90f) 
                {
                    Debug.Log($"[{Time.time}] Sputo parato dallo scudo!");
                    playerAnimator.SetTrigger("HitBlock"); 
                    Destroy(gameObject); 
                    return; 
                }
            }

            pStats.TakeDamage(damage, owner != null ? owner : gameObject);
            Debug.Log($"[{Time.time}] Il Player si è beccato {damage} danni! (Salute attuale: {pStats.currentHealth})");
            
            Destroy(gameObject);
        }
        else if (other.gameObject.layer != LayerMask.NameToLayer("Enemy"))
        {
            Debug.Log($"[{Time.time}] Proiettile esploso contro: " + other.gameObject.name);
            Destroy(gameObject);
        }
    }
}
