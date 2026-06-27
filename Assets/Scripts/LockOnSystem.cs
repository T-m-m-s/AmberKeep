using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using StarterAssets;

public class LockOnSystem : MonoBehaviour
{
    [Header("Rilevamento")]
    public float lockOnRadius = 15f;
    public LayerMask enemyLayer;

    [Header("UI Target")]
    public RectTransform lockOnIcon;

    [Header("Camera LookAt")]
    [Tooltip("Transform usato come Look At Target dalla LockOnCamera.")]
    public Transform cameraLookAtTarget;

    [Tooltip("Offset verticale fallback se il nemico non ha child 'LockOn'.")]
    public float enemyLookOffsetY = 1.7f;

    [Tooltip("Posizione locale default del CameraLookAt quando NON locki.")]
    public Vector3 localDefaultLookTargetPos = new Vector3(0f, 1.5f, 1.5f);

    [Header("Clamp LookAt")]
    [Tooltip("Altezza minima del punto guardato rispetto al player (anti-piedi).")]
    public float minLookHeightFromPlayer = 1.35f;

    [Header("LookAt Smoothing")]
    public float lookAtSmoothTime = 0.06f;   
    public float maxLookAtSpeed = 100f;
    private Vector3 lookAtVelocity;

    [Header("Switch Camere")]
    [Tooltip("Camera normale (Rotate With Follow Target).")]
    public CinemachineCamera freeLookCamera;

    [Tooltip("Camera lock-on (Rotation Composer).")]
    public CinemachineCamera lockOnCamera;

    [Tooltip("Priority usata dalla camera attiva.")]
    public int activePriority = 20;

    [Tooltip("Priority usata dalla camera non attiva.")]
    public int inactivePriority = 10;

    private Transform currentTarget;
    private Transform targetPointCache;
    private Camera mainCamera;
    private PlayerAttack attackScript;

    void Start()
    {
        mainCamera = Camera.main;
        attackScript = GetComponent<PlayerAttack>();

        if (cameraLookAtTarget == null)
        {
            cameraLookAtTarget = transform.Find("CameraLookAt");
            if (cameraLookAtTarget == null)
            {
                GameObject g = new GameObject("CameraLookAt");
                g.transform.SetParent(transform);
                g.transform.localPosition = localDefaultLookTargetPos;
                cameraLookAtTarget = g.transform;
            }
        }

        if (lockOnIcon != null)
            lockOnIcon.gameObject.SetActive(false);

        ForceReset(); // Assicuriamoci che tutto sia resettato al via
    }

    // ==========================================
    // FIX RESPAWN: Eventi di accensione/spegnimento
    // ==========================================
    void OnEnable()
    {
        ForceReset();
    }

    void OnDisable()
    {
        ForceReset();
    }

    /// <summary>
    /// Forza lo sgancio totale, utile da chiamare via script al respawn o morte
    /// </summary>
    public void ForceReset()
    {
        DisableLockOn();
        ResetLookAtToDefaultImmediate();
    }
    // ==========================================

    void Update()
    {
        // FAILSAFE: Se l'icona è accesa (quindi eravamo in lock), ma il bersaglio è null (distrutto)
        if (lockOnIcon != null && lockOnIcon.gameObject.activeSelf) 
        {
            if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
            {
                DisableLockOn(); 
                return; 
            }
        }
        
        if (Keyboard.current.qKey.wasPressedThisFrame ||
            (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame))
        {
            ToggleLockOn();
        }

        if (currentTarget != null)
        {
            EnemyHealth targetHealth = currentTarget.GetComponent<EnemyHealth>();
            bool isTargetDead = targetHealth != null && targetHealth.IsDead;

            if (!currentTarget.gameObject.activeInHierarchy ||
                Vector3.Distance(transform.position, currentTarget.position) > lockOnRadius ||
                isTargetDead) 
            {
                DisableLockOn();
            }
            else
            {
                UpdateLockOnUI();
            }
        }

        UpdateCameraLookAtTarget();
    }

