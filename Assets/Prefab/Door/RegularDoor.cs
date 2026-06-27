using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class RegularDoor : MonoBehaviour
{
  [SerializeField] private Transform hinge;
  [SerializeField] private float openAngle = 100f;
  [SerializeField] private float openDuration = 0.4f;
  [SerializeField] private int openDirection = 1; // 1 oppure -1
  [SerializeField] private string playerTag = "Player";
  [SerializeField] private string interactMessage = "[E] Open";

  private bool playerInside;
  private bool isOpen;
  private bool isMoving;

  private Quaternion closedRotation;
  private Quaternion openRotation;

  private void Awake()
  {
    if (hinge == null)
      hinge = transform;

    closedRotation = hinge.localRotation;
    openRotation = closedRotation * Quaternion.Euler(0f, openAngle * openDirection, 0f);
  }

  private void Update()
  {
    if (!playerInside || isMoving)
      return;

    if (InteractPressed())
    {
      InteractionPromptUI.Instance?.Hide();
      StartCoroutine(RotateDoor(isOpen ? closedRotation : openRotation));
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

  private IEnumerator RotateDoor(Quaternion targetRotation)
  {
    isMoving = true;

    Quaternion startRotation = hinge.localRotation;
    float elapsed = 0f;

    while (elapsed < openDuration)
    {
      elapsed += Time.deltaTime;
      float t = elapsed / openDuration;
      t = t * t * (3f - 2f * t);

      hinge.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
      yield return null;
    }

    hinge.localRotation = targetRotation;
    isOpen = !isOpen;
    isMoving = false;
  }
  private void OnTriggerEnter(Collider other)
  {
    if (other.CompareTag(playerTag))
    {
      playerInside = true;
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
}
