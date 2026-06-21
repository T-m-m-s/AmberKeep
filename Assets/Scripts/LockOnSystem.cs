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

    [Header("Inseguimento Telecamera")]
    public CinemachineCamera virtualCamera;    
    [Tooltip("Velocità con cui la telecamera ruota per guardare il nemico sotto lock-on")]
    public float cameraLookAtSpeed = 15f;
    
    private Transform currentTarget;
    private Camera mainCamera;
    private Attack attackScript;
    private PlayerRoll rollScript; // Recuperiamo il riferimento al roll per gestire lo smoothing

    void Start()
    {
        mainCamera = Camera.main;
        attackScript = GetComponent<Attack>();
        rollScript = GetComponent<PlayerRoll>();
        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(false);
    }

    void Update()
    {
        if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
        {
            if (currentTarget != null || lockOnIcon.gameObject.activeSelf)
            {
                DisableLockOn();
            }
        }
        
        if (Keyboard.current.qKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame))
        {
            ToggleLockOn();
        }

        if (currentTarget != null)
        {
            if (Vector3.Distance(transform.position, currentTarget.position) > lockOnRadius)
            {
                DisableLockOn();
                return;
            }

            UpdateLockOnUI();
        }
    }

    // NUOVO: Gestiamo la rotazione forzata della telecamera nel LateUpdate per evitare scatti
    void LateUpdate()
    {
        if (currentTarget != null && mainCamera != null)
        {
            // 1. Calcoliamo la direzione dalla telecamera verso il nemico (puntando al petto/testa del nemico)
            Vector3 targetCenter = currentTarget.position + Vector3.up * 1.2f;
            Vector3 targetDirection = targetCenter - mainCamera.transform.position;

            if (targetDirection != Vector3.zero)
            {
                // 2. Creiamo la rotazione target della telecamera
                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);

                // 3. Adattiamo la velocità: se sta rotolando ammortizziamo leggermente per dare fluidità
                bool isRolling = rollScript != null && rollScript.IsRolling;
                float currentSpeed = isRolling ? (cameraLookAtSpeed * 0.6f) : cameraLookAtSpeed;

                // 4. Ruotiamo la telecamera direttamente in modo continuo e slegato dal movimento del Player
                mainCamera.transform.rotation = Quaternion.Slerp(mainCamera.transform.rotation, targetRotation, currentSpeed * Time.deltaTime);
                
                // 5. Opzionale: Allineiamo anche la Cinemachine Camera per evitare che l'estensione resetti lo sguardo
                if (virtualCamera != null)
                {
                    virtualCamera.transform.rotation = mainCamera.transform.rotation;
                }
            }
        }
    }

    public Transform GetCurrentTarget()
    {
        return currentTarget;
    }

    void ToggleLockOn()
    {
        if (currentTarget != null)
        {
            DisableLockOn();
        }
        else
        {
            AttemptLockOn();
        }
    }

    void AttemptLockOn()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, lockOnRadius, enemyLayer);
        Transform closestEnemy = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            float distance = Vector3.Distance(transform.position, hit.transform.position);
            Vector3 screenPoint = mainCamera.WorldToViewportPoint(hit.transform.position);
            bool isVisible = screenPoint.z > 0 && screenPoint.x > 0 && screenPoint.x < 1 && screenPoint.y > 0 && screenPoint.y < 1;

            if (distance < closestDistance && isVisible)
            {
                closestDistance = distance;
                closestEnemy = hit.transform;
            }
        }

        if (closestEnemy != null)
        {
            currentTarget = closestEnemy;
            if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(true);
            if (attackScript != null) attackScript.lockedTarget = currentTarget;

            // INTEGRAZIONE: Notifica alla barra della vita del nemico che è stata agganciata
            currentTarget.GetComponent<EnemyHealthBar>()?.SetLockOnState(true);
        }
    }

    void DisableLockOn()
    {
        // INTEGRAZIONE: Avvisa il nemico che stiamo togliendo il lock prima di azzerare la variabile
        if (currentTarget != null)
        {
            currentTarget.GetComponent<EnemyHealthBar>()?.SetLockOnState(false);
        }

        currentTarget = null;
        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(false);
        if (attackScript != null) attackScript.lockedTarget = null;
    }

    void UpdateLockOnUI()
    {
        if (lockOnIcon == null) return;

        Vector3 targetOffsetPos = currentTarget.position + Vector3.up * 1.2f; 
        Vector3 screenPos = mainCamera.WorldToScreenPoint(targetOffsetPos);

        if (screenPos.z < 0)
        {
            lockOnIcon.gameObject.SetActive(false);
        }
        else
        {
            lockOnIcon.gameObject.SetActive(true);
            lockOnIcon.position = screenPos;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, lockOnRadius);
    }
}