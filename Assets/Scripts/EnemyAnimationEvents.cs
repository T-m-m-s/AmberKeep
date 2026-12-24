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
            weaponCollider.enabled = false;
        }
    }

    public void OpenWeaponCollider()
    {
        if (weaponCollider != null)
        {
            weaponCollider.enabled = true;
            if (weaponDamageScript != null)
            {
                weaponDamageScript.ClearHit();
            }
        }
    }

    public void CloseWeaponCollider()
    {
        if (weaponCollider != null)
        {
            weaponCollider.enabled = false;
        }
    }
}