using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TopRightPopupUI : MonoBehaviour
{
    public static TopRightPopupUI Instance { get; private set; }

    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text detailsText;
    [SerializeField] private Image iconImage;

    private Coroutine hideCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (root != null)
            root.SetActive(false);
    }

    public void Show(string title, string details, Sprite icon = null, float duration = 5f)
    {
        if (titleText != null)
            titleText.text = title;

        if (detailsText != null)
            detailsText.text = details;

        if (iconImage != null)
        {
            if (icon != null)
            {
                iconImage.sprite = icon;
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                iconImage.gameObject.SetActive(false);
            }
        }

        if (root != null)
            root.SetActive(true);

        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        hideCoroutine = StartCoroutine(HideAfterDelay(duration));
    }

    public void Hide()
    {
        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        if (root != null)
            root.SetActive(false);
    }

    private IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (root != null)
            root.SetActive(false);
    }
}
