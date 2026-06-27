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
        // Passa due dati: (vitaCorrente, vitaMassima) alla barra della vita
          public UnityEvent<int, int> OnHealthChanged;
        public UnityEvent OnDeath;

        private bool _isDead = false;

        public bool IsDead => _isDead;

        void Awake()
        {
          currentHealth = maxHealth;
        }

        public void TakeDamage(int damage)
        {
          if (_isDead) return;

          currentHealth -= damage;
          currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

          // Notifica il cambio vita alla barra UI (se registrata)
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

          OnDeath?.Invoke();
          Debug.Log($"{gameObject.name} è stato sconfitto!");

          BossShardDrop shardDrop = GetComponent<BossShardDrop>();

          // Controllo Boss: Amber Dragonkin
          BossAmberDragonkinAI amberBoss = GetComponent<BossAmberDragonkinAI>();
          if (amberBoss != null)
          {
            shardDrop?.DropShard();
            amberBoss.Die();
            return;
          }

          // Controllo Boss: Skeleton
          BossSkeletonAI skeletonBoss = GetComponent<BossSkeletonAI>();
          if (skeletonBoss != null)
          {
            shardDrop?.DropShard();
            skeletonBoss.Die();
            return;
          }

          // Controllo Boss: Infinian
          BossInfinianAI casterBoss = GetComponent<BossInfinianAI>();
          if (casterBoss != null)
          {
            shardDrop?.DropShard();
            casterBoss.Die();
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
          if (anim != null) anim.SetTrigger("Death");

          Destroy(gameObject, 4f);
        }
    }
}
