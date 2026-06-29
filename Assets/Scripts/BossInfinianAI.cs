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
    public float attackRange = 18f;
    
    [Header("Tempi")]
    public float timeBetweenAttacks = 2.5f;
    private float attackTimer;

    [Header("Punti di Lancio (Spawn Points)")]
    [Tooltip("Inserire i Transform figli delle mani. Indici suggeriti:\n0 = Top Right\n1 = Top Left\n2 = Bottom Right\n3 = Bottom Left")]
    public Transform[] handCastPoints; 
    public Transform chestCastPoint;

    [Header("Prefabs Incantesimi")]
    public GameObject basicProjectilePrefab;
    public GameObject massiveProjectilePrefab;
    public GameObject selfAoEPrefab;
    public GameObject delayedGroundAoEPrefab;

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
        int randomAttack = Random.Range(0, 5);
        
        if (randomAttack == 3 && distance > 8f) 
        {
            randomAttack = 4;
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
        AudioManager.Instance.PlaySFX(AudioManager.Instance.casterProjectileClip);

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
            AudioManager.Instance.PlaySFX(AudioManager.Instance.casterProjectileClip);

            spell.GetComponent<ProjectileHit>()?.SetOwner(gameObject);
        }
    }

    public void CastSelfAoE()
    {
        if (selfAoEPrefab != null)
        {            
            AudioManager.Instance.PlaySFX(AudioManager.Instance.casterAoeExplosionClip);
            GameObject aoe = Instantiate(selfAoEPrefab, transform.position, Quaternion.identity);
            aoe.GetComponent<InstantAoE>()?.SetOwner(gameObject);
        }
    }

    public void CastDelayedGroundAoE()
    {
        if (delayedGroundAoEPrefab != null && player != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.casterAoeMarkerClip);

            Vector3 targetPos = player.position;
            targetPos.y = 0f;

            GameObject aoe = Instantiate(delayedGroundAoEPrefab, targetPos, Quaternion.identity);
            aoe.GetComponent<DelayedAoE>()?.SetOwner(gameObject);
            
            float delayTime = 2f;
            Invoke("PlayDelayedExplosionSound", delayTime);
        }
    }

    private void PlayDelayedExplosionSound()
    {
        AudioManager.Instance.PlaySFX(AudioManager.Instance.casterAoeExplosionClip);
    }

    public void FinishAttack()
    {
        isAttacking = false;
        anim.ResetTrigger("Attack");
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;
        
        isAttacking = false;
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
