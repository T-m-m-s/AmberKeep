using UnityEngine;
using StarterAssets;

public class EnemyWeaponDamage : MonoBehaviour
{
    [Header("Impostazioni Danno")]
    public int damageAmount = 20;

    private bool hasHitThisAttack = false; 

    public void ClearHit()
    {
        hasHitThisAttack = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !hasHitThisAttack)
        {
            PlayerRoll rollScript = other.GetComponent<PlayerRoll>();
            Animator playerAnimator = other.GetComponent<Animator>();
            
            if (rollScript != null && rollScript.IsRolling)
            {
                Debug.Log("L'attacco del nemico va a vuoto! Il Player sta rotolando (I-Frames).");
                hasHitThisAttack = true;
                return;
            }

            bool isBlocking = playerAnimator != null && playerAnimator.GetBool("Blocking");
            
            if (isBlocking)
            {
                Vector3 directionToEnemy = (transform.position - other.transform.position).normalized;
                float angle = Vector3.Angle(other.transform.forward, directionToEnemy);

                if (angle < 90f)
                {
                    Debug.Log("Attacco PARATO con successo!");
                    hasHitThisAttack = true;
                    
                    playerAnimator.SetTrigger("HitBlock"); 
                    return; 
                }
            }

            Debug.Log($"Il Player ha subito {damageAmount} danni!");
            hasHitThisAttack = true;

            AudioManager.Instance.PlaySFX(AudioManager.Instance.getHitClip);

            PlayerStats pStats = other.GetComponent<PlayerStats>();
            if (pStats != null)
            {
                pStats.TakeDamage(damageAmount, gameObject);
            }
        }
    }
}
