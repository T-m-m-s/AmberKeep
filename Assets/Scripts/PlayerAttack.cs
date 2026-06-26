using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public class PlayerAttack : MonoBehaviour
{
    [Header("Stamina")]
    public float attackStaminaCost = 35f;
    // (Opzionale) Se un domani vorrai far costare di più l'attacco pesante:
    public float heavyAttackStaminaCost = 45f; 
    
    private PlayerStats _stats;
    private Animator animator;
    private StarterAssets.ThirdPersonController movementScript;
    private PlayerRoll rollScript; 
    
    public Collider swordCollider; 
    public Transform lockedTarget; 
    public float homingSpeed = 15f;

    public bool IsAttacking { get; private set; }

    void Start()
    {
        animator = GetComponent<Animator>();
        if (swordCollider != null) swordCollider.enabled = false;
        movementScript = GetComponent<StarterAssets.ThirdPersonController>();
        rollScript = GetComponent<PlayerRoll>(); 
        _stats = GetComponent<PlayerStats>();
    }

    void Update()
    {
        AnimatorStateInfo stateInfo0 = animator.GetCurrentAnimatorStateInfo(0); 
        AnimatorStateInfo stateInfo1 = animator.GetCurrentAnimatorStateInfo(1); 

        IsAttacking = stateInfo0.IsName("Attack_1") || stateInfo0.IsName("Attack_2") || stateInfo0.IsName("Attack_3") ||
                      stateInfo1.IsName("Attack_1") || stateInfo1.IsName("Attack_2") || stateInfo1.IsName("Attack_3") ||
                      stateInfo1.IsName("Attack_H_1") || stateInfo1.IsName("Attack_H_2"); 

        bool isRolling = rollScript != null && rollScript.IsRolling;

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

        if (Mouse.current != null)
        {
            if (isRolling)
            {
                animator.SetBool("Blocking", false);
            }
            else
            {
                bool wantsToBlock = Mouse.current.rightButton.isPressed;

                if (wantsToBlock && !IsAttacking)
                {
                    animator.SetBool("Blocking", true);
                }
                else
                {
                    animator.SetBool("Blocking", false);
                }

                bool isBlocking = animator.GetBool("Blocking");
                if (!isBlocking)
                {
                    if (!IsAttacking || (stateInfo0.normalizedTime < 0.85f || stateInfo1.normalizedTime < 0.85f))
                    {
                        bool isShiftPressed = Keyboard.current.shiftKey.isPressed;

                        // 1. ATTACCO PESANTE (Shift + Click Sinistro)
                        if (isShiftPressed && Mouse.current.leftButton.wasPressedThisFrame)
                        {
                            // CHECK STAMINA: Chiediamo il permesso a PlayerStats
                            if (_stats == null || _stats.ConsumeStamina(heavyAttackStaminaCost))
                            {
                                animator.SetTrigger("Attack_H");
                            }
                        }
                        // 2. ATTACCO LEGGERO (Solo Click Sinistro, senza Shift)
                        else if (!isShiftPressed && Mouse.current.leftButton.wasPressedThisFrame)
                        {
                            // CHECK STAMINA: Chiediamo il permesso a PlayerStats
                            if (_stats == null || _stats.ConsumeStamina(attackStaminaCost))
                            {
                                animator.SetTrigger("Attack");
                            }
                        }
                    }
                }
            }
        }
    }

    public void OpenWeaponHitbox(int damage)
    {
        if (swordCollider != null)
        {
            swordCollider.enabled = true; 
            swordCollider.GetComponent<SwordHitbox>()?.StartHitboxCheck(damage);
        }
    }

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