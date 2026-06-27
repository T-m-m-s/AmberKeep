using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteractable : MonoBehaviour
{
    public enum AllowedSide
    {
        PositiveZ,
        NegativeZ
    }

    [Header("References")]
    [SerializeField] private Transform hinge;
    [SerializeField] private Transform sideReference;
    [SerializeField] private string playerTag = "Player";

    [Header("Opening")]
    [SerializeField] private float openAngle = 120f;
    [SerializeField] private float openDuration = 0.4f;
    [SerializeField] private int openDirection = 1;
    [SerializeField] private AllowedSide allowedSide = AllowedSide.NegativeZ;
    [SerializeField] private string interactMessage = "[E] Open";

    private Transform currentPlayer;
    private bool playerInside;
    private bool hasOpened;
    private bool isMoving;

    private Quaternion closedRotation;
    private Quaternion openRotation;

    private void Awake()
    {
      if (hinge == null)
        Debug.LogError("Hinge non assegnato.", this);

      if (sideReference == null)
        sideReference = transform;

      closedRotation = hinge.localRotation;
      openRotation = closedRotation * Quaternion.Euler(0f, openAngle * openDirection, 0f);
    }

    private void Update()
    {
      if (hasOpened || isMoving || !playerInside || currentPlayer == null)
        return;

      if (!IsPlayerOnAllowedSide())
      {
        InteractionPromptUI.Instance?.Hide();
        return;
      }

      InteractionPromptUI.Instance?.Show(interactMessage);

      if (InteractPressed())
      {
        InteractionPromptUI.Instance?.Hide();
        StartCoroutine(OpenDoor());
      }
    }

    private bool InteractPressed()
    {
      bool keyboard = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
      bool gamepad = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
      return keyboard || gamepad;
    }

    private bool IsPlayerOnAllowedSide()
    {
      Vector3 localPlayerPos = sideReference.InverseTransformPoint(currentPlayer.position);

      return allowedSide == AllowedSide.NegativeZ
        ? localPlayerPos.z < 0f
        : localPlayerPos.z > 0f;
    }

    private IEnumerator OpenDoor()
    {
      isMoving = true;

      Quaternion startRotation = hinge.localRotation;
      float elapsed = 0f;

      while (elapsed < openDuration)
      {
        elapsed += Time.deltaTime;
        float t = elapsed / openDuration;
        t = t * t * (3f - 2f * t);

        hinge.localRotation = Quaternion.Slerp(startRotation, openRotation, t);
        yield return null;
      }

      hinge.localRotation = openRotation;
      hasOpened = true;
      isMoving = false;

      GetComponent<Collider>().enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
      if (!other.CompareTag(playerTag))
        return;

      playerInside = true;
      currentPlayer = other.transform;

      if (IsPlayerOnAllowedSide())
        InteractionPromptUI.Instance?.Show(interactMessage);
    }

    private void OnTriggerExit(Collider other)
    {
      if (!other.CompareTag(playerTag))
        return;

      playerInside = false;

      if (currentPlayer == other.transform)
        currentPlayer = null;

      InteractionPromptUI.Instance?.Hide();
    }
}
