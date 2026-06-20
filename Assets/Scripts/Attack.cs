using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public class Attack : MonoBehaviour
{
    private Animator animator;
    private StarterAssets.ThirdPersonController movementScript;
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
    }

    void Update()
    {
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        IsAttacking = stateInfo.IsName("Attack_1") || 
                    stateInfo.IsName("Attack_2") || 
                    stateInfo.IsName("Attack_3");

        // Gestione della rotazione forzata (Sia in attacco che in movimento con Lock-On)
        if (lockedTarget != null)
        {
            Vector3 targetDirection = lockedTarget.position - transform.position;
            targetDirection.y = 0f; 

            if (targetDirection != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                
                // Se attacchiamo ruota istantaneamente/velocemente, altrimenti ruota fluido mentre cammina
                float speed = IsAttacking ? homingSpeed : 10f;
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, speed * Time.deltaTime);
            }
        }

        // Gestione del click del mouse
        if (Mouse.current != null)
        {
            // Rileviamo se il tasto Shift (Destro o Sinistro) è premuto in questo frame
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

            // 3. PARATA CON LO SCUDO (Click Destro)
            // Usiamo una variabile booleana nell'Animator (isBlocking)
            if (Mouse.current.rightButton.isPressed)
            {
                animator.SetBool("Blocking", true);
                // Qui in futuro disattiverai il movimento d'attacco o rallenterai il passo
            }
            else
            {
                animator.SetBool("Blocking", false);
            }
        }
    }

    // Funzione chiamata dagli Animation Events quando il fendente deve fare danno
    public void OpenWeaponHitbox(int damage)
    {
        if (swordCollider != null)
        {
            swordCollider.enabled = true; // Accendiamo il collider fisico
            swordCollider.GetComponent<SwordHitbox>()?.StartHitboxCheck(damage);
        }
    }

    // Funzione chiamata dagli Animation Events per chiudere la finestra di danno
    public void CloseWeaponHitbox()
    {
        if (swordCollider != null)
        {
            swordCollider.GetComponent<SwordHitbox>()?.StopHitboxCheck();
            swordCollider.enabled = false; // Spegniamo il collider fisico per sicurezza
        }
    }

    public void StartForwardLeapAttack()
    {
        // Spegniamo lo Starter Assets così non contrasta il movimento
        if (movementScript != null) movementScript.enabled = false;
        
        // Attiviamo il Root Motion per far muovere il personaggio con l'animazione
        animator.applyRootMotion = true;
    }

    // 2. CHIAMALO ALLA FINE DELL'ATTACCO (Torna tutto normale)
    public void EndForwardLeapAttack()
    {
        // Spegniamo il Root Motion così la corsa torna normale
        animator.applyRootMotion = false;
        
        // Riaccendiamo lo Starter Assets per riprendere il controllo del WASD
        if (movementScript != null) movementScript.enabled = true;
    }
}