using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StarterAssets
{
    public class PlayerRoll : MonoBehaviour
    {
        [Header("Roll")]
        public float rollForceSpeed = 7.5f;
        public float rollDuration = 0.55f;
        public float rollGravity = -12f;
        public float rollStaminaCost = 25f;

        [Header("Queue/Buffer")]
        public float inputBufferWindow = 0.35f;   // usato quando NON stai rollando
        public int maxQueuedRolls = 1;            // 1 = puoi concatenare 1 roll in coda
        public float minRollGap = 0.05f;          // anti doppio start stesso frame

        [Header("Combat Cancel")]
        public bool isAttacking = false;
        public bool canCancelAttack = false;

        [Header("Debug")]
        public bool debugLogs = true;

        private Animator _animator;
        private CharacterController _controller;
        private ThirdPersonController _movementScript;
        private StarterAssetsInputs _input;
        private PlayerStats _stats;
        private GameObject _mainCamera;

        private bool _isRolling;
        public bool IsRolling => _isRolling;

        private bool _iframesActive;
        public bool IFramesActive => _iframesActive;

        private Vector3 _rollDirection;
        private Coroutine _rollRoutine;

        private int _rollId = 0;
        private int _queuedRollCount = 0;
        private float _groundBufferTimer = 0f;
        private float _lastRollStartTime = -999f;

        private void Start()
        {
            _animator = GetComponent<Animator>();
            _controller = GetComponent<CharacterController>();
            _movementScript = GetComponent<ThirdPersonController>();
            _input = GetComponent<StarterAssetsInputs>();
            _stats = GetComponent<PlayerStats>();
            _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            Log("INIT completed.");
        }

        private void Update()
        {
            // Se siamo nello stato di roll, ma è passato più di 1 secondo e non si è sbloccato...
            if (_isRolling && Time.time - _lastRollStartTime > 1.0f)
            {
                // FIX: Aggiornato rollId in _rollId
                Debug.LogWarning($"[PlayerRoll] DEADLOCK RILEVATO al roll id={_rollId}! Forzatura sblocco di emergenza.");
                
                // Reset manuale di tutte le variabili di blocco
                _isRolling = false;
                
                // FIX: Aggiornato _movementCoroutine in _rollRoutine
                if (_rollRoutine != null) StopCoroutine(_rollRoutine);
                
                if (_controller != null)
                {
                    _controller.height = 1.8f; 
                    _controller.center = new Vector3(0f, 0.93f, 0f); 
                }
                
                _animator.applyRootMotion = false;
                
                // Svuota i trigger incastrati
                _animator.ResetTrigger("Roll");
            }

            // INPUT
            if (Keyboard.current != null && Keyboard.current.leftAltKey.wasPressedThisFrame)
            {
                RequestRoll();
            }

            // Tick buffer a terra
            if (_groundBufferTimer > 0f)
                _groundBufferTimer -= Time.deltaTime;

            // Se non sto rollando, prova a consumare richieste
            if (!_isRolling)
            {
                TryConsumeRollRequest();
            }
        }

        private void RequestRoll()
        {
            if (_isRolling)
            {
                _queuedRollCount = Mathf.Min(_queuedRollCount + 1, maxQueuedRolls);
                Log($"REQUEST while rolling -> queuedRollCount={_queuedRollCount}");
            }
            else
            {
                _groundBufferTimer = inputBufferWindow;
                Log($"REQUEST on ground -> groundBuffer={_groundBufferTimer:F2}s");
            }
        }

        private void TryConsumeRollRequest()
        {
            bool hasRequest = _queuedRollCount > 0 || _groundBufferTimer > 0f;
            if (!hasRequest) return;

            // Anti doppio start ravvicinato
            if (Time.time - _lastRollStartTime < minRollGap)
                return;

            // Gestione cancel attacco
            if (isAttacking)
            {
                if (!canCancelAttack)
                {
                    Log("Cannot consume request: attacking and cancel not allowed.");
                    return;
                }

                isAttacking = false;
                canCancelAttack = false;
                if (_movementScript != null) _movementScript.enabled = true;
                Log("Attack canceled into roll.");
            }

            // sicurezza movement script
            if (_movementScript != null && !_movementScript.enabled)
            {
                Log("Cannot consume request: movementScript disabled.");
                return;
            }

            // Consuma stamina SOLO quando il roll sta davvero per partire
            if (_stats != null && !_stats.ConsumeStamina(rollStaminaCost))
            {
                Log("ROLL denied: no stamina.");
                // consumo la richiesta per evitare loop infinito
                if (_queuedRollCount > 0) _queuedRollCount--;
                else _groundBufferTimer = 0f;
                return;
            }

            // Consuma UNA richiesta
            if (_queuedRollCount > 0) _queuedRollCount--;
            else _groundBufferTimer = 0f;

            StartRollNow();
        }

        private void StartRollNow()
        {
            _rollId++;
            int thisRoll = _rollId;
            _lastRollStartTime = Time.time;

            _isRolling = true;
            _iframesActive = false;

            ComputeRollDirection();

            _animator.SetBool("Blocking", false);
            _animator.ResetTrigger("Roll");
            _animator.SetTrigger("Roll");

            if (_rollRoutine != null) StopCoroutine(_rollRoutine);
            _rollRoutine = StartCoroutine(RollRoutine(thisRoll));

            Log($"ROLL START id={thisRoll} dir={_rollDirection} queuedLeft={_queuedRollCount}");
        }

        private IEnumerator RollRoutine(int thisRoll)
        {
            float t = 0f;

            if (_controller != null)
            {
                _controller.height = 0.5f;
                _controller.center = new Vector3(0f, 0.25f, 0f);
            }

            while (_isRolling && thisRoll == _rollId && t < rollDuration)
            {
                Vector3 move = _rollDirection * rollForceSpeed;
                move.y = rollGravity;
                _controller?.Move(move * Time.deltaTime);

                t += Time.deltaTime;
                yield return null;
            }

            if (thisRoll == _rollId)
                ForceEndRoll("RoutineEnd");
        }

        private void ForceEndRoll(string reason)
        {
            _isRolling = false;
            _iframesActive = false;

            if (_rollRoutine != null)
            {
                StopCoroutine(_rollRoutine);
                _rollRoutine = null;
            }

            if (_controller != null)
            {
                _controller.height = 1.8f;
                _controller.center = new Vector3(0f, 0.93f, 0f);
            }

            Log($"ROLL END ({reason}) id={_rollId} queued={_queuedRollCount} groundBuf={_groundBufferTimer:F2}");

            // consumo immediato se c'è coda
            TryConsumeRollRequest();
        }

        private void ComputeRollDirection()
        {
            LockOnSystem lockOn = GetComponent<LockOnSystem>();
            bool hasLockOn = lockOn != null && lockOn.GetCurrentTarget() != null;

            Vector3 inputDir = new Vector3(_input.move.x, 0f, _input.move.y).normalized;

            if (inputDir == Vector3.zero)
            {
                _rollDirection = transform.forward;
                return;
            }

            float targetRotation;
            if (hasLockOn)
            {
                Vector3 moveDir = (transform.forward * inputDir.z + transform.right * inputDir.x).normalized;
                targetRotation = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
            }
            else
            {
                float camY = _mainCamera != null ? _mainCamera.transform.eulerAngles.y : 0f;
                targetRotation = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camY;
            }

            transform.rotation = Quaternion.Euler(0f, targetRotation, 0f);
            _rollDirection = transform.forward;
        }

        // Animation events opzionali
        public void OpenInvincibilityWindow(string _ = "") { _iframesActive = true; Log($"I-FRAMES ON id={_rollId}"); }
        public void CloseInvincibilityWindow(string _ = "") { _iframesActive = false; Log($"I-FRAMES OFF id={_rollId}"); }
        public void EndRollPhysicalMovement(string _ = "") { if (_isRolling) ForceEndRoll("AnimEvent"); }

        // Attack events
        public void StartAttack(string _ = "") { isAttacking = true; canCancelAttack = false; if (_movementScript != null) _movementScript.enabled = false; }
        public void AllowRollCancel(string _ = "") { canCancelAttack = true; }
        public void EndAttack(string _ = "") { isAttacking = false; canCancelAttack = false; if (_movementScript != null) _movementScript.enabled = true; }

        private void Log(string msg)
        {
            if (!debugLogs) return;
            Debug.Log($"[PlayerRoll] t={Time.time:F3} | {msg}", this);
        }
    }
}