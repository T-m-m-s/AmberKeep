using UnityEngine;
using UnityEngine.AI;

public class BossSkeletonAI : MonoBehaviour
{
    [Header("Riferimenti")]
    public Transform player;
    private NavMeshAgent agent;
    private Animator anim;

    [Header("Distanze di Combattimento")]
    public float meleeRange = 4f;     // Distanza per swing e affondo (Vicinanza)
    public float spitRange = 12f;       // Distanza massima per lo sputo (Media distanza). Oltre questa, scatta l'inseguimento.

    [Header("Tempi")]
    public float timeBetweenAttacks = 2.5f;
    private float attackTimer;

    [Header("Gestione Hitbox e Attacchi")]
    public Collider weaponCollider;          
    public LayerMask playerLayer;     
    private EnemyWeaponDamage bossWeaponDamage;       

    [Header("Setup Sputo")]
    public GameObject spitPrefab;            
    public Transform mouthSpawnPoint;        

    [Header("Setup Slam")]
    public Transform slamImpactPoint;        
    public float slamRadius = 1.5f;            
    public int slamDamage = 30;              

    // Variabili di stato
    private bool isAttacking = false;
    private bool isCharging = false; 
    private bool isDead = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;
            
        if (weaponCollider != null)
        {
            bossWeaponDamage = weaponCollider.GetComponent<EnemyWeaponDamage>();
        }
    }

    void Update()
    {
        if (isDead || player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        anim.SetFloat("Speed", agent.velocity.magnitude);

        if (isAttacking)
        {
            if (isCharging)
            {
                // Il boss corre verso di te durante il loop dell'attacco 3 (Inseguimento)
                agent.isStopped = false;
                agent.SetDestination(player.position);

                // CONTROLLO CRUCIALE: Se ha raggiunto la distanza di attacco corpo a corpo durante la carica
                if (distanceToPlayer <= meleeRange)
                {
                    isCharging = false; 
                    agent.isStopped = true;
                    anim.SetTrigger("Slam"); // Dice all'Animator di passare al colpo finale
                }
            }
            else
            {
                // Inchioda il boss a terra durante gli altri attacchi
                agent.isStopped = true; 
            }
            return; 
        }

        attackTimer -= Time.deltaTime;

        agent.isStopped = false;
        agent.SetDestination(player.position);

        if (attackTimer <= 0f)
        {
            DecideAttack(distanceToPlayer);
        }
    }

    void DecideAttack(float distance)
    {
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;
        transform.rotation = Quaternion.LookRotation(direction);

        // NUOVA LOGICA DELLE DISTANZE
        if (distance <= meleeRange)
        {
            // ZONA 1 (Vicinissimo): Attacchi corpo a corpo base
            int randomMelee = Random.Range(0, 3);
            TriggerAttack(randomMelee);
        }
        else if (distance > meleeRange && distance <= spitRange)
        {
            // ZONA 2 (Distanza Media): Sputo velenoso
            TriggerAttack(4);
        }
        else if (distance > spitRange)
        {
            // ZONA 3 (Fuori portata): Inseguimento / Carica
            TriggerAttack(3);
        }
    }

    void TriggerAttack(int attackType)
    {
        isAttacking = true;
        
        // Se l'attacco è la carica (3), attiva subito lo stato di movimento speciale
        if (attackType == 3)
        {
            isCharging = true;
        }
        else
        {
            isCharging = false;
        }
        
        anim.SetInteger("AttackType", attackType);
        anim.SetTrigger("Attack");

        attackTimer = timeBetweenAttacks;
    }

    // --- EVENTI ANIMAZIONE ---

    public void EnableWeaponHitbox()
    {
        if (weaponCollider != null) 
        {
            weaponCollider.enabled = true;
            if (bossWeaponDamage != null) 
            {
                bossWeaponDamage.ClearHit(); 
            }
        }
    }

    public void DisableWeaponHitbox()
    {
        if (weaponCollider != null) weaponCollider.enabled = false;
    }

    public void FireSpitProjectile()
    {
        if (spitPrefab != null && mouthSpawnPoint != null)
        {
            // Calcola la direzione esatta verso il petto del giocatore (alzato di 1.5 metri da terra)
            Vector3 aimDir = (player.position + Vector3.up * 1.5f) - mouthSpawnPoint.position;
            
            // Spawna il proiettile costringendolo a guardare in quella esatta direzione
            Instantiate(spitPrefab, mouthSpawnPoint.position, Quaternion.LookRotation(aimDir));
        }
    }

    public void StartChargeMovement()
    {
        isCharging = true;
    }

    public void StopChargeMovement()
    {
        isCharging = false;
    }

    public void ExecuteSlamImpact()
    {
        if (slamImpactPoint == null) return;

        Collider[] hits = Physics.OverlapSphere(slamImpactPoint.position, slamRadius, playerLayer);
        
        foreach (Collider hit in hits)
        {
            Debug.Log("Slam ha colpito: " + hit.name);
            // hit.GetComponent<PlayerStats>()?.TakeDamage(slamDamage);
        }
    }

    public void FinishAttack()
    {
        isAttacking = false;
        isCharging = false;
        DisableWeaponHitbox(); 
    }

    private void OnDrawGizmosSelected()
    {
        // 1. Gizmo dello Slam (Rosso)
        if (slamImpactPoint != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f); // Rosso leggermente trasparente
            Gizmos.DrawWireSphere(slamImpactPoint.position, slamRadius);
        }

        // 2. Gizmo del Melee Range (Giallo)
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        // 3. Gizmo dello Spit Range (Azzurro)
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, spitRange);
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        
        // 1. Ferma AI e Animator
        agent.isStopped = true;
        agent.enabled = false; 
        anim.SetTrigger("Death"); // Parte l'animazione
        
        // 2. Disabilita TUTTI i collider del boss (non solo quello principale)
        // Questo impedisce che il corpo morto blocchi il cammino del giocatore
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        // 3. Disabilita lo script per evitare che Update() continui a girare inutilmente
        this.enabled = false; 
        
        // 4. Distruggi dopo 5 secondi
        Destroy(gameObject, 5f); 
    }
}