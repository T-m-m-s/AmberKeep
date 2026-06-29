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

            if (((1 << other.gameObject.layer) & enemyLayer) != 0)
            {
                EnemyHealth enemyHealth = other.GetComponent<EnemyHealth>();
                if (enemyHealth == null) enemyHealth = other.GetComponentInParent<EnemyHealth>();

                if (enemyHealth == null) return;

                if (!alreadyHit.Contains(enemyHealth))
                {
                    alreadyHit.Add(enemyHealth);
                    enemyHealth.TakeDamage(damage);
                    AudioManager.Instance.PlaySFXVaried(AudioManager.Instance.attackHitClip);
                }
            }
        }
    }
}