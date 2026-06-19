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
    
    private Transform currentTarget;
    private Camera mainCamera;
    private Attack attackScript;

    void Start()
    {
        mainCamera = Camera.main;
        attackScript = GetComponent<Attack>();
        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(false);
    }

    void Update()
    {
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

    // Ritorna il target attuale per permettere a ThirdPersonController di leggerlo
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
        }
    }

    void DisableLockOn()
    {
        currentTarget = null;
        if (lockOnIcon != null) lockOnIcon.gameObject.SetActive(false);
        if (attackScript != null) attackScript.lockedTarget = null;
    }

    void UpdateLockOnUI()
    {
        if (lockOnIcon == null) return;

        // Centriamo il pallino leggermente sopra il pivot del nemico (altezza petto/testa)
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