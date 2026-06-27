using TMPro;
using UnityEngine;

public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text promptText;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (root == null)
        {
            Transform t = transform.Find("HUDPanel/CenterBottom/InteractionPrompt");
            if (t != null)
                root = t.gameObject;
        }

        if (promptText == null && root != null)
            promptText = root.GetComponentInChildren<TMP_Text>(true);

        Hide();
    }

    public void Show(string text)
    {
        if (promptText != null)
            promptText.text = text;

        if (root != null)
            root.SetActive(true);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }
}
