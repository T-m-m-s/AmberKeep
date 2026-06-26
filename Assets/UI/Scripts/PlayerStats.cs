using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Base Stats")]
    [SerializeField] private float baseMaxHealth = 100f;
    [SerializeField] private float baseDamage = 20f;
    [SerializeField] private float baseMaxStamina = 100f;
    [SerializeField] private float baseHealAmount = 35f;
    [SerializeField] private float baseDamageReductionPercent = 0f;
    [SerializeField] private float baseDodgeWindowMultiplier = 1f;
    [SerializeField] private float baseStaminaRegen = 15f;
    [SerializeField] private int baseMaxHealCharges = 3;

    [Header("Runtime Stats")]
    public float maxHealth;
    public float currentHealth;
    public float damage;
    public float maxStamina;
    public float currentStamina;
    public float healAmount;
    public float damageReductionPercent;
    public float dodgeWindowMultiplier;
    public float staminaRegen;
    public int maxHealCharges;
    public int currentHealCharges;

    private void Awake()
    {
        ResetStatsToBase();
    }

    public void ResetStatsToBase()
    {
        maxHealth = baseMaxHealth;
        currentHealth = maxHealth;

        damage = baseDamage;

        maxStamina = baseMaxStamina;
        currentStamina = maxStamina;

        healAmount = baseHealAmount;
        damageReductionPercent = baseDamageReductionPercent;
        dodgeWindowMultiplier = baseDodgeWindowMultiplier;
        staminaRegen = baseStaminaRegen;

        maxHealCharges = baseMaxHealCharges;
        currentHealCharges = maxHealCharges;
    }

    public void AddMaxHealthPercent(float percent)
    {
        maxHealth *= 1f + percent;
        currentHealth = maxHealth;
    }

    public void AddDamagePercent(float percent)
    {
        damage *= 1f + percent;
    }

    public void AddStaminaPercent(float percent)
    {
        maxStamina *= 1f + percent;
        currentStamina = maxStamina;
    }

    public void AddHealPowerPercent(float percent)
    {
        healAmount *= 1f + percent;
    }

    public void AddDamageReductionPercent(float percent)
    {
        damageReductionPercent = Mathf.Clamp01(damageReductionPercent + percent);
    }

    public void AddExtraHealCharge(int amount)
    {
        maxHealCharges += amount;
        currentHealCharges += amount;
    }

    public void AddDodgeWindowPercent(float percent)
    {
        dodgeWindowMultiplier *= 1f + percent;
    }

    public void AddStaminaRegenPercent(float percent)
    {
        staminaRegen *= 1f + percent;
    }
}
