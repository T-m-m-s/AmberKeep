using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CollectibleMenuUI : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private GameObject menuRoot;

    [Header("Left Panel")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private CollectibleEntryUI entryPrefab;

    [Header("Right Panel")]
    [SerializeField] private TMP_Text selectedName;
    [SerializeField] private Image selectedImage;
    [SerializeField] private TMP_Text selectedDescription;

    [SerializeField] private StarterAssets.StarterAssetsInputs starterAssetsInputs;

    private bool isOpen;
    public bool IsOpen => isOpen;

    private void Start()
    {
        // The list must grow with its entries, or the last ones are clipped and nothing can scroll to them.
        if (contentParent != null && contentParent.GetComponent<ContentSizeFitter>() == null)
            contentParent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (menuRoot != null)
            menuRoot.SetActive(false);

        isOpen = false;
    }

    private void Update()
    {
        if (GameInput.Find("Inventory")?.WasPressedThisFrame() ?? false)
        {
            ToggleMenu();
        }
    }

    private void SetLookInputEnabled(bool enabled)
{
    if (starterAssetsInputs == null)
        return;

    starterAssetsInputs.look = Vector2.zero;
    starterAssetsInputs.cursorInputForLook = enabled;
}

    public void ToggleMenu()
    {
        if (menuRoot == null)
            return;

        if (isOpen)
            CloseMenu();
        else
            OpenMenu();
    }

public void OpenMenu()
{
    // Only the screen that paused the game may unpause it, so never open on top of one.
    if (Time.timeScale == 0f)
        return;

    isOpen = true;
    menuRoot.SetActive(true);
    RefreshList();

    Time.timeScale = 0f;
    Cursor.lockState = CursorLockMode.None;
    Cursor.visible = true;
    SetLookInputEnabled(false);
}

public void CloseMenu()
{
    isOpen = false;
    menuRoot.SetActive(false);

    Time.timeScale = 1f;
    Cursor.lockState = CursorLockMode.Locked;
    Cursor.visible = false;
    SetLookInputEnabled(true);
}
    public void RefreshList()
    {
        ClearContent();

        if (CollectiblesInventory.Instance == null)
        {
            ClearDetails();
            return;
        }

        var items = CollectiblesInventory.Instance.CollectedItems;

        if (items.Count == 0)
        {
            ClearDetails();
            return;
        }

        foreach (var item in items)
        {
            var entry = Instantiate(entryPrefab, contentParent);
            entry.Setup(item, ShowDetails);
        }

        ShowDetails(items[0]);
    }

    public void ShowDetails(CollectibleData data)
    {
        if (data == null)
        {
            ClearDetails();
            return;
        }

        if (selectedName != null)
            selectedName.text = data.itemName;

        if (selectedImage != null)
            selectedImage.sprite = data.icon;

        if (selectedDescription != null)
            selectedDescription.text = $"Effect: {data.effectText}\n\n{data.loreText}";
    }

    private void ClearContent()
    {
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            Destroy(contentParent.GetChild(i).gameObject);
        }
    }

    private void ClearDetails()
    {
        if (selectedName != null)
            selectedName.text = "No item selected";

        if (selectedImage != null)
            selectedImage.sprite = null;

        if (selectedDescription != null)
            selectedDescription.text = "No collectibles found yet.";
    }
}
