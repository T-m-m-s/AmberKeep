using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class LeverInteractable : MonoBehaviour
{
  public event Action<LeverInteractable> OnLeverActivated;

  [SerializeField] private Animator animator;
  [SerializeField] private string triggerName = "Pull";
  [SerializeField] private string playerTag = "Player";
  [SerializeField] private string interactMessage = "[E] Pull Lever";
  [SerializeField] private string leverId;

  private bool playerInside;
  private bool isActivated;

  private void Start()
  {
    if (SaveSystem.IsLeverActivated(SceneManager.GetActiveScene().name, leverId))
      RestoreActivatedState();
  }

  private void Awake()
  {
    if (animator == null)
      animator = GetComponent<Animator>();
  }

  private void Update()
  {
    if (!playerInside || isActivated)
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
    bool gamepad = Gamepad.current != null &&
      (Gamepad.current.buttonWest.wasPressedThisFrame ||
       Gamepad.current.buttonSouth.wasPressedThisFrame);

    return keyboard || gamepad;
  }


  public void Activate()
  {
    if (isActivated)
      return;

    isActivated = true;

    SaveSystem.SaveLeverActivated(SceneManager.GetActiveScene().name, leverId);

    if (animator != null)
      animator.SetTrigger(triggerName);

    OnLeverActivated?.Invoke(this);
  }

  private void OnTriggerEnter(Collider other)
  {
    if (other.CompareTag(playerTag))
    {
      playerInside = true;
      if (!isActivated)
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

  private void RestoreActivatedState()
{
    isActivated = true;
}

  public bool IsActivated => isActivated;
}
