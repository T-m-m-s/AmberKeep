using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour 
{
    public Collider weaponCollider;
    private EnemyWeaponDamage weaponDamageScript;

    void Start()
    {
        if (weaponCollider != null)
        {
            weaponDamageScript = weaponCollider.GetComponent<EnemyWeaponDamage>();
        }
    }

    // Chiamato sul frame di inizio fendente
    public void OpenWeaponCollider()
    {
        if (weaponCollider != null)
        {
            weaponCollider.enabled = true;
            if (weaponDamageScript != null)
            {
                weaponDamageScript.ClearHit(); // Resetta il controllo del multi-hit
            }
        }
    }

    // Chiamato sul frame di fine fendente
    public void CloseWeaponCollider()
    {
        if (weaponCollider != null)
        {
            weaponCollider.enabled = false;
        }
    }
}