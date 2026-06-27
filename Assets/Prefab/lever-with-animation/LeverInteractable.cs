using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class LeverInteractable : MonoBehaviour
{
    public event Action<LeverInteractable> OnLeverActivated;

    [SerializeField] private Animator animator;
    [SerializeField] private string triggerName = "Pull";
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string interactMessage = "[E] Pull Lever";

    private bool playerInside;
    private bool isActivated;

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

    public bool IsActivated => isActivated;
}
