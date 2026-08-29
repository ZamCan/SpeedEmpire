using UnityEngine;
using System;
using Firebase.Database;

public class PlayerManager : MonoBehaviour
{
    [SerializeField] private PlayerData playerData;
    private bool isInitialized = false;

    public void Initialize()
    {
        Debug.Log("[PlayerManager] Initializing player data...");
        
        // Load player data from local storage or create new
        if (PlayerPrefs.HasKey("PlayerDataJSON"))
        {
            string json = PlayerPrefs.GetString("PlayerDataJSON");
            playerData = JsonUtility.FromJson<PlayerData>(json);
            Debug.Log("[PlayerManager] Loaded existing player data");
        }
        else
        {
            playerData = new PlayerData();
            playerData.Initialize();
            SavePlayerData();
            Debug.Log("[PlayerManager] Created new player data");
        }

        isInitialized = true;
    }

    public void SavePlayerData()
    {
        string json = JsonUtility.ToJson(playerData);
        PlayerPrefs.SetString("PlayerDataJSON", json);
        PlayerPrefs.Save();
        Debug.Log("[PlayerManager] Player data saved");
    }

    public PlayerData GetPlayerData() => playerData;

    public void AddCurrency(int amount)
    {
        playerData.coins += amount;
        SavePlayerData();
        Debug.Log($"[PlayerManager] Added {amount} coins. Total: {playerData.coins}");
    }

    public void AddGems(int amount)
    {
        playerData.gems += amount;
        SavePlayerData();
        Debug.Log($"[PlayerManager] Added {amount} gems. Total: {playerData.gems}");
    }

    public bool SpendCurrency(int amount)
    {
        if (playerData.coins >= amount)
        {
            playerData.coins -= amount;
            SavePlayerData();
            return true;
        }
        return false;
    }

    public bool SpendGems(int amount)
    {
        if (playerData.gems >= amount)
        {
            playerData.gems -= amount;
            SavePlayerData();
            return true;
        }
        return false;
    }

    public void UnlockCar(int carId)
    {
        if (!playerData.unlockedCars.Contains(carId))
        {
            playerData.unlockedCars.Add(carId);
            SavePlayerData();
            Debug.Log($"[PlayerManager] Car {carId} unlocked!");
        }
    }

    public bool IsCarUnlocked(int carId) => playerData.unlockedCars.Contains(carId);

    public void AddRaceWin()
    {
        playerData.totalRaces++;
        playerData.raceWins++;
        SavePlayerData();
    }

    public bool IsInitialized() => isInitialized;
}

[System.Serializable]
public class PlayerData
{
    public string playerID;
    public string playerName = "Player";
    public int level = 1;
    public int experience = 0;
    public int coins = 5000;
    public int gems = 100;
    public int totalRaces = 0;
    public int raceWins = 0;
    public int totalDistance = 0;
    public System.Collections.Generic.List<int> unlockedCars = new System.Collections.Generic.List<int>();
    public int selectedCar = 0;
    public long lastOfflineEarningTime = 0;
    public bool soundEnabled = true;
    public bool musicEnabled = true;

    public void Initialize()
    {
        playerID = System.Guid.NewGuid().ToString();
        lastOfflineEarningTime = System.DateTime.Now.Ticks;
        unlockedCars.Add(0); // Start with car 0
    }
}
