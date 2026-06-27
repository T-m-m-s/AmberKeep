using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CollectiblesInventory : MonoBehaviour
{
    public static CollectiblesInventory Instance { get; private set; }

    [SerializeField] private List<CollectibleData> collectedItems = new();
    [SerializeField] private List<CollectibleData> allCollectibles = new();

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

    public List<string> GetCollectedIds()
    {
        return collectedItems
            .Where(x => x != null && !string.IsNullOrEmpty(x.id))
            .Select(x => x.id)
            .ToList();
    }

    public void ClearAll()
    {
        collectedItems.Clear();
        collectedIds.Clear();
    }

    public void LoadFromIds(IEnumerable<string> ids)
    {
        ClearAll();

        foreach (string id in ids)
        {
            CollectibleData data = allCollectibles.Find(x => x != null && x.id == id);
            if (data != null)
                AddCollectible(data);
        }
    }
}
