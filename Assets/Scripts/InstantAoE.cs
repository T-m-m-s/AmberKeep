using UnityEngine;
using StarterAssets;

public class InstantAoE : MonoBehaviour
{
    [Header("Impostazioni Esplosione")]
    public float radius = 5f;
    public int damage = 30;
    public float visualLifeTime = 2f;
    public LayerMask playerLayer;

    void Start()
    {
        Detonate();
        
        Destroy(gameObject, visualLifeTime);
    }

    private GameObject owner;

public void SetOwner(GameObject newOwner)
{
    owner = newOwner;
}

    void Detonate()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, radius, playerLayer);
        PlayerStats.HitArea(hits, damage, transform.position, owner != null ? owner : gameObject);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
