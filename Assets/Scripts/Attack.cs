using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public class Attack : MonoBehaviour
{
    private Animator animator;
    public Collider swordCollider; 
    public Transform lockedTarget; 
    public float homingSpeed = 15f;

    // Proprietà pubblica che dice a tutto il progetto se stiamo attaccando
    public bool IsAttacking { get; private set; }

    void Start()
    {
        animator = GetComponent<Animator>();
        // All'inizio il collider deve essere spento
        if (swordCollider != null) swordCollider.enabled = false;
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
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            animator.SetTrigger("Attack");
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
}