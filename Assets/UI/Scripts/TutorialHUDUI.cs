using TMPro;
using UnityEngine;

public class TutorialHUDUI : MonoBehaviour
{
    public static TutorialHUDUI Instance { get; private set; }

    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private TMP_Text contentText;

    private string rawContent;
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
            Transform t = transform.Find("HUDPanel/CenterTop/TutorialHUD");
            if (t != null)
                root = t.gameObject;
        }

        if (root != null)
        {
            if (labelText == null)
            {
                Transform label = root.transform.Find("Label");
                if (label != null)
                    labelText = label.GetComponent<TMP_Text>();
            }

            if (contentText == null)
            {
                Transform content = root.transform.Find("Content");
                if (content != null)
                    contentText = content.GetComponent<TMP_Text>();
            }
        }

        Hide();
    }

    public void Show(string label, string content)
    {
        if (labelText != null)
            labelText.text = label;

        rawContent = content;
        Refresh();

        if (root != null)
            root.SetActive(true);
    }

    private void Update()
    {
        if (shownForPad != GameInput.UsingGamepad)
            Refresh();
    }

    private void Refresh()
    {
        shownForPad = GameInput.UsingGamepad;
        if (contentText != null)
            contentText.text = GameInput.Localize(rawContent);
    }

    public void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }
}
