using UnityEngine;

public class CollectiblePickup : MonoBehaviour
{
    [SerializeField] private CollectibleData data;
    [SerializeField] private string playerTag = "Player";

    private bool collected;

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        if (!other.CompareTag(playerTag))
            return;

        PlayerCollectibles playerCollectibles = other.GetComponentInParent<PlayerCollectibles>();

        if (playerCollectibles == null)
            return;

        bool success = playerCollectibles.Collect(data);

        if (!success)
            return;

        collected = true;
        Destroy(gameObject);
    }
}
