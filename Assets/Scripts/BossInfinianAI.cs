using UnityEngine;

public class BossInfinianAI : BossAI
{
    [Header("Distanze di Combattimento")]
    public float attackRange = 18f;
    
    [Header("Punti di Lancio (Spawn Points)")]
    [Tooltip("Inserire i Transform figli delle mani. Indici suggeriti:\n0 = Top Right\n1 = Top Left\n2 = Bottom Right\n3 = Bottom Left")]
    public Transform[] handCastPoints; 
    public Transform chestCastPoint;

    [Header("Prefabs Incantesimi")]
    public GameObject basicProjectilePrefab;
    public GameObject massiveProjectilePrefab;
    public GameObject selfAoEPrefab;
    public GameObject delayedGroundAoEPrefab;

    protected override void UpdateIdle()
    {
        float distanceToPlayer = DistanceToPlayer();

        if (distanceToPlayer > attackRange)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
        else
        {
            agent.isStopped = true;
            FacePlayer();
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
}
