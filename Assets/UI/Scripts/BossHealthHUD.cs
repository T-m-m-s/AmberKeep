using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

public class BossHealthHUD : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text bossNameText;

    private EnemyHealth bossHealth;

    // RIMOSSO IL METODO START()!
    // Non vogliamo più che si auto-spenga qui, ci pensa il BossRoomTrigger nell'Awake.

    private void OnDestroy()
    {
        UnbindCurrentBoss();
    }

    public void SetBoss(EnemyHealth newBossHealth, string bossName)
    {
        UnbindCurrentBoss();

        bossHealth = newBossHealth;

        if (bossHealth == null)
        {
            if (root != null)
                root.SetActive(false);
            return;
        }

        if (bossNameText != null)
            bossNameText.text = bossName;

        if (healthSlider != null)
        {
            healthSlider.maxValue = bossHealth.maxHealth;
            healthSlider.value = bossHealth.currentHealth;
        }

        bossHealth.OnHealthChanged.AddListener(UpdateHealthUI);
        bossHealth.OnDeath.AddListener(HideBar);

        // RIMOSSO: root.SetActive(true);
        // La barra si riempie in background, ma resta invisibile finché non attraversi la nebbia del boss!
    }

    private void UnbindCurrentBoss()
    {
        if (bossHealth == null)
            return;

        bossHealth.OnHealthChanged.RemoveListener(UpdateHealthUI);
        bossHealth.OnDeath.RemoveListener(HideBar);
        bossHealth = null;
    }

    private void UpdateHealthUI(int currentHealth, int maxHealth)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }
    }

    private void HideBar()
    {
        // Questo lo lasciamo: è giusto che quando sconfiggi il boss la barra scompaia
        if (root != null)
            root.SetActive(false);
    }
}