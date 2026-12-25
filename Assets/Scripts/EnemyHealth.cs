using UnityEngine;
using UnityEngine.Events;

namespace StarterAssets
{
    public class EnemyHealth : MonoBehaviour
    {
        [Header("Parametri Vitali")]
        public int maxHealth = 100;
        public int currentHealth;

        [Header("Eventi (Generici)")]
        public UnityEvent<int, int> OnHealthChanged;
        public UnityEvent OnDeath;

        private bool _isDead = false;

        public bool IsDead => _isDead;

        // Damage cannot push health below this (PrologueLastStand).
        public int MinHealth { get; set; }

        void Awake()
        {
          currentHealth = maxHealth;

          // Attack events fire off screen too, so the bones carrying the weapon colliders must keep moving.
          if (TryGetComponent(out Animator animator)) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        public void TakeDamage(int damage)
        {
          if (_isDead) return;

          currentHealth -= damage;
          currentHealth = Mathf.Clamp(currentHealth, MinHealth, maxHealth);

          OnHealthChanged?.Invoke(currentHealth, maxHealth);

          if (currentHealth <= 0)
          {
            Die();
          }
        }

        private void Die()
        {
          if (_isDead) return;
          _isDead = true;

          AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyKillClip);

          OnDeath?.Invoke();
          Debug.Log($"{gameObject.name} è stato sconfitto!");

          BossShardDrop shardDrop = GetComponent<BossShardDrop>();

          BossAI boss = GetComponent<BossAI>();
          if (boss != null)
          {
            shardDrop?.DropShard();
            boss.Die();
            return;
          }

          Collider[] allColliders = GetComponentsInChildren<Collider>();
          foreach (Collider col in allColliders)
          {
            col.enabled = false;
          }

          UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
          if (agent != null)
          {
            agent.isStopped = true;
            agent.enabled = false;
          }

          EnemyAI ai = GetComponent<EnemyAI>();
          if (ai != null) ai.enabled = false;

          Animator anim = GetComponent<Animator>();
          if (anim != null)
          {
            anim.fireEvents = false; // the attack blending out would re-open the weapon collider
            anim.SetTrigger("Death");
          }

          Destroy(gameObject, 4f);
        }
    }
}
