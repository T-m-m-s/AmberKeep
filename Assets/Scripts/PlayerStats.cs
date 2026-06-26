using UnityEngine;
using UnityEngine.UI;

public class PlayerStats : MonoBehaviour
{
    [Header("Salute")]
    public float maxHealth = 100f;
    public float currentHealth;
    public Slider healthBar; // Da collegare poi alla UI a schermo

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public Slider staminaBar; // Da collegare poi alla UI a schermo

    [Header("Rigenerazione Stamina")]
    [Tooltip("Quanta stamina viene recuperata ogni secondo")]
    public float staminaRegenRate = 15f; 
    [Tooltip("Tempo di attesa (secondi) prima che la stamina ricominci a salire dopo un consumo")]
    public float staminaRegenDelay = 1.5f; 

    [Header("Impostazioni UI")]
    [Tooltip("Quanti pixel di larghezza per ogni punto di statistica (es. 100 HP * 4 = 400 pixel)")]
    public float uiPixelsPerPoint = 4f;

    private float regenTimer;
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
        
        // Inizializza i valori al massimo
        currentHealth = maxHealth;
        currentStamina = maxStamina;

        // Inizializza le barre della UI (se assegnate)
        if (healthBar) healthBar.maxValue = maxHealth;
        if (staminaBar) staminaBar.maxValue = maxStamina;

        ResizeBarsUI();
        UpdateUI();
    }

    void Update()
    {
        // Logica Rigenerazione Stamina
        if (currentStamina < maxStamina)
        {
            if (regenTimer > 0)
            {
                regenTimer -= Time.deltaTime; // Attende il delay
            }
            else
            {
                currentStamina += staminaRegenRate * Time.deltaTime; // Ricarica fluida
                if (currentStamina > maxStamina) currentStamina = maxStamina;
                if (staminaBar) staminaBar.value = currentStamina;
            }
        }
    }

    // Chiamato dall'arma del nemico
    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        if (currentHealth < 0) currentHealth = 0;
        
        UpdateUI();

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            // Opzionale: fai partire l'animazione del colpo subito
            // animator.SetTrigger("GetHit"); 
        }
    }

    // Metodo booleano per consumare stamina. Ritorna VERO se l'azione è permessa, FALSO se sei a corto di fiato.
    public bool ConsumeStamina(float amount)
    {
        if (currentStamina >= amount)
        {
            currentStamina -= amount;
            regenTimer = staminaRegenDelay; // Resetta il timer di ricarica
            UpdateUI();
            return true; // Azione approvata
        }
        
        Debug.Log("Stamina esaurita!");
        return false; // Azione negata
    }

    private void UpdateUI()
    {
        if (healthBar) healthBar.value = currentHealth;
        if (staminaBar) staminaBar.value = currentStamina;
    }

    private void Die()
    {
        Debug.Log("Il Player è Morto!");
        // animator.SetTrigger("Death");
        // Qui bloccheremo l'input in futuro
    }
    private void ResizeBarsUI()
    {
        // Ridimensiona la barra della Salute
        if (healthBar != null)
        {
            RectTransform hpRect = healthBar.GetComponent<RectTransform>();
            // sizeDelta gestisce Width e Height. Modifichiamo solo la X (Width), lasciando intatta la Y (Height)
            hpRect.sizeDelta = new Vector2(maxHealth * uiPixelsPerPoint, hpRect.sizeDelta.y);
        }

        // Ridimensiona la barra della Stamina
        if (staminaBar != null)
        {
            RectTransform staminaRect = staminaBar.GetComponent<RectTransform>();
            staminaRect.sizeDelta = new Vector2(maxStamina * uiPixelsPerPoint, staminaRect.sizeDelta.y);
        }
    }
}