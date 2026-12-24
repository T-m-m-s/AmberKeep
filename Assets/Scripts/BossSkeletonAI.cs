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

    // Variabili di stato
    private bool isCharging = false; 

    protected override void Start()
    {
        base.Start();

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

        if (DistanceToPlayer() <= meleeRange)
        {
            isCharging = false; 
            agent.isStopped = true;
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
        isCharging = attackType == 3;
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

    public override void FinishAttack()
    {
        base.FinishAttack();
        anim.ResetTrigger("Slam");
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
}
