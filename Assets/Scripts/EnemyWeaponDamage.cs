using UnityEngine;
using StarterAssets;

public class EnemyWeaponDamage : MonoBehaviour
{
    [Header("Impostazioni Danno")]
    public int damageAmount = 20;

    // Variabile di controllo per evitare che lo stesso fendente colpisca il player più volte nello stesso frame
    private bool hasHitThisAttack = false; 

    // Chiamato dall'animazione tramite Animation Event (lo vediamo al punto 3)
    public void ClearHit()
    {
        hasHitThisAttack = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Controlliamo se abbiamo preso il Player
        if (other.CompareTag("Player") && !hasHitThisAttack)
        {
            // 1. RECUPERO DEI COMPONENTI SUL PLAYER
            PlayerRoll rollScript = other.GetComponent<PlayerRoll>();
            Animator playerAnimator = other.GetComponent<Animator>();
            // Se hai uno script specifico per la salute (es. PlayerHealth), recuperalo qui
            
            // 2. CONTROLLO ROLL (I-Frames attivi)
            if (rollScript != null && rollScript.IsRolling)
            {
                Debug.Log("L'attacco del nemico va a vuoto! Il Player sta rotolando (I-Frames).");
                hasHitThisAttack = true;
                return; // Esci senza fare danno
            }

            // 3. CONTROLLO PARATA (Blocking)
            // Leggiamo direttamente il bool dall'animator del player (visto che nel Roll metti "Blocking", false)
            bool isBlocking = playerAnimator != null && playerAnimator.GetBool("Blocking");
            
            if (isBlocking)
            {
                // Controlliamo se il nemico è davanti al player (per evitare di parare i colpi alle spalle)
                Vector3 directionToEnemy = (transform.position - other.transform.position).normalized;
                float angle = Vector3.Angle(other.transform.forward, directionToEnemy);

                if (angle < 90f) // Il colpo arriva da un raggio frontale di 180 gradi
                {
                    Debug.Log("Attacco PARATO con successo!");
                    hasHitThisAttack = true;
                    
                    // Qui puoi attivare un trigger di colpo sullo scudo se ce l'hai
                    playerAnimator.SetTrigger("HitBlock"); 
                    return; 
                }
            }

            // 4. ATTACCO ANDATO A SEGNO (Nessun roll, nessuna parata)
            Debug.Log($"Il Player ha subito {damageAmount} danni!");
            hasHitThisAttack = true;

            PlayerStats pStats = other.GetComponent<PlayerStats>();
            if (pStats != null)
            {
                pStats.TakeDamage(damageAmount, gameObject);
            }
        }
    }
}
