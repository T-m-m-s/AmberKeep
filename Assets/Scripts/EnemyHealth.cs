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

            // Notifica al gioco (e alla UI) che l'entità è morta
            OnDeath?.Invoke();
            Debug.Log($"{gameObject.name} è stato sconfitto!");

            // Controllo Boss: Amber Dragonkin
            BossAmberDragonkinAI amberBoss = GetComponent<BossAmberDragonkinAI>();
            if (amberBoss != null)
            {
                amberBoss.Die();
                return; // Esce dal metodo, la morte è gestita dallo script del boss
            }

            // Controllo Boss: Skeleton
            BossSkeletonAI skeletonBoss = GetComponent<BossSkeletonAI>();
            if (skeletonBoss != null)
            {
                skeletonBoss.Die();
                return; // Esce dal metodo, la morte è gestita dallo script del boss
            }

            BossInfinianAI casterBoss = GetComponent<BossInfinianAI>();
            if (casterBoss != null)
            {
                casterBoss.Die();
                return; // Esce, lasciando gestire la morte allo script BossInfinianAI
            }

            // ---------------------------------------------------------
            // --- LOGICA NEMICI STANDARD (Eseguita solo se NON è un boss) ---
            // ---------------------------------------------------------

            // Disabilita immediatamente tutte le collisioni per non fare danni da morto
            Collider[] allColliders = GetComponentsInChildren<Collider>();
            foreach (Collider col in allColliders)
            {
                col.enabled = false;
            }

            // Ferma il NavMeshAgent per inchiodarlo sul posto
            UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }

            // Disabilita la logica dell'IA (così non prova più ad attaccare o inseguire)
            EnemyAI ai = GetComponent<EnemyAI>();
            if (ai != null) ai.enabled = false;

            // Fai partire l'animazione
            Animator anim = GetComponent<Animator>();
            if (anim != null) anim.SetTrigger("Death");

            // Distruzione ritardata (dai tempo all'animazione di finire, es. 4 secondi)
            Destroy(gameObject, 4f);
        }
    }
}