using UnityEngine;

public class CollectiblePickup : MonoBehaviour
{
    [SerializeField] private CollectibleData collectibleData;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (CollectiblesInventory.Instance != null &&
            CollectiblesInventory.Instance.AddCollectible(collectibleData))
        {
            Debug.Log("Raccolto: " + collectibleData.itemName);

            // Qui dopo puoi:
            // 1. applicare il bonus
            // 2. mostrare il popup in alto a destra

            Destroy(gameObject);
        }
    }
}
