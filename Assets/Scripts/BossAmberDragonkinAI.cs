using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class BossAmberDragonkinAI : MonoBehaviour
{
    [Header("Riferimenti")]
    public Transform player;
    private NavMeshAgent agent;
    private Animator anim;

    [Header("Distanze di Combattimento")]
    public float meleeRange = 4.5f;     // Distanza per gli attacchi base con le ali
    public float projectileRange = 12f; // Distanza per l'attacco ranged
    
    [Header("Tempi")]
    public float timeBetweenAttacks = 2.5f;
    private float attackTimer;

    [Header("Gestione Hitbox Ali (Melee)")]
    // Usiamo gli array [] per contenere tutti i collider delle singole ossa
    public Collider[] leftWingColliders;          
    public Collider[] rightWingColliders;
    
    // Array nascosti per i danni
    private EnemyWeaponDamage[] leftWingDamages;       
    private EnemyWeaponDamage[] rightWingDamages;   

    [Header("Setup Attacco Ranged")]
    public GameObject projectilePrefab;            
    public Transform shootSpawnPoint; // Il punto da cui lancia il proiettile (es. bocca o petto)

    [Header("Setup Attacco AoE (Schianto)")]
    public Transform slamImpactPoint; // Punto a terra (es. tra i piedi del boss) in cui si genera l'onda d'urto
    public float slamRadius = 3.5f;            
    public int slamDamage = 40;              
    public LayerMask playerLayer;     

    // Variabili di stato
    private bool isAttacking = false;
    private bool isDead = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
            
        // Inizializza i danni delle due ali
        leftWingDamages = new EnemyWeaponDamage[leftWingColliders.Length];
        for (int i = 0; i < leftWingColliders.Length; i++)
        {
            if (leftWingColliders[i] != null)
                leftWingDamages[i] = leftWingColliders[i].GetComponent<EnemyWeaponDamage>();
        }

        rightWingDamages = new EnemyWeaponDamage[rightWingColliders.Length];
        for (int i = 0; i < rightWingColliders.Length; i++)
        {
            if (rightWingColliders[i] != null)
                rightWingDamages[i] = rightWingColliders[i].GetComponent<EnemyWeaponDamage>();
        }
    }

    void Update()
    {
        if (isDead || player == null) return;

        anim.SetFloat("Speed", agent.velocity.magnitude);

        if (isAttacking)
        {
            // Usa Keyboard.current.spaceKey.wasPressedThisFrame per il nuovo sistema
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) 
            {
                Debug.Log("Forzato sblocco manuale!");
                FinishAttack();
            }
            
            agent.isStopped = true; 
            return; 
        }

        attackTimer -= Time.deltaTime;

        agent.isStopped = false;
        agent.SetDestination(player.position);

        if (attackTimer <= 0f)
        {
            float distanceToPlayer = Vector3.Distance(transform.position, player.position);
            DecideAttack(distanceToPlayer);
        }
    }

    void DecideAttack(float distance)
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized);

        // resto invariato...
        if (distance <= meleeRange) {
            int randomMelee = Random.Range(0, 3);
            TriggerAttack(randomMelee);
        } else if (distance <= projectileRange) {
            TriggerAttack(4);
        } else {
            TriggerAttack(3);
        }
    }

    void TriggerAttack(int attackType)
    {
        isAttacking = true;
        anim.SetInteger("AttackType", attackType);
        anim.SetTrigger("Attack");
        
        attackTimer = timeBetweenAttacks;
    }

    // --- EVENTI ANIMAZIONE: ALA SINISTRA ---
    public void EnableLeftWingHitbox()
    {
        for (int i = 0; i < leftWingColliders.Length; i++)
        {
            if (leftWingColliders[i] != null) leftWingColliders[i].enabled = true;
            if (leftWingDamages[i] != null) leftWingDamages[i].ClearHit(); 
        }
    }

    public void DisableLeftWingHitbox()
    {
        foreach (Collider col in leftWingColliders)
        {
            if (col != null) col.enabled = false;
        }
    }

    // --- EVENTI ANIMAZIONE: ALA DESTRA ---
    public void EnableRightWingHitbox()
    {
        for (int i = 0; i < rightWingColliders.Length; i++)
        {
            if (rightWingColliders[i] != null) rightWingColliders[i].enabled = true;
            if (rightWingDamages[i] != null) rightWingDamages[i].ClearHit(); 
        }
    }

    public void DisableRightWingHitbox()
    {
        foreach (Collider col in rightWingColliders)
        {
            if (col != null) col.enabled = false;
        }
    }

    public void FinishAttack()
    {
        isAttacking = false;
        DisableLeftWingHitbox();
        DisableRightWingHitbox(); 
        anim.ResetTrigger("Attack");
    }

    // --- EVENTO ANIMAZIONE DA METTERE NELL'ATTACCO RANGED (4) ---

    public void FireProjectile()
    {
        if (projectilePrefab != null && shootSpawnPoint != null)
        {
            Vector3 aimDir = (player.position + Vector3.up * 1.5f) - shootSpawnPoint.position;
            Instantiate(projectilePrefab, shootSpawnPoint.position, Quaternion.LookRotation(aimDir));
        }
    }

    // --- EVENTO ANIMAZIONE DA METTERE NELL'ATTACCO AoE (3) ---

    public void ExecuteAoESlam()
    {
        if (slamImpactPoint == null) return;

        // Genera la sfera di impatto nel frame esatto in cui il boss tocca terra
        Collider[] hits = Physics.OverlapSphere(slamImpactPoint.position, slamRadius, playerLayer);
        
        foreach (Collider hit in hits)
        {
            Debug.Log("L'onda d'urto del boss alato ha colpito: " + hit.name);
            // Scommenta la riga sotto per applicare il danno al giocatore
            // hit.GetComponent<PlayerStats>()?.TakeDamage(slamDamage);
        }
    }

    // --- DEBUG VISIVO ---

    private void OnDrawGizmosSelected()
    {
        if (slamImpactPoint != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(slamImpactPoint.position, slamRadius);
        }
    }

    // --- GESTIONE MORTE ---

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