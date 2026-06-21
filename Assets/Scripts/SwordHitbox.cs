using System.Collections.Generic;
using UnityEngine;
using StarterAssets;

namespace StarterAssets
{
    public class SwordHitbox : MonoBehaviour
    {
        public int damage = 10;
        private bool isCheckingHits = false;
        
        // Lista per ricordarsi chi abbiamo già colpito DURANTE QUESTA SPECIFICA HIT
        private List<Collider> alreadyHit = new List<Collider>();

        // Chiamato dall'Animation Event quando il fendente inizia a far danno
        public void StartHitboxCheck(int damageForThisHit)
        {
            damage = damageForThisHit;
            isCheckingHits = true;
            alreadyHit.Clear(); // Resettiamo la lista dei bersagli per la nuova hit
        }

        // Chiamato dall'Animation Event quando il fendente finisce
        public void StopHitboxCheck()
        {
            isCheckingHits = false;
            alreadyHit.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isCheckingHits) return;

            // Se è un nemico e non lo abbiamo ancora colpito in questo fendente
            if (other.CompareTag("Enemy") && !alreadyHit.Contains(other))
            {
                // Cerca la salute sul collider o nel padre
                EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
                if (enemyHealth == null)
                {
                    enemyHealth = other.GetComponentInParent<EnemyHealth>();
                }

                // Se non trova il componente (perché il nemico è morto e lo ha distrutto), esce senza fare nulla
                if (enemyHealth == null) return; 

                // Registra il colpo
                alreadyHit.Add(other);

                // Infligge il danno
                Debug.Log($"Colpito {other.name} per {damage} danni!");
                enemyHealth.TakeDamage(damage);
            }
        }
    }
}