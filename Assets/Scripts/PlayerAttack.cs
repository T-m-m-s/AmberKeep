using UnityEngine;
using UnityEngine.InputSystem;
using StarterAssets;

public class PlayerAttack : MonoBehaviour
{
    [Header("Stamina")]
    public float attackStaminaCost = 35f;
    public float heavyAttackStaminaCost = 45f;

    [Header("Input Buffer (Coda Comandi)")]
    [Tooltip("Per quanti secondi il gioco ricorda l'input di attacco")]
    public float inputBufferWindow = 0.4f;
    private float _lightAttackBufferTimer = 0f;
    private float _heavyAttackBufferTimer = 0f;

    [Tooltip("Evita che il buffer consumi stamina due volte di fila nello stesso attacco")]
    private float _attackCooldown = 0f; 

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
        if (_lightAttackBufferTimer > 0f) _lightAttackBufferTimer -= Time.deltaTime;
        if (_heavyAttackBufferTimer > 0f) _heavyAttackBufferTimer -= Time.deltaTime;
        if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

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

        if (Mouse.current != null && Time.timeScale > 0f)
        {
            if (isRolling)
            {
                animator.SetBool("Blocking", false);
            }
            else
            {
                bool wantsToBlock = Mouse.current.rightButton.isPressed;
                animator.SetBool("Blocking", wantsToBlock && !IsAttacking);
                bool isBlocking = animator.GetBool("Blocking");
                if (!isBlocking) animator.ResetTrigger("HitBlock"); // no stale reaction on the next block
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    if (Keyboard.current.shiftKey.isPressed)
                        _heavyAttackBufferTimer = inputBufferWindow;
                    else
                        _lightAttackBufferTimer = inputBufferWindow;
                }
                if (!isBlocking)
                {
                    if ((_lightAttackBufferTimer > 0f || _heavyAttackBufferTimer > 0f) && _attackCooldown <= 0f)
                    {
                        bool canCombo = !IsAttacking || 
                                        (stateInfo0.normalizedTime > 0.1f && stateInfo0.normalizedTime < 0.85f) || 
                                        (stateInfo1.normalizedTime > 0.1f && stateInfo1.normalizedTime < 0.85f);

                        if (canCombo)
                        {
                            if (_heavyAttackBufferTimer > 0f)
                            {
                                if (_stats == null || _stats.ConsumeStamina(heavyAttackStaminaCost))
                                {
                                    animator.ResetTrigger("Attack_H");
                                    animator.SetTrigger("Attack_H");
                                    _attackCooldown = 0.4f;
                                }
                                _heavyAttackBufferTimer = 0f;
                                _lightAttackBufferTimer = 0f;
                            }
                            else if (_lightAttackBufferTimer > 0f)
                            {
                                if (_stats == null || _stats.ConsumeStamina(attackStaminaCost))
                                {
                                    animator.ResetTrigger("Attack");
                                    animator.SetTrigger("Attack");
                                    _attackCooldown = 0.4f;
                                }
                                _lightAttackBufferTimer = 0f;
                                _heavyAttackBufferTimer = 0f;
                            }
                        }
                    }
                }
            }
        }
    }

    public void CancelAttack()
    {
        CloseWeaponHitbox();
        animator.applyRootMotion = false;
        animator.ResetTrigger("Attack");
        animator.ResetTrigger("Attack_H");
        _lightAttackBufferTimer = 0f;
        _heavyAttackBufferTimer = 0f;
    }

    public void OpenWeaponHitbox(int damage)
    {
        if (rollScript != null && rollScript.IsRolling) return;
        if (swordCollider != null)
        {
            swordCollider.enabled = true;

            int finalDamage = damage;
            if (_stats != null)
                finalDamage = _stats.GetModifiedDamage(damage);

            swordCollider.GetComponent<SwordHitbox>()?.StartHitboxCheck(finalDamage);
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
        if (rollScript != null && rollScript.IsRolling) return;
        if (movementScript != null) movementScript.enabled = false;
        animator.applyRootMotion = true;
    }

    public void EndForwardLeapAttack()
    {
        animator.applyRootMotion = false;
        if (movementScript != null) movementScript.enabled = true;
    }
}