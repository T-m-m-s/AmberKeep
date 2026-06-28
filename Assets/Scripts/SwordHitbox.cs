using System.Collections.Generic;
using UnityEngine;

namespace StarterAssets
{
    public class SwordHitbox : MonoBehaviour
    {
        public int damage = 10;
        
        [Header("Configurazione Collisioni")]
        public LayerMask enemyLayer;
        
        private bool isCheckingHits = false;
        // Cambiato in HashSet<EnemyHealth> per tracciare il componente di salute, non il collider
        private HashSet<EnemyHealth> alreadyHit = new HashSet<EnemyHealth>();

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

            // Verifica il layer
            if (((1 << other.gameObject.layer) & enemyLayer) != 0)
            {
                // Cerca la salute sul collider o nel padre (il boss)
                EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
                if (enemyHealth == null) enemyHealth = other.GetComponentInParent<EnemyHealth>();

                // Se non troviamo una salute, non è un nemico che vogliamo colpire
                if (enemyHealth == null) return;

                // Controlliamo se abbiamo già inflitto danno a QUESTO specifico componente di salute
                if (!alreadyHit.Contains(enemyHealth))
                {
                    alreadyHit.Add(enemyHealth);
                    enemyHealth.TakeDamage(damage);
                }
            }
        }
    }
}