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

[CreateAssetMenu(fileName = "CollectibleData", menuName = "AmberKeep/Collectible Data")]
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

    public string GetSafeId()
    {
        if (!string.IsNullOrWhiteSpace(itemId))
            return itemId.Trim();

        return name;
    }
}
