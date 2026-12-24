using UnityEngine;

public class BossAmberDragonkinAI : BossAI
{
    [Header("Distanze di Combattimento")]
    public float meleeRange = 4.5f;
    public float projectileRange = 12f;
    // Just under the slam's measured reach (3.0 m on the prefab).
    public float slamRange = 2.8f;

    [Header("Gestione Hitbox Ali (Melee)")]
    public Collider[] leftWingColliders;          
    public Collider[] rightWingColliders;
    
    // Array nascosti per i danni
    private EnemyWeaponDamage[] leftWingDamages;       
    private EnemyWeaponDamage[] rightWingDamages;   

    [Header("Setup Attacco Ranged")]
    public GameObject projectilePrefab;            
    public Transform shootSpawnPoint; 
    [Header("Setup Attacco AoE (Schianto)")]
    public Transform slamImpactPoint; 
    public float slamRadius = 3.5f;            
    public int slamDamage = 40;              
    public LayerMask playerLayer;     

    protected override void Start()
    {
        base.Start();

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

        ShareGuard(leftWingDamages);
        ShareGuard(rightWingDamages);
        DisableLeftWingHitbox();
        DisableRightWingHitbox();
    }

    // One swing of a wing hits once, whichever of its colliders touches first.
    static void ShareGuard(EnemyWeaponDamage[] wing)
    {
        EnemyWeaponDamage first = System.Array.Find(wing, damage => damage != null);
        foreach (EnemyWeaponDamage damage in wing)
        {
            if (damage != null) damage.ShareGuard(first);
        }
    }

    protected override void UpdateIdle()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);

        if (attackTimer <= 0f)
        {
            float distanceToPlayer = DistanceToPlayer();
            if (distanceToPlayer <= projectileRange) DecideAttack(distanceToPlayer);
        }
    }

    void DecideAttack(float distance)
    {
        FacePlayer();

        if (distance <= meleeRange)
        {
            // 0-2 wing swings, 3 the slam, offered only when it can reach.
            TriggerAttack(Random.Range(0, distance <= slamRange ? 4 : 3));
        }
        else
        {
            TriggerAttack(4);
        }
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

    public override void FinishAttack()
    {
        base.FinishAttack();
        DisableLeftWingHitbox();
        DisableRightWingHitbox(); 
    }

    // --- EVENTO ANIMAZIONE DA METTERE NELL'ATTACCO RANGED (4) ---

    public void FireProjectile()
    {
        if (projectilePrefab != null && shootSpawnPoint != null)
        {
            Vector3 aimDir = (player.position + Vector3.up * 1.5f) - shootSpawnPoint.position;
            AudioManager.Instance.PlaySFX(AudioManager.Instance.dragonCastClip);
            GameObject fireball = Instantiate(projectilePrefab, shootSpawnPoint.position, Quaternion.LookRotation(aimDir));
            fireball.GetComponent<ProjectileHit>()?.SetOwner(gameObject);
        }
    }

    // --- EVENTO ANIMAZIONE DA METTERE NELL'ATTACCO AoE (3) ---

    public void ExecuteAoESlam()
    {
        if (slamImpactPoint == null) return;

        Collider[] hits = Physics.OverlapSphere(slamImpactPoint.position, slamRadius, playerLayer);
        PlayerStats.HitArea(hits, slamDamage, slamImpactPoint.position, gameObject);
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
}
