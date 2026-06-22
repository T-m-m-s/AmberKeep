using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    // Gli stati in cui può trovarsi il nemico
    public enum EnemyState { Patrol, Chase, Attack }
    
    [Header("Stato Attuale")]
    public EnemyState currentState = EnemyState.Patrol;

    [Header("Riferimenti")]
    public Transform player;
    private NavMeshAgent agent;
    private Animator animator;

    [Header("Parametri di Vista e Attacco")]
    public float sightRange = 12f;   // Distanza da cui ti vede
    public float attackRange = 2.5f; // Distanza da cui inizia a colpire

    [Header("Pattugliamento")]
    public float patrolRadius = 8f;  // Quanto cammina lontano quando gira a vuoto

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        // Se non trascini il player nell'inspector, lo cerca da solo usando il Tag
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) 
            {
                player = playerObj.transform; // <--- Ora lo assegna davvero!
            }
        }
    }

    void Update()
    {
        if (player == null) return;

        // Calcola quanto è lontano il giocatore
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // Macchina a Stati: decide cosa fare in base allo stato attuale
        switch (currentState)
        {
            case EnemyState.Patrol:
                LogicaPattugliamento(distanceToPlayer);
                break;
            case EnemyState.Chase:
                LogicaInseguimento(distanceToPlayer);
                break;
            case EnemyState.Attack:
                LogicaAttacco(distanceToPlayer);
                break;
        }
    }

    void LogicaPattugliamento(float distance)
    {
        // Se l'animator ha un parametro "Speed" (float), gli diciamo che sta camminando piano
        if (animator != null) animator.SetFloat("Speed", 0.5f);

        // Se il nemico è arrivato vicino alla sua destinazione di pattuglia o non ne ha una...
        if (!agent.hasPath || agent.remainingDistance < 1.5f)
        {
            // Sceglie un punto a caso sulla mappa attorno a lui
            Vector3 randomPoint = transform.position + Random.insideUnitSphere * patrolRadius;
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }

        // Se il player entra nel raggio visivo, passa all'inseguimento!
        if (distance <= sightRange)
        {
            currentState = EnemyState.Chase;
        }
    }

    void LogicaInseguimento(float distance)
    {
        // Dice all'animator che sta correndo (Speed = 1)
        if (animator != null) animator.SetFloat("Speed", 1.0f);

        // Dice al NavMesh di andare dritto verso la posizione del giocatore
        agent.SetDestination(player.position);

        // Se il player scappa troppo lontano, torna a pattugliare
        if (distance > sightRange)
        {
            currentState = EnemyState.Patrol;
        }
        
        // Se è abbastanza vicino, passa all'attacco!
        if (distance <= attackRange)
        {
            currentState = EnemyState.Attack;
        }
    }

    void LogicaAttacco(float distance)
    {
        // Ci si ferma sul posto per tirare il fendente
        agent.SetDestination(transform.position);

        // Forza il nemico a guardare sempre in faccia il giocatore (solo sull'asse Y per evitare che si inclini)
        Vector3 lookTarget = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(lookTarget);

        // --- QUI AGGIUNGEREMO IL TRIGGER DELL'ANIMAZIONE DI ATTACCO ---
        // Ad esempio: if (puòAttaccare) { animator.SetTrigger("Attack_Base"); }

        // Se il giocatore si allontana, ricomincia a inseguirlo
        if (distance > attackRange)
        {
            currentState = EnemyState.Chase;
        }
    }

    // Disegna i raggi nell'Editor per aiutarti visivamente a bilanciare le distanze
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange); // Cerchio giallo = Vista
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange); // Cerchio rosso = Attacco
    }
}