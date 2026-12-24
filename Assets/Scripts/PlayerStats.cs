using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using StarterAssets;
using System.Collections;

public enum HitResult { Ignored, Dodged, Blocked, Damaged }

public class PlayerStats : MonoBehaviour
{
  [Header("Salute")]
  public float maxHealth = 100f;
  public float currentHealth;
  public Slider healthBar;

  [Header("Stamina")]
  public float maxStamina = 100f;
  public float currentStamina;
  public Slider staminaBar;

  [Header("Cura")]
  [SerializeField] private float baseHealAmount = 40f;
  [SerializeField] private int baseHealCharges = 3;
  [SerializeField] private TMP_Text healChargesText;

  [Header("Death")]
[SerializeField] private DeathScreenUI deathScreenUI;

  [Header("Rigenerazione Stamina")]
  public float staminaRegenRate = 15f;
  public float staminaRegenDelay = 1.5f;

  [Header("Impostazioni UI")]
  public float uiPixelsPerPoint = 4f;

  private float regenTimer;
  private Animator animator;
  private PlayerAttack playerAttack;
  private PlayerRoll playerRoll;

  private float baseMaxHealth;
  private float baseMaxStamina;
  private float baseStaminaRegenRate;

  private float damageMultiplier = 1f;
  private float damageReductionPercent = 0f;
  private float healPowerMultiplier = 1f;
  private int extraHealCharges = 0;
  private float dodgeWindowMultiplier = 1f;

  private int maxHealCharges;
  private int currentHealCharges;

  public int CurrentHealCharges => currentHealCharges;
  public int MaxHealCharges => maxHealCharges;

  private GameObject lastDamageSource;

  private bool isDead;
  [SerializeField] private float respawnDelay = 1.5f;

  private void Awake()
  {
    baseMaxHealth = maxHealth;
    baseMaxStamina = maxStamina;
    baseStaminaRegenRate = staminaRegenRate;
    maxHealCharges = baseHealCharges;
  }

  private void Start()
  {
    animator = GetComponent<Animator>();
    playerAttack = GetComponent<PlayerAttack>();
    playerRoll = GetComponent<PlayerRoll>();

    SubscribeToInventory();
    RecalculateStatsFromCollectibles(true);

    currentHealth = maxHealth;
    currentStamina = maxStamina;
    RefillHeals();

    UpdateUI();
  }

  private void OnDestroy()
  {
    if (CollectiblesInventory.Instance != null)
      CollectiblesInventory.Instance.OnCollectibleAdded -= HandleCollectibleAdded;
  }

  private void Update()
  {
    HandleStaminaRegen();

    if (Time.timeScale > 0f)
      HandleHealInput();
  }

  private void HandleStaminaRegen()
  {
    if (currentStamina < maxStamina)
    {
      if (regenTimer > 0f)
      {
        regenTimer -= Time.deltaTime;
      }
      else
      {
        currentStamina += staminaRegenRate * Time.deltaTime;
        currentStamina = Mathf.Min(currentStamina, maxStamina);
        UpdateUI();
      }
    }
  }

  private void HandleHealInput()
  {
    bool keyboard = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;

    bool gamepad =
      Gamepad.current != null &&
      (
       Gamepad.current.buttonNorth.wasPressedThisFrame ||
       Gamepad.current.dpad.up.wasPressedThisFrame
      );

    if (keyboard || gamepad)
      TryUseHeal();
  }

  public bool TryUseHeal()
  {
    if (currentHealCharges <= 0)
      return false;

    if (currentHealth >= maxHealth)
      return false;

    if (playerRoll != null && playerRoll.IsRolling)
      return false;

    if (playerAttack != null && playerAttack.IsAttacking)
      return false;

    if (animator != null && animator.GetBool("Blocking"))
      return false;

    float healAmount = baseHealAmount * healPowerMultiplier;

    currentHealth += healAmount;
    currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

    currentHealCharges--;
    UpdateUI();

    Debug.Log($"Cura usata: +{healAmount} HP | Cariche rimaste: {currentHealCharges}/{maxHealCharges}");
    return true;
  }

  public void RefillHeals()
  {
    currentHealCharges = maxHealCharges;
    UpdateUI();
  }

  private void SubscribeToInventory()
  {
    if (CollectiblesInventory.Instance == null)
      return;

    CollectiblesInventory.Instance.OnCollectibleAdded -= HandleCollectibleAdded;
    CollectiblesInventory.Instance.OnCollectibleAdded += HandleCollectibleAdded;
  }

