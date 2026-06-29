using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveSystem
{
    private const string HasSaveKey = "HasSave";
    private const string SavedSceneKey = "SavedScene";
    private const string SavePosXKey = "SavePosX";
    private const string SavePosYKey = "SavePosY";
    private const string SavePosZKey = "SavePosZ";
    private const string SaveRotYKey = "SaveRotY";
    private const string CollectiblesKey = "CollectedCollectibles";
    private const string ActivatedLeversKey = "ActivatedLevers";

    private static bool pendingLoad;

    public static bool HasSave()
    {
        return PlayerPrefs.GetInt(HasSaveKey, 0) == 1;
    }

    public static void RequestLoad()
    {
        pendingLoad = true;
    }

    public static bool ShouldApplyLoad(string currentSceneName)
    {
        return pendingLoad && HasSave() && GetSavedScene() == currentSceneName;
    }

    public static void FinishLoad()
    {
        pendingLoad = false;
    }

    public static void SaveLeverActivated(string sceneName, string leverId)
{
    if (string.IsNullOrWhiteSpace(sceneName) || string.IsNullOrWhiteSpace(leverId))
        return;

    HashSet<string> entries = GetSavedLeverEntries();
    string entry = $"{sceneName}:{leverId}";

    if (entries.Add(entry))
    {
        PlayerPrefs.SetString(ActivatedLeversKey, string.Join("|", entries));
        PlayerPrefs.Save();
    }
}

public static bool IsLeverActivated(string sceneName, string leverId)
{
    if (string.IsNullOrWhiteSpace(sceneName) || string.IsNullOrWhiteSpace(leverId))
        return false;

    return GetSavedLeverEntries().Contains($"{sceneName}:{leverId}");
}

private static HashSet<string> GetSavedLeverEntries()
{
    string raw = PlayerPrefs.GetString(ActivatedLeversKey, string.Empty);
    HashSet<string> result = new();

    if (string.IsNullOrWhiteSpace(raw))
        return result;

    string[] parts = raw.Split('|');
    foreach (string part in parts)
    {
        if (!string.IsNullOrWhiteSpace(part))
            result.Add(part);
    }

    return result;
}

    public static void SaveGame()
    {
        PlayerPrefs.SetInt(HasSaveKey, 1);
        PlayerPrefs.SetString(SavedSceneKey, SceneManager.GetActiveScene().name);

        Vector3 pos = Vector3.zero;
        Quaternion rot = Quaternion.identity;

        if (CheckpointManager.Instance != null)
        {
            pos = CheckpointManager.Instance.GetRespawnPosition();
            rot = CheckpointManager.Instance.GetRespawnRotation();
        }
        else
        {
            PlayerStats player = Object.FindFirstObjectByType<PlayerStats>();
            if (player != null)
            {
                pos = player.transform.position;
                rot = player.transform.rotation;
            }
        }

        PlayerPrefs.SetFloat(SavePosXKey, pos.x);
        PlayerPrefs.SetFloat(SavePosYKey, pos.y);
        PlayerPrefs.SetFloat(SavePosZKey, pos.z);
        PlayerPrefs.SetFloat(SaveRotYKey, rot.eulerAngles.y);

        SaveCollectibles();
        PlayerPrefs.Save();
    }

    private static void SaveCollectibles()
    {
        if (CollectiblesInventory.Instance == null)
        {
            PlayerPrefs.DeleteKey(CollectiblesKey);
            return;
        }

        string data = string.Join("|", CollectiblesInventory.Instance.GetCollectedIds());
        PlayerPrefs.SetString(CollectiblesKey, data);
    }

    public static string GetSavedScene()
    {
        return PlayerPrefs.GetString(SavedSceneKey, string.Empty);
    }

    public static Vector3 GetSavedPosition()
    {
        return new Vector3(
            PlayerPrefs.GetFloat(SavePosXKey, 0f),
            PlayerPrefs.GetFloat(SavePosYKey, 0f),
            PlayerPrefs.GetFloat(SavePosZKey, 0f)
        );
    }

    public static Quaternion GetSavedRotation()
    {
        return Quaternion.Euler(0f, PlayerPrefs.GetFloat(SaveRotYKey, 0f), 0f);
    }

    public static List<string> GetSavedCollectibleIds()
    {
        string raw = PlayerPrefs.GetString(CollectiblesKey, string.Empty);

        if (string.IsNullOrWhiteSpace(raw))
            return new List<string>();

        return raw
            .Split('|')
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();
    }

    public static void ClearSave()
    {
        pendingLoad = false;

        PlayerPrefs.DeleteKey(HasSaveKey);
        PlayerPrefs.DeleteKey(SavedSceneKey);
        PlayerPrefs.DeleteKey(SavePosXKey);
        PlayerPrefs.DeleteKey(SavePosYKey);
        PlayerPrefs.DeleteKey(SavePosZKey);
        PlayerPrefs.DeleteKey(SaveRotYKey);
        PlayerPrefs.DeleteKey(CollectiblesKey);
        PlayerPrefs.DeleteKey(ActivatedLeversKey);
        PlayerPrefs.Save();
    }
}
