using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CollectiblePopupUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject root;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text effectText;

    [Header("Timing")]
    [SerializeField] private float visibleDuration = 3f;

    private Coroutine hideCoroutine;

    private void Awake()
    {
        if (root != null)
            root.SetActive(false);
    }

    public void Show(CollectibleData data)
    {
        if (data == null || root == null)
            return;

        root.SetActive(true);

        if (iconImage != null)
            iconImage.sprite = data.icon;

        if (titleText != null)
            titleText.text = data.itemName;

        if (descriptionText != null)
            descriptionText.text = data.description;

        if (effectText != null)
            effectText.text = BuildEffectText(data);

        if (hideCoroutine != null)
            StopCoroutine(hideCoroutine);

        hideCoroutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(visibleDuration);

        if (root != null)
            root.SetActive(false);

        hideCoroutine = null;
    }

    private string BuildEffectText(CollectibleData data)
    {
        string primary = FormatEffect(data.effectType, data.effectValue);

        if (!data.hasSecondaryEffect)
            return primary;

        string secondary = FormatEffect(data.secondaryEffectType, data.secondaryEffectValue);
        return primary + "\n" + secondary;
    }

    private string FormatEffect(CollectibleEffectType type, float value)
    {
        switch (type)
        {
            case CollectibleEffectType.MaxHealthPercent:
                return $"+{value * 100f:0}% Vita massima";

            case CollectibleEffectType.DamagePercent:
                return $"+{value * 100f:0}% Danno";

            case CollectibleEffectType.StaminaPercent:
                return $"+{value * 100f:0}% Stamina massima";

            case CollectibleEffectType.HealPowerPercent:
                return $"+{value * 100f:0}% Potenza cure";

            case CollectibleEffectType.DamageReductionPercent:
                return $"-{value * 100f:0}% Danni subiti";

            case CollectibleEffectType.ExtraHealCharge:
                return $"+{Mathf.RoundToInt(value)} Carica cure";

            case CollectibleEffectType.DodgeWindowPercent:
                return $"+{value * 100f:0}% Finestra schivata";

            case CollectibleEffectType.StaminaRegenPercent:
                return $"+{value * 100f:0}% Regen stamina";
        }

        return string.Empty;
    }
}
