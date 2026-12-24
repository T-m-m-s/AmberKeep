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
        public float iframeDuration = 0.36f;

        [Header("Buffer & Cooldown")]
        public float inputBufferWindow = 0.3f; 
        [Tooltip("Tempo TOTALE dell'animazione e transizione prima di poter rotolare di nuovo.")]
        public float rollCooldown = 0.95f; 

        [Header("Combat Cancel")]
        public bool isAttacking = false;
        public bool canCancelAttack = false;

        [Header("Debug")]
        public bool debugLogs = false;

        private Animator _animator;
        private CharacterController _controller;
        private ThirdPersonController _movementScript;
        private StarterAssetsInputs _input;
        private PlayerStats _stats;
        private GameObject _mainCamera;

        private bool _isRolling;
        public bool IsRolling => _isRolling;

        private float _iframesEnd;
        public bool IFramesActive => _isRolling && Time.time < _iframesEnd;
        private PlayerAttack _attack;
        private float _standHeight;
        private Vector3 _standCenter;

        private Vector3 _rollDirection;
        private Coroutine _rollRoutine;
        private int _rollId = 0;
        private float _groundBufferTimer = 0f;
        private float _lastRollStartTime = -999f;
        private float _lastInputTime = -999f;
        private const float INPUT_DEBOUNCE = 0.2f;
        private void Start()
        {
            _animator = GetComponent<Animator>();
            _controller = GetComponent<CharacterController>();
            _movementScript = GetComponent<ThirdPersonController>();
            _input = GetComponent<StarterAssetsInputs>();
            _stats = GetComponent<PlayerStats>();
            _attack = GetComponent<PlayerAttack>();
            _standHeight = _controller.height;
            _standCenter = _controller.center;
            _mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
            Log("INIT completed.");
        }

        private void Update()
        {
            // Sblocco di emergenza
            if (_isRolling && Time.time - _lastRollStartTime > (rollCooldown + 1.0f))
            {
                Debug.LogWarning($"[PlayerRoll] DEADLOCK RILEVATO al roll id={_rollId}! Forzatura sblocco di emergenza.");
                ForceEndRoll("Deadlock");
            }

            if (Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.leftAltKey.wasPressedThisFrame)
            {
                RequestRoll();
            }

            // A press made during a roll is kept until that roll ends.
            if (_groundBufferTimer > 0f && !_isRolling)
                _groundBufferTimer -= Time.deltaTime;

            // Il roll successivo può partire SOLO SE _isRolling è diventato falso
            if (!_isRolling)
            {
                TryConsumeRollRequest();
            }
        }

        private void RequestRoll()
        {
            // Aggiunto Debounce: ignora input troppo vicini tra loro
            if (Time.time - _lastInputTime < INPUT_DEBOUNCE)
            {
                Log("REQUEST ignored: Input Debounce active (Debouncing double press).");
                return;
            }

            if (_isRolling)
            {
                float timeSinceStart = Time.time - _lastRollStartTime;
                if (timeSinceStart < (rollCooldown - inputBufferWindow))
                {
                    Log("REQUEST ignored: roll in cooldown.");
                    return;
                }
            }

            _lastInputTime = Time.time; // Aggiorna il timestamp dell'input valido
            _groundBufferTimer = inputBufferWindow;
            Log($"REQUEST saved -> groundBuffer={_groundBufferTimer:F2}s");
        }

        private void TryConsumeRollRequest()
        {
            if (_groundBufferTimer <= 0f) return;

            if (isAttacking)
            {
                if (!canCancelAttack) return;

                isAttacking = false;
                canCancelAttack = false;
                if (_movementScript != null) _movementScript.enabled = true;
                Log("Attack canceled into roll.");
            }

            if (_movementScript != null && !_movementScript.enabled) return;

            // SCALA STAMINA (Ora siamo sicuri al 100% che l'animator è pronto!)
            if (_stats != null && !_stats.ConsumeStamina(rollStaminaCost))
            {
                Log("ROLL denied: no stamina.");
                _groundBufferTimer = 0f;
                return;
            }

            _groundBufferTimer = 0f;
            StartRollNow();
        }

        private void StartRollNow()
        {
            _rollId++;
            int thisRoll = _rollId;
            _lastRollStartTime = Time.time;

            _isRolling = true;
            _iframesEnd = 0f;
            _attack?.CancelAttack();

            ComputeRollDirection();

            AudioManager.Instance.PlaySFXVaried(AudioManager.Instance.rollClip);

            // --- CAMBIAMENTO: Usiamo il bool invece del trigger ---
            _animator.SetBool("IsRolling", true); 
            // Still in the last roll's state: restart the clip, or its end events cut this roll short.
            if (_animator.GetCurrentAnimatorStateInfo(0).IsName("RollForward"))
                _animator.Play("RollForward", 0, 0f);

            if (_rollRoutine != null) StopCoroutine(_rollRoutine);
            _rollRoutine = StartCoroutine(RollRoutine(thisRoll));

            Log($"ROLL START id={thisRoll} dir={_rollDirection}");
        }

        private IEnumerator RollRoutine(int thisRoll)
        {
            float t = 0f;

            // Abbassa capsula per il rotolamento
            if (_controller != null)
            {
                _controller.height = 0.5f;
                _controller.center = new Vector3(0f, 0.25f, 0f);
            }

            // --- FASE 1: SPOSTAMENTO FISICO ---
            while (_isRolling && thisRoll == _rollId && t < rollDuration)
            {
                Vector3 move = _rollDirection * rollForceSpeed;
                move.y = rollGravity;
                _controller?.Move(move * Time.deltaTime);

                t += Time.deltaTime;
                yield return null;
            }

            // --- FASE 2: RIPRISTINO COLLIDER E FINE I-FRAMES ---
            if (thisRoll == _rollId)
            {
                RestoreCapsule();
            }

            // --- FASE 3: ATTESA FINE ANIMAZIONE (Recovery) ---
            // È qui la magia: lo script aspetta che l'animatore si rialzi prima di abbassare la guardia
            while (_isRolling && thisRoll == _rollId && t < rollCooldown)
            {
                t += Time.deltaTime;
                yield return null;
            }

            // --- FASE 4: SBLOCCO TOTALE ---
            if (thisRoll == _rollId)
            {
                ForceEndRoll("RoutineEnd");
            }
        }

        private void ForceEndRoll(string reason)
        {
            Log($"ROLL END ({reason}) id={_rollId}");
            
            _isRolling = false; 
            _iframesEnd = 0f;
            _animator.SetBool("IsRolling", false); 

            if (_rollRoutine != null)
            {
                StopCoroutine(_rollRoutine);
                _rollRoutine = null;
            }
            
            RestoreCapsule();

            // Non richiamare TryConsumeRollRequest() qui! Update consuma il buffer, una sola volta per pressione.
        }

        private void RestoreCapsule()
        {
            if (_controller == null) return;
            _controller.height = _standHeight;
            _controller.center = _standCenter;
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

        public void OpenInvincibilityWindow(string _ = "")
        {
            if (!_isRolling) return;
            _iframesEnd = Time.time + iframeDuration * (_stats != null ? _stats.GetDodgeWindowMultiplier() : 1f);
            Log($"I-FRAMES ON id={_rollId}");
        }
        public void CloseInvincibilityWindow(string _ = "") { _iframesEnd = 0f; Log($"I-FRAMES OFF id={_rollId}"); }
        public void EndRollPhysicalMovement(string _ = "") { if (_isRolling) ForceEndRoll("AnimEvent"); }

        // Attack clips still fire events while they blend into a roll: ignore those that open something.
        public void StartAttack(string _ = "") { if (_isRolling) return; isAttacking = true; canCancelAttack = false; if (_movementScript != null) _movementScript.enabled = false; }
        public void AllowRollCancel(string _ = "") { canCancelAttack = true; }
        public void EndAttack(string _ = "") { isAttacking = false; canCancelAttack = false; if (_movementScript != null) _movementScript.enabled = true; }

        private void Log(string msg)
        {
            if (!debugLogs) return;
            Debug.Log($"[PlayerRoll] t={Time.time:F3} | {msg}", this);
        }
    }
}