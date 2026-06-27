using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CollectibleEntryUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text nameText;

    private CollectibleData currentData;
    private Action<CollectibleData> onClick;

    public void Setup(CollectibleData data, Action<CollectibleData> clickCallback)
    {
        currentData = data;
        onClick = clickCallback;

        if (icon != null)
            icon.sprite = data.icon;

        if (nameText != null)
            nameText.text = data.itemName;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke(currentData));
    }
}