  private void HandleCollectibleAdded(CollectibleData data)
  {
    RecalculateStatsFromCollectibles(false);
  }

  private void RecalculateStatsFromCollectibles(bool fillToFull)
  {
    float previousMaxHealth = maxHealth > 0f ? maxHealth : baseMaxHealth;
    float previousMaxStamina = maxStamina > 0f ? maxStamina : baseMaxStamina;
    int previousMaxHealCharges = maxHealCharges > 0 ? maxHealCharges : baseHealCharges;
    int previousCurrentHealCharges = currentHealCharges;

    float healthRatio = fillToFull ? 1f : (previousMaxHealth > 0f ? currentHealth / previousMaxHealth : 1f);
    float staminaRatio = fillToFull ? 1f : (previousMaxStamina > 0f ? currentStamina / previousMaxStamina : 1f);

    float healthBonus = 0f;
    float staminaBonus = 0f;
    float damageBonus = 0f;
    float damageReductionBonus = 0f;
    float staminaRegenBonus = 0f;
    float healBonus = 0f;
    int extraCharges = 0;
    float dodgeBonus = 0f;

    if (CollectiblesInventory.Instance != null)
    {
      foreach (var item in CollectiblesInventory.Instance.CollectedItems)
      {
        if (item == null)
          continue;

        AccumulateEffect(
            item.effectType,
            item.effectValue,
            ref healthBonus,
            ref staminaBonus,
            ref damageBonus,
            ref damageReductionBonus,
            ref staminaRegenBonus,
            ref healBonus,
            ref extraCharges,
            ref dodgeBonus
            );

        if (item.hasSecondaryEffect)
        {
          AccumulateEffect(
              item.secondaryEffectType,
              item.secondaryEffectValue,
              ref healthBonus,
              ref staminaBonus,
              ref damageBonus,
              ref damageReductionBonus,
              ref staminaRegenBonus,
              ref healBonus,
              ref extraCharges,
              ref dodgeBonus
              );
        }
      }
    }

    maxHealth = baseMaxHealth * (1f + healthBonus);
    maxStamina = baseMaxStamina * (1f + staminaBonus);
    staminaRegenRate = baseStaminaRegenRate * (1f + staminaRegenBonus);

    damageMultiplier = 1f + damageBonus;
    damageReductionPercent = Mathf.Clamp(damageReductionBonus, 0f, 0.9f);
    healPowerMultiplier = 1f + healBonus;
    extraHealCharges = extraCharges;
    dodgeWindowMultiplier = 1f + dodgeBonus;

    maxHealCharges = Mathf.Max(0, baseHealCharges + extraHealCharges);

    currentHealth = fillToFull
      ? maxHealth
      : Mathf.Clamp(maxHealth * healthRatio, 0f, maxHealth);

    currentStamina = fillToFull
      ? maxStamina
      : Mathf.Clamp(maxStamina * staminaRatio, 0f, maxStamina);

    if (fillToFull)
    {
      currentHealCharges = maxHealCharges;
    }
    else
    {
      int gainedCharges = Mathf.Max(0, maxHealCharges - previousMaxHealCharges);
      currentHealCharges = Mathf.Clamp(previousCurrentHealCharges + gainedCharges, 0, maxHealCharges);
    }

    if (healthBar != null)
      healthBar.maxValue = maxHealth;

    if (staminaBar != null)
      staminaBar.maxValue = maxStamina;

    ResizeBarsUI();
    UpdateUI();
  }

  private void AccumulateEffect(
      CollectibleEffectType type,
      float value,
      ref float healthBonus,
      ref float staminaBonus,
      ref float damageBonus,
      ref float damageReductionBonus,
      ref float staminaRegenBonus,
      ref float healBonus,
      ref int extraCharges,
      ref float dodgeBonus)
  {
    switch (type)
    {
      case CollectibleEffectType.MaxHealthPercent:
        healthBonus += value;
        break;

      case CollectibleEffectType.DamagePercent:
        damageBonus += value;
        break;

      case CollectibleEffectType.StaminaPercent:
        staminaBonus += value;
        break;

      case CollectibleEffectType.HealPowerPercent:
        healBonus += value;
        break;

      case CollectibleEffectType.DamageReductionPercent:
        damageReductionBonus += value;
        break;

      case CollectibleEffectType.ExtraHealCharge:
        extraCharges += Mathf.RoundToInt(value);
        break;

      case CollectibleEffectType.DodgeWindowPercent:
        dodgeBonus += value;
        break;

      case CollectibleEffectType.StaminaRegenPercent:
        staminaRegenBonus += value;
        break;
    }
  }

// Only the body counts as a hit: the shield and sword are child colliders of the player.
  public static PlayerStats FromBody(Collider other) => other.GetComponent<PlayerStats>();

