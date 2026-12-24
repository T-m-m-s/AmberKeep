using TMPro;
using UnityEngine;

public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }

    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text promptText;

    static readonly (string keys, string pad)[] FixedHints =
    {
        ("[R]", "[Y]"), ("[TAB] Details", "[Select] Details"), ("[TAB] Exit", "[B] Exit"),
        ("[ESC] To Resume Game", "[B] To Resume Game")
    };

    private string rawText;
    private bool shownForPad;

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
        rawText = text;
        Refresh();

        if (root != null)
            root.SetActive(true);
    }

    private void Update()
    {
        // The device can change while a prompt is on screen.
        if (shownForPad == GameInput.UsingGamepad)
            return;

        shownForPad = GameInput.UsingGamepad;
        Refresh();

        // Key hints that are fixed labels on the same canvas.
        foreach (TMP_Text label in transform.root.GetComponentsInChildren<TMP_Text>(true))
        {
            foreach (var (keys, pad) in FixedHints)
            {
                if (label.text == (shownForPad ? keys : pad))
                    label.text = shownForPad ? pad : keys;
            }
        }
    }

    private void Refresh()
    {
        if (promptText != null)
            promptText.text = GameInput.Localize(rawText);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }
}
