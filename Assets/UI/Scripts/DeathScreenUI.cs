using System;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

public class DeathScreenUI : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private Button respawnButton;
    [SerializeField] private StarterAssetsInputs starterAssetsInputs;

    private Action onRespawn;

    private void Start()
    {
        if (root == null)
            root = gameObject;

        root.SetActive(false);

        if (respawnButton != null)
        {
            respawnButton.onClick.RemoveAllListeners();
            respawnButton.onClick.AddListener(HandleRespawn);
        }
    }

    public void Show(Action respawnCallback)
    {
        onRespawn = respawnCallback;

        root.SetActive(true);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetLookInputEnabled(false);
    }

    private void HandleRespawn()
    {
        root.SetActive(false);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetLookInputEnabled(true);

        onRespawn?.Invoke();
    }

    private void SetLookInputEnabled(bool enabled)
    {
        if (starterAssetsInputs == null)
            return;

        starterAssetsInputs.look = Vector2.zero;
        starterAssetsInputs.cursorInputForLook = enabled;
    }
}
