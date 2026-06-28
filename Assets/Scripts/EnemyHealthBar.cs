using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace StarterAssets
{
    public class EnemyHealthBar : MonoBehaviour
    {
        [Header("Riferimenti UI (Assegnerai dopo)")]
        [SerializeField] private GameObject uiCanvasObject;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private float visibleDuration = 3f;

        private Transform _mainCameraTransform;
        private bool _isLockedOn = false;
        private Coroutine _hideCoroutine;
        private EnemyHealth _enemyHealth;

        void Start()
        {
            if (Camera.main != null) _mainCameraTransform = Camera.main.transform;

            _enemyHealth = GetComponent<EnemyHealth>();
            if (_enemyHealth != null)
            {
                _enemyHealth.OnHealthChanged.AddListener(UpdateHealthUI);
                
                if (healthSlider != null)
                {
                    healthSlider.maxValue = _enemyHealth.maxHealth;
                    healthSlider.value = _enemyHealth.currentHealth;
                }
            }

            if (uiCanvasObject != null) uiCanvasObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (uiCanvasObject != null && uiCanvasObject.activeSelf && _mainCameraTransform != null)
            {
                uiCanvasObject.transform.LookAt(uiCanvasObject.transform.position + _mainCameraTransform.forward);
            }
        }

        public void UpdateHealthUI(int currentHealth, int maxHealth)
        {
            if (healthSlider != null)
            {
                healthSlider.maxValue = maxHealth;
                healthSlider.value = currentHealth;
            }

            ShowCanvasTemporarily();
        }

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