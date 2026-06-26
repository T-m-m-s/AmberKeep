using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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

    private void Start()
    {
        if (menuRoot != null)
            menuRoot.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleMenu();
        }

        if (menuRoot != null && menuRoot.activeSelf &&
            Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseMenu();
        }
    }

    public void ToggleMenu()
    {
        if (menuRoot == null)
            return;

        bool newState = !menuRoot.activeSelf;
        menuRoot.SetActive(newState);

        if (newState)
            RefreshList();
    }

    public void CloseMenu()
    {
        if (menuRoot != null)
            menuRoot.SetActive(false);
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
