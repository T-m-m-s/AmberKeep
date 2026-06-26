using System.Collections.Generic;
using UnityEngine;

namespace StarterAssets
{
    public class SwordHitbox : MonoBehaviour
    {
        public int damage = 10;
        
        [Header("Configurazione Collisioni")]
        public LayerMask enemyLayer; // Trascina qui il layer "Enemy" dall'Inspector
        
        private bool isCheckingHits = false;
        private List<Collider> alreadyHit = new List<Collider>();

        public void StartHitboxCheck(int damageForThisHit)
        {
            damage = damageForThisHit;
            isCheckingHits = true;
            alreadyHit.Clear();
        }

        public void StopHitboxCheck()
        {
            isCheckingHits = false;
            alreadyHit.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isCheckingHits) return;

            // CONTROLLO LAYER: Verifica se il layer dell'oggetto colpito è tra quelli selezionati nella mask
            if (((1 << other.gameObject.layer) & enemyLayer) != 0 && !alreadyHit.Contains(other))
            {
                // Cerca la salute sul collider o nel padre
                EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
                if (enemyHealth == null) enemyHealth = other.GetComponentInParent<EnemyHealth>();

                if (enemyHealth == null) return; 

                alreadyHit.Add(other);
                enemyHealth.TakeDamage(damage);
            }
        }
    }
}