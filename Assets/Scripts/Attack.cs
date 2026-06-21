using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public class Attack : MonoBehaviour
{
    private Animator animator;
    private StarterAssets.ThirdPersonController movementScript;
    private PlayerRoll rollScript; // AGGIUNTO: Riferimento al sistema di roll
    
    public Collider swordCollider; 
    public Transform lockedTarget; 
    public float homingSpeed = 15f;

    // Proprietà pubblica che dice a tutto il progetto se stiamo attaccando
    public bool IsAttacking { get; private set; }

    void Start()
    {
        animator = GetComponent<Animator>();
        if (swordCollider != null) swordCollider.enabled = false;
        movementScript = GetComponent<StarterAssets.ThirdPersonController>();
        rollScript = GetComponent<PlayerRoll>(); // AGGIUNTO: Cache dello script di roll
    }

    void Update()
    {
        // Ottimizzato: Controlliamo se siamo in un qualsiasi stato di attacco (inclusi i pesanti) su qualsiasi layer
        AnimatorStateInfo stateInfo0 = animator.GetCurrentAnimatorStateInfo(0); // Base Layer
        AnimatorStateInfo stateInfo1 = animator.GetCurrentAnimatorStateInfo(1); // Attack Layer

        IsAttacking = stateInfo0.IsName("Attack_1") || stateInfo0.IsName("Attack_2") || stateInfo0.IsName("Attack_3") ||
                      stateInfo1.IsName("Attack_1") || stateInfo1.IsName("Attack_2") || stateInfo1.IsName("Attack_3") ||
                      stateInfo1.IsName("Attack_H_1") || stateInfo1.IsName("Attack_H_2"); // Aggiungi qui i nomi esatti delle tue clip pesanti

        // Estratizzazione dello stato di Roll per comodità di lettura
        bool isRolling = rollScript != null && rollScript.IsRolling;

        // Gestione della rotazione forzata (Attiva SOLO se stiamo attaccando o camminando, MA NO se stiamo rotolando)
        if (lockedTarget != null && !isRolling)
        {
            Vector3 targetDirection = lockedTarget.position - transform.position;
            targetDirection.y = 0f; 

            if (targetDirection != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                float speed = IsAttacking ? homingSpeed : 10f;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, speed * Time.deltaTime);
            }
        }

        // Gestione degli input (Attacco e Parata) - REVISIONATA PER EVITARE IL BLOCCO DELLE COMBO
        if (Mouse.current != null)
        {
            if (isRolling)
            {
                // Se il giocatore sta rotolando, blindiamo lo scudo a false e ignoriamo la lettura dei click
                animator.SetBool("Blocking", false);
            }
            else
            {
                // LEGGiamo GLI INPUT DI COMBATTIMENTO SOLO SE NON STA ROTOLANDO
                bool wantsToBlock = Mouse.current.rightButton.isPressed;

                // REGOLA 2: Gestione PARATA (Si può parare SOLO se non si sta attaccando)
                if (wantsToBlock && !IsAttacking)
                {
                    animator.SetBool("Blocking", true);
                }
                else
                {
                    animator.SetBool("Blocking", false);
                }

                // REGOLA 3: Gestione ATTACCHI (Si può attaccare SOLO se non si sta già attaccando e NON si sta parando)
                bool isBlocking = animator.GetBool("Blocking");
                if (!isBlocking)
                {
                    // Consentiamo il click se siamo fermi OPPURE se siamo già dentro un attacco (per fare il follow-up)
                    if (!IsAttacking || (stateInfo0.normalizedTime < 0.85f || stateInfo1.normalizedTime < 0.85f))
                    {
                        bool isShiftPressed = Keyboard.current.shiftKey.isPressed;

                        // 1. ATTACCO PESANTE (Shift + Click Sinistro)
                        if (isShiftPressed && Mouse.current.leftButton.wasPressedThisFrame)
                        {
                            animator.SetTrigger("Attack_H");
                        }
                        // 2. ATTACCO LEGGERO (Solo Click Sinistro, senza Shift)
                        else if (!isShiftPressed && Mouse.current.leftButton.wasPressedThisFrame)
                        {
                            animator.SetTrigger("Attack");
                        }
                    }
                }
            }
        }
    }

    // Funzione chiamata dagli Animation Events quando il fendente deve fare danno
    public void OpenWeaponHitbox(int damage)
    {
        if (swordCollider != null)
        {
            swordCollider.enabled = true; 
            swordCollider.GetComponent<SwordHitbox>()?.StartHitboxCheck(damage);
        }
    }

    // Funzione chiamata dagli Animation Events per chiudere la finestra di danno
    public void CloseWeaponHitbox()
    {
        if (swordCollider != null)
        {
            swordCollider.GetComponent<SwordHitbox>()?.StopHitboxCheck();
            swordCollider.enabled = false; 
        }
    }

    public void StartForwardLeapAttack()
    {
        if (movementScript != null) movementScript.enabled = false;
        animator.applyRootMotion = true;
    }

    public void EndForwardLeapAttack()
    {
        animator.applyRootMotion = false;
        if (movementScript != null) movementScript.enabled = true;
    }
}