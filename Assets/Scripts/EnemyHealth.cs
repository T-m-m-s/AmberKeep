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

            // 1) Boss Amber
            BossAmberDragonkinAI amberBoss = GetComponent<BossAmberDragonkinAI>();
            if (amberBoss != null)
            {
                amberBoss.Die();
                return;
            }

            // 2) Boss Skeleton
            BossSkeletonAI skeletonBoss = GetComponent<BossSkeletonAI>();
            if (skeletonBoss != null)
            {
                skeletonBoss.Die();
                return;
            }

            // 3) Nemici standard
            Destroy(gameObject, 2f);
        }
    }
}