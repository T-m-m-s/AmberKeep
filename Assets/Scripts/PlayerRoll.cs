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
        }

        void Update()
        {
            if (Keyboard.current.cKey.wasPressedThisFrame && !_isRolling)
            {
                if (_movementScript != null && !_movementScript.enabled) return;
                
                TriggerRollSetup();
            }
        }

        private void TriggerRollSetup()
        {
            _isRolling = true;
            _animator.SetBool("Blocking", false);

            LockOnSystem lockOn = GetComponent<LockOnSystem>();
            bool hasLockOn = lockOn != null && lockOn.GetCurrentTarget() != null;

            // 1. Calcoliamo la direzione di schivata un istante PRIMA che l'animazione blocchi l'input
            if (_input.move == Vector2.zero)
            {
                // Se è fermo, la direzione è all'indietro
                _rollDirection = -transform.forward;
                _animator.SetFloat("SpeedX", 0f);
                _animator.SetFloat("Speed", 0f);
            }
            else
            {
                if (hasLockOn)
                {
                    // Sotto lock-on, segue gli assi locali del corpo
                    _rollDirection = (transform.forward * _input.move.y + transform.right * _input.move.x).normalized;
                }
                else
                {
                    // In movimento libero, segue la telecamera
                    Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;
                    float targetRotation = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg + _mainCamera.transform.eulerAngles.y;
                    _rollDirection = Quaternion.Euler(0.0f, targetRotation, 0.0f) * Vector3.forward;
                    
                    // Ruota il personaggio verso la direzione del roll libero
                    transform.rotation = Quaternion.Euler(0.0f, targetRotation, 0.0f);
                }

                _animator.SetFloat("SpeedX", _input.move.x * 2f);
                _animator.SetFloat("Speed", _input.move.y * 2f);
            }

            // 2. Lanciamo l'animazione
            _animator.SetTrigger("Roll");
        }

        // =================================================================
        // ANIMATION EVENTS (Sincronizzati al millisecondo con le tue clip)
        // =================================================================

        // 1. Chiamato a inizio capriola (Frame 0-2)
        public void StartRollPhysicalMovement(string dummy = "")
        {
            if (_movementScript != null) _movementScript.enabled = false;
            
            // DIMEZZIAMO LA CAPSULA: Abbassiamo l'altezza per far scendere il personaggio a terra
            if (_controller != null)
            {
                _controller.height = 0.5f; // Dimezza l'altezza standard (1.8f)
                _controller.center = new Vector3(0f, 0.25f, 0f); // Abbassa il centro di conseguenza
            }

            // Gestione della spinta (Root Motion o codice)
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

        // 2. Chiamato nel mezzo della capriola (Inizio Invincibility Frames)
        public void OpenInvincibilityWindow(string dummy = "")
        {
            Debug.Log("I-FRAMES ATTIVI");
        }

        // 3. Chiamato alla fine della capriola (Ultimi Frame)
        public void EndRollPhysicalMovement(string dummy = "")
        {
            Debug.Log("I-FRAMES DISATTIVATI");

            if (_movementCoroutine != null) StopCoroutine(_movementCoroutine);

            // RIPRISTINIAMO LA CAPSULA: Torna all'altezza standard dello Starter Assets
            if (_controller != null)
            {
                _controller.height = 1.8f; // Altezza originale
                _controller.center = new Vector3(0f, 0.93f, 0f); // Centro originale dello Starter Assets
            }

            _animator.applyRootMotion = false;
            if (_movementScript != null) _movementScript.enabled = true;
            
            _isRolling = false;
        }
        // Il ciclo che sposta fisicamente il controller solo durante la capriola
        private IEnumerator PhysicsMoveLoop()
        {
            while (_isRolling)
            {
                Vector3 moveFrame = _rollDirection * rollForceSpeed;
                
                // FORZIAMO IL PERSONAGGIO A RIMANERE INCOLLATO AL PAVIMENTO (Aumentato da -2f a -12f)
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