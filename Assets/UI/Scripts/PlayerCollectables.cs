using System.Collections.Generic;
using UnityEngine;

public class PlayerCollectibles : MonoBehaviour
{
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private CollectiblePopupUI popupUI;

    private readonly HashSet<string> collectedIds = new();

    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();
    }

    public bool Collect(CollectibleData data)
    {
        if (data == null || playerStats == null)
            return false;

        string id = data.GetSafeId();

        if (collectedIds.Contains(id))
            return false;

        collectedIds.Add(id);

        ApplyEffect(data.effectType, data.effectValue);

        if (data.hasSecondaryEffect)
            ApplyEffect(data.secondaryEffectType, data.secondaryEffectValue);

        if (popupUI != null)
            popupUI.Show(data);

        return true;
    }

    public bool HasCollected(string itemId)
    {
        return collectedIds.Contains(itemId);
    }

    private void ApplyEffect(CollectibleEffectType type, float value)
    {
        switch (type)
        {
            case CollectibleEffectType.MaxHealthPercent:
                playerStats.AddMaxHealthPercent(value);
                break;

            case CollectibleEffectType.DamagePercent:
                playerStats.AddDamagePercent(value);
                break;

            case CollectibleEffectType.StaminaPercent:
                playerStats.AddStaminaPercent(value);
                break;

            case CollectibleEffectType.HealPowerPercent:
                playerStats.AddHealPowerPercent(value);
                break;

            case CollectibleEffectType.DamageReductionPercent:
                playerStats.AddDamageReductionPercent(value);
                break;

            case CollectibleEffectType.ExtraHealCharge:
                playerStats.AddExtraHealCharge(Mathf.RoundToInt(value));
                break;

            case CollectibleEffectType.DodgeWindowPercent:
                playerStats.AddDodgeWindowPercent(value);
                break;

            case CollectibleEffectType.StaminaRegenPercent:
                playerStats.AddStaminaRegenPercent(value);
                break;
        }
    }
}
