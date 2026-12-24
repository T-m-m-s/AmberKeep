using UnityEngine;

public class BossSkeletonAI : BossAI
{
    [Header("Distanze di Combattimento")]
    public float meleeRange = 4f;
    public float spitRange = 12f;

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

    // Just under the slam's measured reach (4.5 m on the prefab).
    public float slamRange = 4.2f;
    public float maxChargeTime = 6f;

    // Variabili di stato
    private bool isCharging = false; 
    private float chargeTime;
    private float stoppingDistance;

    protected override void Start()
    {
        base.Start();
        stoppingDistance = agent.stoppingDistance;

        if (weaponCollider != null)
        {
            bossWeaponDamage = weaponCollider.GetComponent<EnemyWeaponDamage>();
            weaponCollider.enabled = false;
        }
    }

    protected override void UpdateAttack()
    {
        if (!isCharging)
        {
            agent.isStopped = true; 
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(player.position);
        chargeTime += Time.deltaTime;

        if (DistanceToPlayer() <= slamRange || chargeTime >= maxChargeTime)
        {
            isCharging = false; 
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            anim.SetTrigger("Slam");
        }
    }

    protected override void UpdateIdle()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);

        if (attackTimer <= 0f)
        {
            DecideAttack(DistanceToPlayer());
        }
    }

    void DecideAttack(float distance)
    {
        FacePlayer();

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

    protected override void TriggerAttack(int attackType)
    {
        if (attackType == 3)
        {
            StartChargeMovement();
            // The prefab's stopping distance leaves almost no margin to reach slamRange.
            agent.stoppingDistance = Mathf.Min(stoppingDistance, slamRange - 1f);
        }
        else
        {
            isCharging = false;
        }

        base.TriggerAttack(attackType);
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
            GameObject spit = Instantiate(spitPrefab, mouthSpawnPoint.position, Quaternion.LookRotation(aimDir));
            spit.GetComponent<ProjectileHit>()?.SetOwner(gameObject);
        }
    }

    public void StartChargeMovement()
    {
        isCharging = true;
        chargeTime = 0f;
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

    public override void FinishAttack()
    {
        base.FinishAttack();
        anim.ResetTrigger("Slam");
        isCharging = false;
        agent.stoppingDistance = stoppingDistance;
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
}
