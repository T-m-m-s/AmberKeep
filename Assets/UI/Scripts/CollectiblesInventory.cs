using System;
using System.Collections.Generic;
using UnityEngine;

public class CollectiblesInventory : MonoBehaviour
{
    public static CollectiblesInventory Instance { get; private set; }

    [SerializeField] private List<CollectibleData> collectedItems = new();

    private HashSet<string> collectedIds = new();

    public IReadOnlyList<CollectibleData> CollectedItems => collectedItems;

    public event Action<CollectibleData> OnCollectibleAdded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        foreach (var item in collectedItems)
        {
            if (item != null && !string.IsNullOrEmpty(item.id))
                collectedIds.Add(item.id);
        }
    }

    public bool AddCollectible(CollectibleData data)
    {
        if (data == null || string.IsNullOrEmpty(data.id))
            return false;

        if (collectedIds.Contains(data.id))
            return false;

        collectedIds.Add(data.id);
        collectedItems.Add(data);

        OnCollectibleAdded?.Invoke(data);
        return true;
    }

    public bool HasCollectible(string id)
    {
        return collectedIds.Contains(id);
    }
}
