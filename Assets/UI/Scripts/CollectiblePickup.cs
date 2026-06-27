using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class CollectiblePickup : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private CollectibleData collectibleData;

    [Header("Visual")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float rotateSpeed = 70f;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("Interaction")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string interactMessage = "[E] Pick up item";

    private Vector3 startLocalPos;
    private bool playerInside;
    private bool collected;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Start()
    {
        if (visualRoot == null)
            visualRoot = transform;

        startLocalPos = visualRoot.localPosition;
    }

    private void Update()
    {
        HandleVisuals();

        if (!playerInside || collected)
            return;

        if (InteractPressed())
        {
            Debug.Log($"[CollectiblePickup] E premuto su: {name}");
            Collect();
        }
    }

    private void HandleVisuals()
    {
        if (visualRoot == null)
            return;

        visualRoot.Rotate(0f, rotateSpeed * Time.deltaTime, 0f);

        Vector3 pos = startLocalPos;
        pos.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        visualRoot.localPosition = pos;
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

    private void Collect()
    {
        Debug.Log($"[CollectiblePickup] Collect() chiamato su: {name}");

        if (collectibleData == null)
        {
            Debug.LogWarning($"[CollectiblePickup] CollectibleData mancante su {name}", this);
            return;
        }

        if (CollectiblesInventory.Instance == null)
        {
            Debug.LogWarning("[CollectiblePickup] CollectiblesInventory.Instance è NULL in scena.");
            return;
        }

        Debug.Log($"[CollectiblePickup] Tentativo raccolta item: {collectibleData.itemName} | id: {collectibleData.id}");

        bool added = CollectiblesInventory.Instance.AddCollectible(collectibleData);

        Debug.Log($"[CollectiblePickup] AddCollectible result = {added}");

        if (!added)
            return;

        collected = true;
        playerInside = false;

        InteractionPromptUI.Instance?.Hide();

        TopRightPopupUI.Instance?.Show(
            collectibleData.itemName,
            collectibleData.effectText,
            collectibleData.icon,
            4f
        );

        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other) || collected)
            return;

        playerInside = true;

        string prompt = collectibleData != null
            ? $"[E] Pick up {collectibleData.itemName}"
            : interactMessage;

        Debug.Log($"[CollectiblePickup] Player entrato nel trigger di {name}");
        InteractionPromptUI.Instance?.Show(prompt);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerInside = false;
        Debug.Log($"[CollectiblePickup] Player uscito dal trigger di {name}");
        InteractionPromptUI.Instance?.Hide();
    }

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag))
            return true;

        if (other.GetComponentInParent<PlayerStats>() != null)
            return true;

        return false;
    }
}
