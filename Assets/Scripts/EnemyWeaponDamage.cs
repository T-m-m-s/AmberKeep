using UnityEngine;
using StarterAssets;

public class EnemyWeaponDamage : MonoBehaviour
{
    [Header("Impostazioni Danno")]
    public int damageAmount = 20;

    private bool hasHitThisAttack = false; 

    // Set when several colliders make up one swing: they all use the first one's flag.
    private EnemyWeaponDamage guard;

    public void ShareGuard(EnemyWeaponDamage first)
    {
        guard = first;
    }

    public void ClearHit()
    {
        Guard.hasHitThisAttack = false;
    }

    private EnemyWeaponDamage Guard => guard != null ? guard : this;

    private void OnTriggerEnter(Collider other)
    {
        PlayerStats player = PlayerStats.FromBody(other);
        if (player == null || Guard.hasHitThisAttack) return;

        Guard.hasHitThisAttack = true;
        player.ReceiveHit(damageAmount, transform.position, gameObject);
    }
}
