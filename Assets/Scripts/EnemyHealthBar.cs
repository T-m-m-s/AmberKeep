using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace StarterAssets
{
    public class EnemyHealthBar : MonoBehaviour
    {
        [Header("Riferimenti UI (Assegnerai dopo)")]
        [SerializeField] private GameObject uiCanvasObject; // L'intero Canvas figlio
        [SerializeField] private Slider healthSlider;        // Lo Slider della barra
        [SerializeField] private float visibleDuration = 3f; // Durata visibilità dopo un colpo

        private Transform _mainCameraTransform;
        private bool _isLockedOn = false;
        private Coroutine _hideCoroutine;
        private EnemyHealth _enemyHealth;

        void Start()
        {
            if (Camera.main != null) _mainCameraTransform = Camera.main.transform;

            // Ci iscriviamo automaticamente all'evento di EnemyHealth
            _enemyHealth = GetComponent<EnemyHealth>();
            if (_enemyHealth != null)
            {
                _enemyHealth.OnHealthChanged.AddListener(UpdateHealthUI);
                
                // Inizializziamo lo Slider con i valori reali del nemico prima di spegnere il Canvas
                if (healthSlider != null)
                {
                    healthSlider.maxValue = _enemyHealth.maxHealth;
                    healthSlider.value = _enemyHealth.currentHealth;
                }
            }

            // Forza la barra a partire spenta di default
            if (uiCanvasObject != null) uiCanvasObject.SetActive(false);
        }

        void LateUpdate()
        {
            // Effetto Billboard: orienta il Canvas ortogonalmente alla telecamera
            if (uiCanvasObject != null && uiCanvasObject.activeSelf && _mainCameraTransform != null)
            {
                uiCanvasObject.transform.LookAt(uiCanvasObject.transform.position + _mainCameraTransform.forward);
            }
        }

        // Chiamato automaticamente dall'evento OnHealthChanged
        public void UpdateHealthUI(int currentHealth, int maxHealth)
        {
            if (healthSlider != null)
            {
                healthSlider.maxValue = maxHealth;
                healthSlider.value = currentHealth;
            }

            ShowCanvasTemporarily();
        }

        // Intercettato dal LockOnSystem modificato nello step precedente
        public void SetLockOnState(bool isLocked)
        {
            _isLockedOn = isLocked;
            
            if (uiCanvasObject == null) return;

            if (_isLockedOn)
            {
                if (_hideCoroutine != null) StopCoroutine(_hideCoroutine);
                uiCanvasObject.SetActive(true);
            }
            else
            {
                // Se togliamo il lock, attiviamo il timer per nasconderla (stile Soulslike)
                ShowCanvasTemporarily();
            }
        }

        private void ShowCanvasTemporarily()
        {
            if (uiCanvasObject == null) return;

            uiCanvasObject.SetActive(true);

            if (!_isLockedOn)
            {
                if (_hideCoroutine != null) StopCoroutine(_hideCoroutine);
                _hideCoroutine = StartCoroutine(HideAfterDelay());
            }
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(visibleDuration);
            if (!_isLockedOn)
            {
                uiCanvasObject.SetActive(false);
            }
        }
    }
}