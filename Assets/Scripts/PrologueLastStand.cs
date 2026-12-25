using System.Collections;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;

// Prologue boss only: it cannot die. At 1 HP the player earns the reward and the boss ends the fight.
[RequireComponent(typeof(EnemyHealth), typeof(BossInfinianAI))]
public class PrologueLastStand : MonoBehaviour
{
    [SerializeField] private CollectibleData reward;
    [SerializeField] private float telegraphSeconds = 3f;
    [Tooltip("How long the blast is seen before it kills: death opens the story, which covers the screen.")]
    [SerializeField] private float impactDelay = 0.6f;
    [Tooltip("Size of the telegraph and blast effects, as a multiple of the boss's normal spells.")]
    [SerializeField] private float blastScale = 8f;
    [SerializeField] private string castState = "Attack_A";

    private EnemyHealth health;
    private bool started;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        health.MinHealth = 1;
        health.OnHealthChanged.AddListener(HandleHealthChanged);
    }

    private void HandleHealthChanged(int current, int max)
    {
        if (started || current > health.MinHealth) return;
        started = true;

        GiveReward();
        StartCoroutine(Blast());
    }

    private void GiveReward()
    {
        // AddCollectible refuses a second copy, so a reward saved before a reload is not granted again.
        if (CollectiblesInventory.Instance == null || !CollectiblesInventory.Instance.AddCollectible(reward)) return;

        AudioManager.Instance.PlaySFX(AudioManager.Instance.pickUpClip);
        TopRightPopupUI.Instance?.Show(reward.itemName, reward.effectText, reward.icon, 4f);
    }

    private IEnumerator Blast()
    {
        BossInfinianAI ai = GetComponent<BossInfinianAI>();
        ai.FinishAttack();
        ai.CancelInvoke();
        ai.enabled = false;

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        agent.isStopped = true;
        agent.velocity = Vector3.zero;

        // The cast clip is only for show: its events, and those of the attack blending out, would cast real spells.
        Animator anim = GetComponent<Animator>();
        anim.fireEvents = false;
        anim.ResetTrigger("Attack");
        anim.SetFloat("Speed", 0f);
        anim.CrossFadeInFixedTime(castState, 0.2f, 0, 0f);

        AudioManager.Instance.PlaySFX(AudioManager.Instance.casterAoeMarkerClip);
        GameObject warning = Spawn(ai.delayedGroundAoEPrefab);
        DelayedAoE marker = warning.GetComponent<DelayedAoE>();
        marker.enabled = false;
        if (marker.explosionVisual != null) marker.explosionVisual.SetActive(false);
        if (marker.telegraphVisual != null) marker.telegraphVisual.SetActive(true);

        yield return new WaitForSeconds(telegraphSeconds);

        Destroy(warning);
        AudioManager.Instance.PlaySFX(AudioManager.Instance.casterAoeExplosionClip);
        GameObject blast = Spawn(ai.selfAoEPrefab);
        blast.GetComponent<InstantAoE>().enabled = false; // visual only

        yield return new WaitForSeconds(impactDelay);

        PlayerStats player = FindAnyObjectByType<PlayerStats>();
        yield return new WaitUntil(() => !player.IsDead); // dead to something else: kill the respawned player

        // Not ReceiveHit: nothing avoids this one, and there is no range.
        player.TakeDamage(float.MaxValue, gameObject);
    }

    private GameObject Spawn(GameObject prefab)
    {
        GameObject effect = Instantiate(prefab, transform.position, Quaternion.identity);
        effect.transform.localScale *= blastScale;

        foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = particles.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        return effect;
    }
}
