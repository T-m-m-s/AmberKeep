using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

public class StorySequenceUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private Image panelImage;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextButtonText;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;

    private StorySequenceData currentSequence;
    private Action onFinished;
    private int currentIndex;
    private bool isOpen;

    private void Start()
    {
        if (root != null)
            root.SetActive(false);

        if (nextButton != null)
        {
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(HandleNext);
        }
    }

    public void ShowSequence(StorySequenceData sequence, Action finishedCallback)
    {
        if (sequence == null || sequence.slides == null || sequence.slides.Count == 0)
        {
            finishedCallback?.Invoke();
            return;
        }

        currentSequence = sequence;
        onFinished = finishedCallback;
        currentIndex = 0;
        isOpen = true;

        if (root != null)
            root.SetActive(true);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetLookInputEnabled(false);

        Refresh();
    }

    private void HandleNext()
    {
        if (!isOpen || currentSequence == null)
            return;

        currentIndex++;

        if (currentIndex >= currentSequence.slides.Count)
        {
            CloseSequence();
            return;
        }

        Refresh();
    }

    private void Refresh()
    {
        StorySlide slide = currentSequence.slides[currentIndex];

        if (panelImage != null)
        {
            panelImage.sprite = slide.image;
            panelImage.enabled = slide.image != null;
        }

        if (captionText != null)
            captionText.text = slide.caption;

        if (nextButtonText != null)
        {
            nextButtonText.text = currentIndex == currentSequence.slides.Count - 1
                ? currentSequence.lastButtonLabel
                : "Next";
        }
    }

    private void CloseSequence()
    {
        isOpen = false;

        if (root != null)
            root.SetActive(false);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetLookInputEnabled(true);

        Action callback = onFinished;

        currentSequence = null;
        onFinished = null;

        callback?.Invoke();
    }

    private void SetLookInputEnabled(bool enabled)
    {
        if (starterAssetsInputs == null)
            return;

        starterAssetsInputs.look = Vector2.zero;
        starterAssetsInputs.cursorInputForLook = enabled;
    }
}
