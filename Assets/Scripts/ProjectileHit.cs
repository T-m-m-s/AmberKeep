using UnityEngine;
using StarterAssets;

public class ProjectileHit : MonoBehaviour
{
    [Header("Impostazioni Movimento")]
    public float speed = 12f;
    public float lifeTime = 4f;

    [Header("Impostazioni Danno")]
    public int damage = 15;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private GameObject owner;

public void SetOwner(GameObject newOwner)
{
    owner = newOwner;
}

    void OnTriggerEnter(Collider other)
    {
        PlayerStats player = PlayerStats.FromBody(other);

        if (player != null)
        {
            player.ReceiveHit(damage, transform.position, owner != null ? owner : gameObject);
            Destroy(gameObject);
        }
        else if (other.GetComponentInParent<PlayerStats>() != null)
        {
            // Shield or sword: fly on to the body.
        }
        else if (other.gameObject.layer != LayerMask.NameToLayer("Enemy"))
        {
            Debug.Log($"[{Time.time}] Proiettile esploso contro: " + other.gameObject.name);
            Destroy(gameObject);
        }
    }
}
