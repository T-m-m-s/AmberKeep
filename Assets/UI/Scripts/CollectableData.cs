using UnityEngine;

public enum CollectibleEffectType
{
    MaxHealthPercent,
    DamagePercent,
    StaminaPercent,
    HealPowerPercent,
    DamageReductionPercent,
    ExtraHealCharge,
    DodgeWindowPercent,
    StaminaRegenPercent
}

[CreateAssetMenu(fileName = "CollectibleData", menuName = "Amber Keep/Collectible Data")]
public class CollectibleData : ScriptableObject
{
    [Header("Identity")]
    public string itemId;
    public string itemName;

    [TextArea(3, 6)]
    public string description;

    public Sprite icon;

    [Header("Primary Effect")]
    public CollectibleEffectType effectType;
    [Tooltip("Per i bonus percentuali usa valori tipo 0.10 per 10%")]
    public float effectValue = 0.10f;

    [Header("Optional Secondary Effect")]
    public bool hasSecondaryEffect;
    public CollectibleEffectType secondaryEffectType;
    [Tooltip("Per i bonus percentuali usa valori tipo 0.10 per 10%")]
    public float secondaryEffectValue = 0.10f;

    // Compatibilità con gli altri script
    public string id => GetSafeId();
    public string loreText => description;
    public string effectText => GetEffectsDescription();

    public string GetSafeId()
    {
        if (!string.IsNullOrWhiteSpace(itemId))
            return itemId.Trim();

        return name;
    }

    public string GetEffectsDescription()
    {
        string primary = FormatEffect(effectType, effectValue);

        if (!hasSecondaryEffect)
            return primary;

        string secondary = FormatEffect(secondaryEffectType, secondaryEffectValue);
        return $"{primary}\n{secondary}";
    }

    private string FormatEffect(CollectibleEffectType type, float value)
    {
        int percent = Mathf.RoundToInt(value * 100f);

        switch (type)
        {
            case CollectibleEffectType.MaxHealthPercent:
                return $"+{percent}% Max Health";

            case CollectibleEffectType.DamagePercent:
                return $"+{percent}% Damage";

            case CollectibleEffectType.StaminaPercent:
                return $"+{percent}% Max Stamina";

            case CollectibleEffectType.HealPowerPercent:
                return $"+{percent}% Heal Power";

            case CollectibleEffectType.DamageReductionPercent:
                return $"+{percent}% Damage Reduction";

            case CollectibleEffectType.ExtraHealCharge:
                return $"+{Mathf.RoundToInt(value)} Heal Charge";

            case CollectibleEffectType.DodgeWindowPercent:
                return $"+{percent}% Dodge Window";

            case CollectibleEffectType.StaminaRegenPercent:
                return $"+{percent}% Stamina Regen";

            default:
                return "Unknown Effect";
        }
    }
}
