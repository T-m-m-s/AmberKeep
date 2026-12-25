using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase, Attack }
    
    [Header("Stato Attuale")]
    public EnemyState currentState = EnemyState.Patrol;

    [Header("Riferimenti")]
    public Transform player;
    private NavMeshAgent agent;
    private Animator animator;

    [Header("Parametri di Vista e Attacco")]
    public float sightRange = 12f;   
    public float attackRange = 3.5f; 

    [Header("Pattugliamento")]
    public float patrolRadius = 8f;  

    [Header("Fluidità Rotazione")]
    public float rotationSmoothSpeed = 8f;

    [Header("Ritardo Inseguimento")]
    public float chaseDelay = 1.0f; 
    private float chaseTimer = 0f;

    [Header("Attacco Fisico (Dinamico)")]
    [Tooltip("Probabilità (da 0 a 100) che il nemico scelga Attack 2 rispetto ad Attack 1")]
    public float attack2Probability = 30f; 

    [Tooltip("Tempo MINIMO di attesa tra la fine di un colpo e il successivo")]
    public float minTimeBetweenAttacks = 1.5f;

    [Tooltip("Tempo MASSIMO di attesa tra la fine di un colpo e il successivo")]
    public float maxTimeBetweenAttacks = 3.0f;

    private float attackTimer = 0f;
    private int locomotionState;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        // The NavMeshAgent moves the enemy: root motion on top of it pushes a stopping enemy back out of attackRange.
        if (animator != null) animator.applyRootMotion = false;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
    }

    void Update()
    {
        if (player == null) return;

        // The first state the Animator reports is walking/idle; any other one is a swing.
        if (locomotionState == 0 && animator != null) locomotionState = animator.GetCurrentAnimatorStateInfo(0).shortNameHash;

        Vector3 enemyPosFlat = new Vector3(transform.position.x, 0, transform.position.z);
        Vector3 playerPosFlat = new Vector3(player.position.x, 0, player.position.z);
        float distanceToPlayer = Vector3.Distance(enemyPosFlat, playerPosFlat);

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

    void ChangeState(EnemyState newState)
    {
        if (currentState == newState) return;
        currentState = newState;

        if (currentState == EnemyState.Attack)
        {
            if (agent != null)
            {
                agent.ResetPath();
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            if (animator != null) animator.SetFloat("Speed", 0f);
            
            chaseTimer = 0f; 
            attackTimer = 0f;
        }
        else
        {
            if (agent != null) agent.isStopped = false;
        }
    }

    void LogicaPattugliamento(float distance)
    {
        if (!agent.hasPath || agent.remainingDistance < 1.5f)
        {
            Vector3 randomPoint = transform.position + Random.insideUnitSphere * patrolRadius;
            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            {
                agent.SetDestination(hit.position);
            }
        }
        if (animator != null) animator.SetFloat("Speed", 0.5f);

        if (distance <= sightRange) ChangeState(EnemyState.Chase);
    }

    void LogicaInseguimento(float distance)
    {
        if (animator != null) animator.SetFloat("Speed", 1.0f);
        
        agent.SetDestination(player.position);

        if (distance > sightRange) ChangeState(EnemyState.Patrol);
        if (distance <= attackRange) ChangeState(EnemyState.Attack);
    }

    void LogicaAttacco(float distance)
    {
        Vector3 lookDirection = player.position - transform.position;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmoothSpeed * Time.deltaTime);
        }

        // The pause between attacks starts when the swing ends, not when it is triggered.
        bool swinging = animator != null && (animator.IsInTransition(0) || animator.GetCurrentAnimatorStateInfo(0).shortNameHash != locomotionState);

        if (attackTimer > 0 && !swinging)
        {
            attackTimer -= Time.deltaTime;
        }

        if (distance <= attackRange && attackTimer <= 0 && !swinging)
        {
            if (animator != null)
            {
                float randomChoice = Random.Range(0f, 100f);
                if (randomChoice <= attack2Probability) animator.SetTrigger("Attack2");
                else animator.SetTrigger("Attack1");
            }
            
            attackTimer = Random.Range(minTimeBetweenAttacks, maxTimeBetweenAttacks);
        }

        if (distance > attackRange)
        {
            chaseTimer += Time.deltaTime;
            if (chaseTimer >= chaseDelay) ChangeState(EnemyState.Chase);
        }
        else
        {
            if (chaseTimer > 0f)
            {
                attackTimer = 0f; 
            }
            chaseTimer = 0f;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}