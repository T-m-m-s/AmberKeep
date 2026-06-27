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
        // 1. GESTIONE TIMER E COOLDOWN
        if (_lightAttackBufferTimer > 0f) _lightAttackBufferTimer -= Time.deltaTime;
        if (_heavyAttackBufferTimer > 0f) _heavyAttackBufferTimer -= Time.deltaTime;
        if (_attackCooldown > 0f) _attackCooldown -= Time.deltaTime;

        AnimatorStateInfo stateInfo0 = animator.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo stateInfo1 = animator.GetCurrentAnimatorStateInfo(1);

        IsAttacking = stateInfo0.IsName("Attack_1") || stateInfo0.IsName("Attack_2") || stateInfo0.IsName("Attack_3") ||
                      stateInfo1.IsName("Attack_1") || stateInfo1.IsName("Attack_2") || stateInfo1.IsName("Attack_3") ||
                      stateInfo1.IsName("Attack_H_1") || stateInfo1.IsName("Attack_H_2");

        bool isRolling = rollScript != null && rollScript.IsRolling;

        // ====================================================================
        // SINERGIA ROLL-ATTACCO: LA SCHIVATA HA LA PRIORITÀ ASSOLUTA
        // Se premo Alt, svuoto i colpi in canna per evitare attacchi accidentali post-roll
        // ====================================================================
        // GESTIONE ROTAZIONE VERSO IL BERSAGLIO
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
                animator.SetBool("Blocking", wantsToBlock && !IsAttacking);
                bool isBlocking = animator.GetBool("Blocking");
// 2. RIEMPIMENTO DEL BUFFER DI ATTACCO
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    if (Keyboard.current.shiftKey.isPressed)
                        _heavyAttackBufferTimer = inputBufferWindow;
                    else
                        _lightAttackBufferTimer = inputBufferWindow;
                }
                if (!isBlocking)
                {
                    // 3. CONSUMO DEL BUFFER E CONCATENAZIONE (COMBO)
                    // Partiamo solo se abbiamo qualcosa nel buffer E il cooldown anti-spam è finito
                    if ((_lightAttackBufferTimer > 0f || _heavyAttackBufferTimer > 0f) && _attackCooldown <= 0f)
                    {
                        // Controllo se sono a un punto dell'animazione in cui posso scatenare la combo successiva.
                        // NOTA: Ho aggiunto "> 0.1f" per evitare che l'attacco riparta a ripetizione nel primissimo frame
                        bool canCombo = !IsAttacking || 
                                        (stateInfo0.normalizedTime > 0.1f && stateInfo0.normalizedTime < 0.85f) || 
                                        (stateInfo1.normalizedTime > 0.1f && stateInfo1.normalizedTime < 0.85f);

                        if (canCombo)
                        {
                            if (_heavyAttackBufferTimer > 0f)
                            {
                                if (_stats == null || _stats.ConsumeStamina(heavyAttackStaminaCost))
                                {
                                    animator.ResetTrigger("Attack_H"); // Pulisce i trigger vecchi
                                    animator.SetTrigger("Attack_H");
                                    _attackCooldown = 0.4f; // Inizia il cooldown anti-spam
                                }
                                // A prescindere dalla stamina, consumiamo i buffer per non restare bloccati
                                _heavyAttackBufferTimer = 0f;
                                _lightAttackBufferTimer = 0f;
                            }
                            else if (_lightAttackBufferTimer > 0f)
                            {
                                if (_stats == null || _stats.ConsumeStamina(attackStaminaCost))
                                {
                                    animator.ResetTrigger("Attack"); // Pulisce i trigger vecchi
                                    animator.SetTrigger("Attack");
                                    _attackCooldown = 0.4f; // Inizia il cooldown anti-spam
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

    public void OpenWeaponHitbox(int damage)
    {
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
        if (movementScript != null) movementScript.enabled = false;
        animator.applyRootMotion = true;
    }

    public void EndForwardLeapAttack()
    {
        animator.applyRootMotion = false;
        if (movementScript != null) movementScript.enabled = true;
    }
}