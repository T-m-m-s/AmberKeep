using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(SphereCollider))]
public class Checkpoint : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject idleVfx;
    [SerializeField] private GameObject activeVfx;
    [SerializeField] private Light checkpointLight;
    [SerializeField] private Renderer[] emissiveRenderers;
    [SerializeField] private string playerTag = "Player";

    [Header("Interaction")]
    [SerializeField] private bool activateOnlyOnce = true;
    [SerializeField] private string interactMessage = "[E] Activate";

    [Header("Visual State")]
    [SerializeField] private Color inactiveLightColor = new Color(1f, 0.45f, 0.15f);
    [SerializeField] private Color activeLightColor = new Color(1f, 0.75f, 0.25f);
    [SerializeField] private float inactiveLightIntensity = 0.7f;
    [SerializeField] private float activeLightIntensity = 3.5f;
    [SerializeField] private Color inactiveEmissionColor = new Color(0.2f, 0.08f, 0.02f);
    [SerializeField] private Color activeEmissionColor = new Color(1.2f, 0.45f, 0.1f);

    private bool playerInside;
    private bool isCurrent;
    private bool hasBeenActivated;

    private void Awake()
    {
        if (spawnPoint == null)
            spawnPoint = transform;

        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;

        SetVisualState(false);
    }

    private void Update()
    {
        if (!playerInside)
            return;

        if (activateOnlyOnce && hasBeenActivated && isCurrent)
            return;

        if (InteractPressed())
        {
            InteractionPromptUI.Instance?.Hide();
            Activate();
        }
    }

    private bool InteractPressed()
    {
        bool keyboard = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        bool gamepad =
            Gamepad.current != null &&
            (
                Gamepad.current.buttonWest.wasPressedThisFrame ||
                Gamepad.current.buttonSouth.wasPressedThisFrame
            );

        return keyboard || gamepad;
    }

    public void Activate()
    {
        if (CheckpointManager.Instance == null)
        {
            Debug.LogWarning("CheckpointManager non presente in scena.");
            return;
        }

        CheckpointManager.Instance.SetCheckpoint(this);
        hasBeenActivated = true;
    }

    public void SetCurrent(bool value)
    {
        isCurrent = value;
        SetVisualState(value);
    }

    private void SetVisualState(bool active)
    {
        if (idleVfx != null)
            idleVfx.SetActive(!active);

        if (activeVfx != null)
            activeVfx.SetActive(active);

        if (checkpointLight != null)
        {
            checkpointLight.color = active ? activeLightColor : inactiveLightColor;
            checkpointLight.intensity = active ? activeLightIntensity : inactiveLightIntensity;
        }

        SetEmission(active ? activeEmissionColor : inactiveEmissionColor);
    }

    private void SetEmission(Color emissionColor)
    {
        if (emissiveRenderers == null)
            return;

        foreach (Renderer rend in emissiveRenderers)
        {
            if (rend == null)
                continue;

            foreach (Material mat in rend.materials)
            {
                if (mat != null && mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionColor);
                }
            }
        }
    }

    public Vector3 GetSpawnPosition()
    {
        return spawnPoint.position;
    }

    public Quaternion GetSpawnRotation()
    {
        return spawnPoint.rotation;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInside = true;

            if (!(activateOnlyOnce && hasBeenActivated && isCurrent))
                InteractionPromptUI.Instance?.Show(interactMessage);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInside = false;
            InteractionPromptUI.Instance?.Hide();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.5f);

        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }

        if (spawnPoint != null)
        {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(spawnPoint.position, 0.15f);
            Gizmos.DrawLine(spawnPoint.position, spawnPoint.position + spawnPoint.forward * 0.8f);
        }
    }
}
