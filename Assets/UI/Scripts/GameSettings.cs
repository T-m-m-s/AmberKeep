using UnityEngine;

public static class GameSettings
{
    private const string MasterVolumeKey = "MasterVolume";
    private const string LookSensitivityKey = "LookSensitivity";

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolumeKey, v);
            AudioListener.volume = v;
        }
    }

    public static float LookSensitivity
    {
        get => PlayerPrefs.GetFloat(LookSensitivityKey, 1f);
        set
        {
            float v = Mathf.Clamp(value, 0.1f, 3f);
            PlayerPrefs.SetFloat(LookSensitivityKey, v);
        }
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
    }

    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
