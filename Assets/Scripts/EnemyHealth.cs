using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    private float currentHealth;

    void Start()
    {
        currentHealth = maxHealth;
    }

    // !!! FONDAMENTALE: Deve essere public per essere visto dalla spada !!!
    public void TakeDamage(float damageAmount)
    {
        currentHealth -= damageAmount;
        Debug.Log($"Nemico colpito! Vita rimasta: {currentHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("Il nemico è morto!");
        // Qui puoi distruggere l'oggetto o attivare un'animazione
        Destroy(gameObject); 
    }
}