  // One hit per area attack, however many colliders overlap.
  public static HitResult HitArea(Collider[] overlaps, float damage, Vector3 hitOrigin, GameObject source)
  {
    foreach (Collider other in overlaps)
    {
      PlayerStats player = FromBody(other);
      if (player == null) continue;

      return player.ReceiveHit(damage, hitOrigin, source);
    }
    return HitResult.Ignored;
  }

  // The one rule for every enemy attack: dodge, then block, then damage.
  public HitResult ReceiveHit(float damage, Vector3 hitOrigin, GameObject source)
  {
    if (isDead)
      return HitResult.Ignored;

    if (playerRoll != null && playerRoll.IFramesActive)
      return HitResult.Dodged;

    if (animator != null && animator.GetBool("Blocking") &&
        Vector3.Angle(transform.forward, hitOrigin - transform.position) < 90f)
    {
      animator.SetTrigger("HitBlock");
      return HitResult.Blocked;
    }

    if (AudioManager.Instance != null)
      AudioManager.Instance.PlaySFX(AudioManager.Instance.getHitClip);

    TakeDamage(damage, source);
    return HitResult.Damaged;
  }

public void TakeDamage(float damage)
{
    TakeDamage(damage, null);
}

public void TakeDamage(float damage, GameObject damageSource)
{
    lastDamageSource = damageSource;

    float finalDamage = damage * (1f - damageReductionPercent);

    currentHealth -= finalDamage;
    currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);

    UpdateUI();

    if (currentHealth <= 0f)
        Die();
}

  public bool ConsumeStamina(float amount)
  {
    if (currentStamina >= amount)
    {
      currentStamina -= amount;
      regenTimer = staminaRegenDelay;
      UpdateUI();
      return true;
    }

    Debug.Log("Stamina esaurita!");
    return false;
  }

  public int GetModifiedDamage(int baseDamage)
  {
    return Mathf.Max(1, Mathf.RoundToInt(baseDamage * damageMultiplier));
  }

  public float GetHealPowerMultiplier()
  {
    return healPowerMultiplier;
  }

  public int GetExtraHealCharges()
  {
    return extraHealCharges;
  }

  public float GetDodgeWindowMultiplier()
  {
    return dodgeWindowMultiplier;
  }

  private void UpdateUI()
  {
    if (healthBar != null)
      healthBar.value = currentHealth;

    if (staminaBar != null)
      staminaBar.value = currentStamina;

    if (healChargesText != null)
      healChargesText.text = currentHealCharges.ToString();
  }

  public void RestoreFull()
  {
    currentHealth = maxHealth;
    currentStamina = maxStamina;
    RefillHeals();
    UpdateUI();
  }

private void Die()
{
    if (isDead)
        return;

    isDead = true;

    PrologueBossTransition scriptedTransition = null;

    if (lastDamageSource != null)
        scriptedTransition = lastDamageSource.GetComponentInParent<PrologueBossTransition>();

    if (scriptedTransition != null && scriptedTransition.TryHandlePlayerDeath(this))
        return;

    Debug.Log("Il Player è Morto!");

    if (deathScreenUI != null)
    {
        deathScreenUI.Show(RespawnFromDeathScreen);
        return;
    }

    StartCoroutine(RespawnRoutine());
}
private void RespawnFromDeathScreen()
{
    StartCoroutine(RespawnRoutine());
}

private IEnumerator RespawnRoutine()
{
    yield return null;

    LockOnSystem lockOn = GetComponent<LockOnSystem>();
    if (lockOn != null)
        lockOn.ForceReset();

    if (CheckpointManager.Instance != null)
        CheckpointManager.Instance.RespawnPlayer(this);

    isDead = false;
}

  private void ResizeBarsUI()
  {
    if (healthBar != null)
    {
      RectTransform hpRect = healthBar.GetComponent<RectTransform>();
      hpRect.sizeDelta = new Vector2(maxHealth * uiPixelsPerPoint, hpRect.sizeDelta.y);
    }

    if (staminaBar != null)
    {
      RectTransform staminaRect = staminaBar.GetComponent<RectTransform>();
      staminaRect.sizeDelta = new Vector2(maxStamina * uiPixelsPerPoint, staminaRect.sizeDelta.y);
    }
  }
}
