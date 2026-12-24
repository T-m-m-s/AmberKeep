using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using StarterAssets;

public class LockOnSystem : MonoBehaviour
{
    [Header("Rilevamento")]
    public float lockOnRadius = 15f;
    public LayerMask enemyLayer;
    [Tooltip("Layers that block sight. Excludes TransparentFX (invisible walls), Enemy, Player, UI.")]
    public LayerMask sightBlockers = ~((1 << 1) | (1 << 2) | (1 << 5) | (1 << 6) | (1 << 7));
    public float lostSightGrace = 1.5f;
    public float wheelSwitchCooldown = 0.25f;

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
    private EnemyHealth targetHealth;
    private bool locked; // stays true when the target object is destroyed
    private float eyeHeight;
    private float lostSightTime;
    private float nextWheelSwitch;
    private bool stickArmed = true;
    private readonly Collider[] hits = new Collider[256];

    void Start()
    {
        mainCamera = Camera.main;
        attackScript = GetComponent<PlayerAttack>();
        eyeHeight = GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position.y - transform.position.y;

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

        ForceReset();
    }

    void OnEnable()
    {
        ForceReset();
    }

    void OnDisable()
    {
        ForceReset();
    }

    public void ForceReset()
    {
        DisableLockOn();
        ResetLookAtToDefaultImmediate();
    }
    // ==========================================

    void Update()
    {
        if (GameInput.Pressed("LockOn"))
        {
            ToggleLockOn();
        }

        if (locked) TrackTarget();
        ReadSwitchInput();

        if (locked) UpdateLockOnUI();
        UpdateCameraLookAtTarget();
    }

    void TrackTarget()
    {
        if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
        {
            DisableLockOn();
        }
        else if (targetHealth.IsDead)
        {
            EnemyHealth next = FindTarget(0);
            DisableLockOn();
            if (next != null) Lock(next);
        }
        else if (Vector3.Distance(transform.position, currentTarget.position) > lockOnRadius)
        {
            DisableLockOn();
        }
        else
        {
            lostSightTime = HasLineOfSight(TargetPoint(currentTarget)) ? 0f : lostSightTime + Time.deltaTime;
            if (lostSightTime > lostSightGrace) DisableLockOn();
        }
    }

    // One flick or wheel notch is one step. Wheel up and stick right go right.
    void ReadSwitchInput()
    {
        var action = GameInput.Find("SwitchTarget");
        if (action == null || GameInput.Paused) return;

        float value = action.ReadValue<float>();
        if (value != 0f && action.activeControl?.device is Mouse)
        {
            if (Time.time < nextWheelSwitch) return;
            nextWheelSwitch = Time.time + wheelSwitchCooldown;
        }
        else if (Mathf.Abs(value) < 0.3f)
        {
            stickArmed = true;
            return;
        }
        else
        {
            if (!stickArmed || Mathf.Abs(value) < 0.6f) return;
            stickArmed = false;
        }

        if (!locked) return;
        EnemyHealth next = FindTarget(value > 0f ? 1 : -1);
        if (next == null) return;
        DisableLockOn();
        Lock(next);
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
        if (locked) DisableLockOn();
        else
        {
            EnemyHealth best = FindTarget(0);
            if (best != null) Lock(best);
        }
    }

    // side 0: lowest (distance from screen centre + 0.3 * distance / radius).
    // side -1 or 1: the next one left or right of the current target on screen.
    EnemyHealth FindTarget(int side)
    {
        if (mainCamera == null) mainCamera = Camera.main;

        float currentX = side != 0 ? mainCamera.WorldToViewportPoint(TargetPoint(currentTarget)).x : 0f;
        int count = Physics.OverlapSphereNonAlloc(transform.position, lockOnRadius, hits, enemyLayer);
        EnemyHealth best = null;
        float bestScore = Mathf.Infinity;

        for (int i = 0; i < count; i++)
        {
            EnemyHealth enemy = hits[i].GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead || enemy.transform == currentTarget) continue;

            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance > lockOnRadius) continue;

            Vector3 point = TargetPoint(enemy.transform);
            Vector3 viewport = mainCamera.WorldToViewportPoint(point);
            if (viewport.z <= 0f || viewport.x <= 0f || viewport.x >= 1f || viewport.y <= 0f || viewport.y >= 1f)
                continue;

            float score = side == 0
                ? Vector2.Distance(viewport, new Vector2(0.5f, 0.5f)) + 0.3f * distance / lockOnRadius
                : (viewport.x - currentX) * side;
            if (score <= 0f || score >= bestScore || !HasLineOfSight(point)) continue;

            best = enemy;
            bestScore = score;
        }

        return best;
    }

    Vector3 TargetPoint(Transform enemy)
    {
        Transform point = enemy == currentTarget ? targetPointCache : enemy.Find("LockOn");
        return point != null ? point.position : enemy.position + Vector3.up * enemyLookOffsetY;
    }

    bool HasLineOfSight(Vector3 point) =>
        !Physics.Linecast(transform.position + Vector3.up * eyeHeight, point, sightBlockers, QueryTriggerInteraction.Ignore);

    void Lock(EnemyHealth enemy)
    {
        targetHealth = enemy;
        currentTarget = enemy.transform;
        targetPointCache = currentTarget.Find("LockOn");
        lookAtVelocity = Vector3.zero;
        lostSightTime = 0f;
        locked = true;

        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(true);
        if (attackScript != null) attackScript.lockedTarget = currentTarget;

        currentTarget.GetComponent<EnemyHealthBar>()?.SetLockOnState(true);

        SetLockCamera(true);
    }

    void DisableLockOn()
    {
        if (currentTarget != null && currentTarget.gameObject.activeInHierarchy)
        {
            currentTarget.GetComponent<EnemyHealthBar>()?.SetLockOnState(false);
        }

        locked = false;
        targetHealth = null;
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
            desired = TargetPoint(currentTarget);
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

        Vector3 screenPos = mainCamera.WorldToScreenPoint(TargetPoint(currentTarget));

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