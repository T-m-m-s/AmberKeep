using UnityEngine;
using UnityEngine.AI;

public class BossSkeletonAI : MonoBehaviour
{
    [Header("Riferimenti")]
    public Transform player;
    private NavMeshAgent agent;
    private Animator anim;

    [Header("Distanze di Combattimento")]
    public float meleeRange = 4f;
    public float spitRange = 12f;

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
            weaponCollider.enabled = false;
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
                agent.isStopped = false;
                agent.SetDestination(player.position);

                if (distanceToPlayer <= meleeRange)
                {
                    isCharging = false; 
                    agent.isStopped = true;
                    anim.SetTrigger("Slam");
                }
            }
            else
            {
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

        if (distance <= meleeRange)
        {
            int randomMelee = Random.Range(0, 3);
            TriggerAttack(randomMelee);
        }
        else if (distance > meleeRange && distance <= spitRange)
        {
            TriggerAttack(4);
        }
        else if (distance > spitRange)
        {
            TriggerAttack(3);
        }
    }

    void TriggerAttack(int attackType)
    {
        isAttacking = true;
        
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
            Vector3 aimDir = (player.position + Vector3.up * 1.5f) - mouthSpawnPoint.position;
            AudioManager.Instance.PlaySFX(AudioManager.Instance.spitCastClip);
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
        PlayerStats.HitArea(hits, slamDamage, slamImpactPoint.position, gameObject);
    }

    public void FinishAttack()
    {
        isAttacking = false;
        isCharging = false;
        DisableWeaponHitbox(); 
    }

    private void OnDrawGizmosSelected()
    {
        if (slamImpactPoint != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawWireSphere(slamImpactPoint.position, slamRadius);
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, meleeRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, spitRange);
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        
        agent.isStopped = true;
        agent.enabled = false; 
        anim.SetTrigger("Death");
        
        Collider[] colliders = GetComponentsInChildren<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        this.enabled = false; 
        
        Destroy(gameObject, 5f); 
    }
}