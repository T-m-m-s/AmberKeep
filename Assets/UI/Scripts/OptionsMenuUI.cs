using UnityEngine;
using UnityEngine.UI;

public class OptionsMenuUI : MonoBehaviour
{
    [SerializeField] private Slider masterAudioSlider;
    [SerializeField] private Slider sensitivitySlider;

    private void Start()
    {
        GameSettings.Apply();

        if (masterAudioSlider != null)
        {
            masterAudioSlider.minValue = 0f;
            masterAudioSlider.maxValue = 1f;
            masterAudioSlider.value = GameSettings.MasterVolume;
            masterAudioSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = 0.1f;
            sensitivitySlider.maxValue = 3f;
            sensitivitySlider.value = GameSettings.LookSensitivity;
            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }
    }

    private void OnMasterVolumeChanged(float value)
    {
        GameSettings.MasterVolume = value;
        GameSettings.Save();
    }

    private void OnSensitivityChanged(float value)
    {
        GameSettings.LookSensitivity = value;
        GameSettings.Save();
    }
}
