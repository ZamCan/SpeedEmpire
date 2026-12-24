using UnityEngine;
using System;
using System.Threading.Tasks;

public class FirebaseManager : MonoBehaviour
{
    public event Action OnInitialized;

    public void Initialize()
    {
        Debug.LogWarning("[FirebaseManager] Cloud sync is disabled; player progress is stored locally.");
        OnInitialized?.Invoke();
    }

    public void SavePlayerData(PlayerData playerData)
    {
        if (playerData == null) return;
        PlayerPrefs.SetString("PlayerDataJSON", JsonUtility.ToJson(playerData));
        PlayerPrefs.Save();
    }

    public Task<PlayerData> GetPlayerData(string playerID)
    {
        if (!PlayerPrefs.HasKey("PlayerDataJSON")) return Task.FromResult<PlayerData>(null);
        return Task.FromResult(JsonUtility.FromJson<PlayerData>(PlayerPrefs.GetString("PlayerDataJSON")));
    }

    public void SaveRaceResult(string playerID, RaceData raceData)
    {
        Debug.Log("[FirebaseManager] Race results remain on this device until cloud sync is configured.");
    }

    public bool IsInitialized() => false;
}
