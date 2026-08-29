using UnityEngine;
using System;
using System.IO;

[System.Serializable]
public class GameSaveData
{
    public PlayerData playerData;
    public long saveTimestamp;
    public int gameVersion = 1;
}

public class SaveSystem : MonoBehaviour
{
    private static string savePath;
    private const string SAVE_FILE_NAME = "speedempire_save.json";
    private const string BACKUP_FILE_NAME = "speedempire_save_backup.json";

    private PlayerManager playerManager;
    private bool autoSaveEnabled = true;
    private float autoSaveInterval = 300f; // 5 minutes
    private float timeSinceLastSave = 0f;

    public event Action OnGameSaved;

    private void Awake()
    {
        savePath = Application.persistentDataPath;
        Debug.Log($"[SaveSystem] Save path: {savePath}");
    }

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
    }

    private void Update()
    {
        if (!autoSaveEnabled) return;

        timeSinceLastSave += Time.deltaTime;
        if (timeSinceLastSave >= autoSaveInterval)
        {
            SaveGame();
            timeSinceLastSave = 0f;
        }
    }

    public void SaveGame()
    {
        try
        {
            GameSaveData saveData = new GameSaveData
            {
                playerData = playerManager.GetPlayerData(),
                saveTimestamp = DateTime.Now.Ticks,
                gameVersion = 1
            };

            string json = JsonUtility.ToJson(saveData, true);
            string fullPath = Path.Combine(savePath, SAVE_FILE_NAME);

            // Create backup before saving
            if (File.Exists(fullPath))
            {
                File.Copy(fullPath, Path.Combine(savePath, BACKUP_FILE_NAME), true);
            }

            File.WriteAllText(fullPath, json);
            Debug.Log("[SaveSystem] Game saved successfully!");
            OnGameSaved?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to save game: {e.Message}");
        }
    }

    public GameSaveData LoadGame()
    {
        try
        {
            string fullPath = Path.Combine(savePath, SAVE_FILE_NAME);

            if (!File.Exists(fullPath))
            {
                Debug.LogWarning("[SaveSystem] Save file not found");
                return null;
            }

            string json = File.ReadAllText(fullPath);
            GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);
            Debug.Log("[SaveSystem] Game loaded successfully!");
            return saveData;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to load game: {e.Message}");
            return null;
        }
    }

    public bool SaveGameExists()
    {
        return File.Exists(Path.Combine(savePath, SAVE_FILE_NAME));
    }

    public void DeleteSave()
    {
        try
        {
            string fullPath = Path.Combine(savePath, SAVE_FILE_NAME);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                Debug.Log("[SaveSystem] Save deleted");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to delete save: {e.Message}");
        }
    }

    public void RestoreBackup()
    {
        try
        {
            string backupPath = Path.Combine(savePath, BACKUP_FILE_NAME);
            string savePath_local = Path.Combine(savePath, SAVE_FILE_NAME);

            if (File.Exists(backupPath))
            {
                File.Copy(backupPath, savePath_local, true);
                Debug.Log("[SaveSystem] Backup restored");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] Failed to restore backup: {e.Message}");
        }
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveGame();
        }
    }

    public void SetAutoSave(bool enabled) => autoSaveEnabled = enabled;
}
