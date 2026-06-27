using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

public class StoryTransitionUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text contentText;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private Button continueButton;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;

    private Action onContinue;

    private void Start()
    {
        if (root != null)
            root.SetActive(false);

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(HandleContinue);
        }
    }

    public void Show(string title, string content, string cta, Action callback)
    {
        onContinue = callback;

        if (titleText != null)
            titleText.text = title;

        if (contentText != null)
            contentText.text = content;

        if (buttonText != null)
            buttonText.text = cta;

        if (root != null)
            root.SetActive(true);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetLookInputEnabled(false);
    }

    private void HandleContinue()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetLookInputEnabled(true);

        onContinue?.Invoke();
    }

    private void SetLookInputEnabled(bool enabled)
    {
        if (starterAssetsInputs == null)
            return;

        starterAssetsInputs.look = Vector2.zero;
        starterAssetsInputs.cursorInputForLook = enabled;
    }
}
