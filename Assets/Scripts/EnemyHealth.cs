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
            _isDead = true;
            OnDeath?.Invoke();
            Debug.Log($"{gameObject.name} è stato sconfitto!");
            
            // Spegne tutti i collider immediatamente
            Collider[] allColliders = GetComponentsInChildren<Collider>();
            foreach (Collider col in allColliders)
            {
                col.enabled = false;
            }

            // --- FIX RADICALE ---
            // Rimuove lo script della salute dal nemico all'istante.
            // In questo modo, qualsiasi trigger successivo in questo frame vedrà "enemyHealth == null"
            Destroy(this); 
            // --------------------

            // Il GameObject principale viene rimosso dopo i classici 2 secondi
            Destroy(gameObject, 2f);
        }
    }
}