using UnityEngine;
using UnityEngine.AI;

public abstract class BossAI : MonoBehaviour
{
    [Header("Riferimenti")]
    public Transform player;
    protected NavMeshAgent agent;
    protected Animator anim;

    [Header("Tempi")]
    public float timeBetweenAttacks = 2.5f;
    [SerializeField] protected float maxAttackDuration = 10f;
    protected float attackTimer;

    protected bool isAttacking = false;
    protected bool isDead = false;
    private float attackTime;
    private float idleTime;

    protected virtual void Start()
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
            UpdateAttack();
            RecoverStuckAttack();
            return;
        }

        attackTimer -= Time.deltaTime;
        UpdateIdle();
    }

    protected virtual void UpdateAttack() => agent.isStopped = true;

    protected abstract void UpdateIdle();

    // Attacks end with a FinishAttack event on the clip's last frame, which a blended transition can skip.
    private void RecoverStuckAttack()
    {
        bool idle = anim.GetCurrentAnimatorStateInfo(0).IsName("Locomotion") && !anim.IsInTransition(0);
        idleTime = idle ? idleTime + Time.deltaTime : 0f;
        attackTime += Time.deltaTime;

        if (idleTime > 0.5f)
        {
            FinishAttack();
        }
        else if (attackTime > maxAttackDuration)
        {
            FinishAttack();
            anim.CrossFade("Locomotion", 0.25f);
        }
    }

    protected float DistanceToPlayer() => Vector3.Distance(transform.position, player.position);

    protected void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized);
    }

    protected virtual void TriggerAttack(int attackType)
    {
        isAttacking = true;
        attackTime = 0f;
        idleTime = 0f;
        anim.SetInteger("AttackType", attackType);
        anim.SetTrigger("Attack");

        attackTimer = timeBetweenAttacks;
    }

    public virtual void FinishAttack()
    {
        isAttacking = false;
        anim.ResetTrigger("Attack");
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        // 1. Ferma AI e Animator
        isAttacking = false;
        agent.isStopped = true;
        agent.enabled = false;
        anim.fireEvents = false; // the attack blending out would re-open a hitbox, or fire a slam or spit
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