    void UpdateCameraLookAtTarget()
    {
        if (cameraLookAtTarget == null) return;

        Vector3 desiredLookPos = GetDesiredLookPosition();

        cameraLookAtTarget.position = Vector3.SmoothDamp(
            cameraLookAtTarget.position,
            desiredLookPos,
            ref lookAtVelocity,
            lookAtSmoothTime,
            maxLookAtSpeed,
            Time.deltaTime
        );
    }

    public Transform GetCurrentTarget() => currentTarget;

    void ToggleLockOn()
    {
        if (currentTarget != null) DisableLockOn();
        else AttemptLockOn();
    }

    void AttemptLockOn()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, lockOnRadius, enemyLayer);
        Transform closestEnemy = null;
        float closestDistance = Mathf.Infinity;

        if (mainCamera == null) mainCamera = Camera.main; // Prevenzione errori

        foreach (Collider hit in hits)
        {
            Transform enemy = hit.transform;
            float distance = Vector3.Distance(transform.position, enemy.position);

            Transform p = enemy.Find("LockOn");
            Vector3 checkPos = (p != null) ? p.position : enemy.position + Vector3.up * enemyLookOffsetY;

            Vector3 viewport = mainCamera.WorldToViewportPoint(checkPos);
            bool isVisible = viewport.z > 0f &&
                             viewport.x > 0f && viewport.x < 1f &&
                             viewport.y > 0f && viewport.y < 1f;

            if (isVisible && distance < closestDistance)
            {
                closestDistance = distance;
                closestEnemy = enemy;
            }
        }

        if (closestEnemy == null) return;

        currentTarget = closestEnemy;
        targetPointCache = currentTarget.Find("LockOn");
        lookAtVelocity = Vector3.zero;

        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(true);
        if (attackScript != null) attackScript.lockedTarget = currentTarget;
        
        // Verifica null prima di usare GetComponent sul bersaglio
        if (currentTarget != null)
        {
            currentTarget.GetComponent<EnemyHealthBar>()?.SetLockOnState(true);
        }

        SetLockCamera(true);
    }

    void DisableLockOn()
    {
        if (currentTarget != null)
        {
            currentTarget.GetComponent<EnemyHealthBar>()?.SetLockOnState(false);
        }

        currentTarget = null;
        targetPointCache = null;
        lookAtVelocity = Vector3.zero;

        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(false);
        if (attackScript != null) attackScript.lockedTarget = null;

        SetLockCamera(false);
    }

    void SetLockCamera(bool isLocked)
    {
        if (freeLookCamera != null)
            freeLookCamera.Priority = isLocked ? inactivePriority : activePriority;

        if (lockOnCamera != null)
            lockOnCamera.Priority = isLocked ? activePriority : inactivePriority;
    }

    Vector3 GetDesiredLookPosition()
    {
        Vector3 desired;

        if (currentTarget != null)
        {
            if (targetPointCache == null)
                targetPointCache = currentTarget.Find("LockOn");

            desired = (targetPointCache != null)
                ? targetPointCache.position
                : currentTarget.position + Vector3.up * enemyLookOffsetY;
        }
        else
        {
            desired = transform.TransformPoint(localDefaultLookTargetPos);
        }

        float minY = transform.position.y + minLookHeightFromPlayer;
        if (desired.y < minY) desired.y = minY;

        return desired;
    }

    void ResetLookAtToDefaultImmediate()
    {
        if (cameraLookAtTarget == null) return;
        cameraLookAtTarget.position = transform.TransformPoint(localDefaultLookTargetPos);
        lookAtVelocity = Vector3.zero;
    }

    void UpdateLockOnUI()
    {
        if (lockOnIcon == null || currentTarget == null) return;

        if (mainCamera == null) mainCamera = Camera.main;

        Vector3 targetPos = (targetPointCache != null)
            ? targetPointCache.position
            : currentTarget.position + Vector3.up * enemyLookOffsetY;

        Vector3 screenPos = mainCamera.WorldToScreenPoint(targetPos);

        if (screenPos.z < 0f)
        {
            lockOnIcon.gameObject.SetActive(false);
        }
        else
        {
            lockOnIcon.gameObject.SetActive(true);
            lockOnIcon.position = screenPos;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, lockOnRadius);
    }
}