using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarterAssets
{
    public class PlayerRoll : MonoBehaviour
    {
        [Header("Impostazioni Spostamento Forzato")]
        [Tooltip("Velocità del roll gestito via codice (visto che le animazioni sono In-Place)")]
        public float rollForceSpeed = 7.5f;

        [Header("Combat & Canceling")]
        [Tooltip("Verifica se il player sta attaccando in questo momento")]
        public bool isAttacking = false;
        [Tooltip("Se true, l'attacco corrente può essere interrotto da un roll")]
        public bool canCancelAttack = false;

        [Header("Costo Azioni")]
        public float rollStaminaCost = 25f; // Quanto costa un roll
        private PlayerStats _stats;

        private Animator _animator;
        private CharacterController _controller;
        private ThirdPersonController _movementScript;
        private StarterAssetsInputs _input;
        private GameObject _mainCamera;

        private bool _isRolling = false;
        public bool IsRolling => _isRolling;

        private Vector3 _rollDirection = Vector3.zero;
        private Coroutine _movementCoroutine;

        void Start()
        {
            _animator = GetComponent<Animator>();
            _controller = GetComponent<CharacterController>();
            _movementScript = GetComponent<ThirdPersonController>();
            _input = GetComponent<StarterAssetsInputs>();
            _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            _stats = GetComponent<PlayerStats>();
        }

        void Update()
        {
            if (Keyboard.current.cKey.wasPressedThisFrame && !_isRolling)
            {
                // 1. SISTEMA DI CANCELLAZIONE ATTACCO
                if (isAttacking)
                {
                    // Se siamo in attacco ma non possiamo ancora cancellare, ignora l'input
                    if (!canCancelAttack) return;

                    // Se INVECE possiamo cancellare, forziamo l'uscita dallo stato di attacco!
                    isAttacking = false;
                    canCancelAttack = false;
                    
                    // Riattiviamo forzatamente il movimento che avevamo bloccato per l'attacco
                    if (_movementScript != null) _movementScript.enabled = true;
                }

                // 2. CONTROLLO DI SICUREZZA ORIGINALE
                if (_movementScript != null && !_movementScript.enabled) return;
                
                TriggerRollSetup();
            }
        }

        private void TriggerRollSetup()
        {
            if (_stats != null)
            {
                bool hasEnoughStamina = _stats.ConsumeStamina(rollStaminaCost);
                if (!hasEnoughStamina) return; // Se ritorna falso, la funzione si ferma qui e non rolli!
            }

            _isRolling = true;
            _animator.SetBool("Blocking", false);

            LockOnSystem lockOn = GetComponent<LockOnSystem>();
            bool hasLockOn = lockOn != null && lockOn.GetCurrentTarget() != null;

            if (_input.move == Vector2.zero)
            {
                _rollDirection = -transform.forward;
                _animator.SetFloat("SpeedX", 0f);
                _animator.SetFloat("Speed", 0f);
            }
            else
            {
                if (hasLockOn)
                {
                    _rollDirection = (transform.forward * _input.move.y + transform.right * _input.move.x).normalized;
                }
                else
                {
                    Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;
                    float targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + _mainCamera.transform.eulerAngles.y;
                    _rollDirection = Quaternion.Euler(0.0f, targetRotation, 0.0f) * Vector3.forward;
                    
                    transform.rotation = Quaternion.Euler(0.0f, targetRotation, 0.0f);
                }

                _animator.SetFloat("SpeedX", _input.move.x * 2f);
                _animator.SetFloat("Speed", _input.move.y * 2f);
            }

            _animator.SetTrigger("Roll");
        }

        // =================================================================
        // ANIMATION EVENTS PER L'ATTACCO (Mettili sulle clip di attacco!)
        // =================================================================

        public void StartAttack(string dummy = "") 
        {
            isAttacking = true;
            canCancelAttack = false;
            // Opzionale: Blocca il movimento normale durante l'inizio dell'attacco
            if (_movementScript != null) _movementScript.enabled = false;
        }

        public void AllowRollCancel(string dummy = "") 
        {
            canCancelAttack = true; // Da questo frame l'animazione di attacco può essere spezzata
        }

        public void EndAttack(string dummy = "") 
        {
            isAttacking = false;
            canCancelAttack = false;
            // A fine attacco sblocca il movimento
            if (_movementScript != null) _movementScript.enabled = true;
        }

        // =================================================================
        // ANIMATION EVENTS DEL ROLL
        // =================================================================

        public void StartRollPhysicalMovement(string dummy = "")
        {
            if (_controller != null)
            {
                _controller.height = 0.5f; 
                _controller.center = new Vector3(0f, 0.25f, 0f); 
            }

            if (_animator.parameters[0].name == "Speed" && _animator.GetFloat("Speed") == 0 && _animator.GetFloat("SpeedX") == 0)
            {
                _animator.applyRootMotion = true; 
            }
            else
            {
                _animator.applyRootMotion = false;
                if (_movementCoroutine != null) StopCoroutine(_movementCoroutine);
                _movementCoroutine = StartCoroutine(PhysicsMoveLoop());
            }
        }

        public void OpenInvincibilityWindow(string dummy = "")
        {
            Debug.Log("I-FRAMES ATTIVI");
        }

        public void EndRollPhysicalMovement(string dummy = "")
        {
            Debug.Log("I-FRAMES DISATTIVATI");

            if (_movementCoroutine != null) StopCoroutine(_movementCoroutine);

            if (_controller != null)
            {
                _controller.height = 1.8f; 
                _controller.center = new Vector3(0f, 0.93f, 0f); 
            }

            _animator.applyRootMotion = false;
            
            _isRolling = false;
        }

        private IEnumerator PhysicsMoveLoop()
        {
            while (_isRolling)
            {
                Vector3 moveFrame = _rollDirection * rollForceSpeed;
                moveFrame.y = -12f; 

                if (_controller != null)
                {
                    _controller.Move(moveFrame * Time.deltaTime);
                }
                yield return null;
            }
        }
    }
}