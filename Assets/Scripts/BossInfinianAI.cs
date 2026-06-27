using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class BossInfinianAI : MonoBehaviour
{
    [Header("Riferimenti")]
    public Transform player;
    private NavMeshAgent agent;
    private Animator anim;

    [Header("Distanze di Combattimento")]
    public float attackRange = 18f; // Distanza ideale per lanciare magie
    
    [Header("Tempi")]
    public float timeBetweenAttacks = 2.5f;
    private float attackTimer;

    [Header("Punti di Lancio (Spawn Points)")]
    [Tooltip("Inserire i Transform figli delle mani. Indici suggeriti:\n0 = Top Right\n1 = Top Left\n2 = Bottom Right\n3 = Bottom Left")]
    public Transform[] handCastPoints; 
    public Transform chestCastPoint; // Punto centrale per l'attacco a 4 mani

    [Header("Prefabs Incantesimi")]
    public GameObject basicProjectilePrefab;     // Attacchi 0 e 1
    public GameObject massiveProjectilePrefab;   // Attacco 2
    public GameObject selfAoEPrefab;             // Attacco 3
    public GameObject delayedGroundAoEPrefab;    // Attacco 4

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
    }

    void Update()
    {
        if (isDead || player == null) return;

        anim.SetFloat("Speed", agent.velocity.magnitude);

        if (isAttacking)
        {
            // Failsafe per sbloccare l'animazione se si incastra
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) 
            {
                Debug.Log("Forzato sblocco manuale!");
                FinishAttack();
            }
            
            agent.isStopped = true; 
            return; 
        }

        attackTimer -= Time.deltaTime;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Movimento: se è fuori range si avvicina, altrimenti si ferma e mira il player
        if (distanceToPlayer > attackRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            agent.isStopped = true;
            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        if (attackTimer <= 0f && distanceToPlayer <= attackRange)
        {
            DecideAttack(distanceToPlayer);
        }
    }

    void DecideAttack(float distance)
    {
        // Seleziona casualmente uno dei 5 attacchi (da 0 a 4)
        int randomAttack = Random.Range(0, 5);
        
        // Logica di sicurezza: Non fare l'AoE su se stesso se il player è troppo lontano (es. > 8 metri)
        if (randomAttack == 3 && distance > 8f) 
        {
            randomAttack = 4; // Sostituisci con l'attacco mirato a terra
        }

        TriggerAttack(randomAttack);
    }

    void TriggerAttack(int attackType)
    {
        isAttacking = true;
        anim.SetInteger("AttackType", attackType);
        anim.SetTrigger("Attack");
        
        attackTimer = timeBetweenAttacks;
    }

    // ==========================================
    // --- EVENTI ANIMAZIONE: LANCIO MAGIE ---
    // ==========================================

    // Richiamato per Attacco Singolo e Attacco Doppio. Nell'Animation Event imposta il campo "Int" a 0 (Destra) o 1 (Sinistra)

    public void CastSpellFromHand(int handIndex)
{
    if (handIndex < 0 || handIndex >= handCastPoints.Length) return;
    if (handCastPoints[handIndex] == null || basicProjectilePrefab == null) return;

    Vector3 aimDir = (player.position + Vector3.up * 1.5f) - handCastPoints[handIndex].position;
    GameObject spell = Instantiate(
        basicProjectilePrefab,
        handCastPoints[handIndex].position,
        Quaternion.LookRotation(aimDir)
    );

    spell.GetComponent<ProjectileHit>()?.SetOwner(gameObject);
}

public void CastMassiveSpell()
{
    if (massiveProjectilePrefab != null && chestCastPoint != null)
    {
        Vector3 aimDir = (player.position + Vector3.up * 1.5f) - chestCastPoint.position;
        GameObject spell = Instantiate(
            massiveProjectilePrefab,
            chestCastPoint.position,
            Quaternion.LookRotation(aimDir)
        );

        spell.GetComponent<ProjectileHit>()?.SetOwner(gameObject);
    }
}

public void CastSelfAoE()
{
    if (selfAoEPrefab != null)
    {
        GameObject aoe = Instantiate(selfAoEPrefab, transform.position, Quaternion.identity);
        aoe.GetComponent<InstantAoE>()?.SetOwner(gameObject);
    }
}

public void CastDelayedGroundAoE()
{
    if (delayedGroundAoEPrefab != null && player != null)
    {
        Vector3 targetPos = player.position;
        targetPos.y = 0f;

        GameObject aoe = Instantiate(delayedGroundAoEPrefab, targetPos, Quaternion.identity);
        aoe.GetComponent<DelayedAoE>()?.SetOwner(gameObject);
    }
}

    // Da posizionare SEMPRE alla fine di ogni singola clip di animazione di attacco
    public void FinishAttack()
    {
        isAttacking = false;
        anim.ResetTrigger("Attack");
    }

    // ==========================================
    // --- GESTIONE MORTE ---
    // ==========================================

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        
        // 1. Ferma AI, logiche in corso e fai partire l'animazione
        isAttacking = false;
        agent.isStopped = true;
        agent.enabled = false; 
        anim.SetTrigger("Death"); 
        
        // 2. Disabilita TUTTI i collider per evitare ostruzioni del corpo morto
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        // 3. Disabilita questo script e prepara la distruzione
        this.enabled = false; 
        Destroy(gameObject, 5f); 
    }
}
