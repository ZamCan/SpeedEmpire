using UnityEngine;
using System;

public class PlayerManager : MonoBehaviour
{
    private const string PlayerDataKey = "PlayerDataJSON";
    private const string CorruptDataKey = "PlayerDataCorruptJSON";
    [SerializeField] private PlayerData playerData;
    private bool isInitialized = false;

    public void Initialize()
    {
        if (isInitialized) return;
        Debug.Log("[PlayerManager] Initializing player data...");
        
        if (PlayerPrefs.HasKey(PlayerDataKey))
        {
            string json = PlayerPrefs.GetString(PlayerDataKey);
            try
            {
                playerData = JsonUtility.FromJson<PlayerData>(json);
            }
            catch (ArgumentException error)
            {
                Debug.LogError("[PlayerManager] Could not read the saved profile: " + error.Message);
            }

            if (playerData == null)
            {
                if (!PlayerPrefs.HasKey(CorruptDataKey))
                    PlayerPrefs.SetString(CorruptDataKey, json);
                Debug.LogError("[PlayerManager] Invalid profile backed up; creating a new local profile.");
            }
        }
        if (playerData == null)
        {
            playerData = new PlayerData();
            playerData.Initialize();
            Debug.Log("[PlayerManager] Created new player data");
        }

        if (playerData.unlockedCars == null)
            playerData.unlockedCars = new System.Collections.Generic.List<int>();
        if (string.IsNullOrEmpty(playerData.playerID))
            playerData.playerID = System.Guid.NewGuid().ToString();
        if (!playerData.unlockedCars.Contains(0))
            playerData.unlockedCars.Add(0);

        if (playerData.engineLevels == null || playerData.engineLevels.Length != 5)
            Array.Resize(ref playerData.engineLevels, 5);
        for (int i = 0; i < playerData.engineLevels.Length; i++)
            playerData.engineLevels[i] = Math.Max(0, Math.Min(3, playerData.engineLevels[i]));
        if (playerData.selectedCar < 0 || playerData.selectedCar >= 5 || !IsCarUnlocked(playerData.selectedCar))
            playerData.selectedCar = 0;

        isInitialized = true;
        SavePlayerData();
    }

    public void SavePlayerData()
    {
        string json = JsonUtility.ToJson(playerData);
        PlayerPrefs.SetString(PlayerDataKey, json);
        PlayerPrefs.Save();
        Debug.Log("[PlayerManager] Player data saved");
    }

    public PlayerData GetPlayerData() => playerData;

    public void AddCurrency(int amount)
    {
        if (amount <= 0) return;
        playerData.coins = (int)Math.Min(int.MaxValue, (long)playerData.coins + amount);
        SavePlayerData();
        Debug.Log($"[PlayerManager] Added {amount} coins. Total: {playerData.coins}");
    }

    public void AddGems(int amount)
    {
        if (amount <= 0) return;
        playerData.gems = (int)Math.Min(int.MaxValue, (long)playerData.gems + amount);
        SavePlayerData();
        Debug.Log($"[PlayerManager] Added {amount} gems. Total: {playerData.gems}");
    }

    public bool SpendCurrency(int amount)
    {
        if (amount >= 0 && playerData.coins >= amount)
        {
            playerData.coins -= amount;
            SavePlayerData();
            return true;
        }
        return false;
    }

    public bool SpendGems(int amount)
    {
        if (amount >= 0 && playerData.gems >= amount)
        {
            playerData.gems -= amount;
            SavePlayerData();
            return true;
        }
        return false;
    }

    public bool TrySelectOrPurchaseCar(int carId, int price)
    {
        if (carId < 0 || price < 0) return false;
        if (!IsCarUnlocked(carId))
        {
            if (price == 0 || playerData.coins < price) return false;
            playerData.coins -= price;
            playerData.unlockedCars.Add(carId);
        }

        playerData.selectedCar = carId;
        SavePlayerData();
        return true;
    }

    public int EngineLevel(int carId) => carId >= 0 && carId < playerData.engineLevels.Length
        ? playerData.engineLevels[carId] : 0;

    public int EnginePrice(int carId) => 650 + 550 * EngineLevel(carId);

    public bool TryUpgradeEngine(int carId)
    {
        if (carId < 0 || carId >= 5 || !IsCarUnlocked(carId) || EngineLevel(carId) >= 3) return false;
        int cost = EnginePrice(carId);
        if (playerData.coins < cost) return false;
        playerData.coins -= cost;
        playerData.engineLevels[carId]++;
        SavePlayerData();
        return true;
    }

    public int ClaimOfflineEarnings(long nowUtcTicks, int coinsPerMinute, int maximumMinutes)
    {
        if (nowUtcTicks <= 0 || nowUtcTicks > DateTime.MaxValue.Ticks
            || coinsPerMinute < 0 || maximumMinutes < 0)
        {
            Debug.LogError("[PlayerManager] Invalid offline earnings parameters.");
            return 0;
        }

        long last = playerData.lastOfflineEarningTime;
        int reward = 0;
        if (playerData.offlineEarningUtc && last > 0 && last <= nowUtcTicks)
        {
            double elapsedMinutes = (nowUtcTicks - last) / (double)TimeSpan.TicksPerMinute;
            double earned = Math.Floor(Math.Min(elapsedMinutes, maximumMinutes) * coinsPerMinute);
            int before = Math.Max(0, playerData.coins);
            playerData.coins = (int)Math.Min(int.MaxValue, before + earned);
            reward = playerData.coins - before;
        }

        if (!playerData.offlineEarningUtc || last <= 0 || last > DateTime.MaxValue.Ticks)
            playerData.lastOfflineEarningTime = nowUtcTicks;
        else
            playerData.lastOfflineEarningTime = Math.Max(last, nowUtcTicks);
        playerData.offlineEarningUtc = true;
        SavePlayerData();
        return reward;
    }

    public void MarkOfflineStart(long nowUtcTicks)
    {
        if (nowUtcTicks <= 0 || nowUtcTicks > DateTime.MaxValue.Ticks)
        {
            Debug.LogError("[PlayerManager] Invalid offline start time.");
            return;
        }
        playerData.lastOfflineEarningTime = playerData.offlineEarningUtc
            && playerData.lastOfflineEarningTime <= DateTime.MaxValue.Ticks
            ? Math.Max(playerData.lastOfflineEarningTime, nowUtcTicks) : nowUtcTicks;
        playerData.offlineEarningUtc = true;
        SavePlayerData();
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

    public int RecordRaceWin(int reward) => RecordRaceFinish(reward, true);

    public int RecordRaceFinish(int reward, bool won)
    {
        if (reward < 0)
        {
            Debug.LogError("[PlayerManager] Race reward cannot be negative.");
            return 0;
        }
        int before = Math.Max(0, playerData.coins);
        playerData.coins = (int)Math.Min(int.MaxValue, (long)before + reward);
        if (playerData.totalRaces < int.MaxValue) playerData.totalRaces++;
        if (won && playerData.raceWins < int.MaxValue) playerData.raceWins++;
        SavePlayerData();
        return playerData.coins - before;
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
    public int[] engineLevels = new int[5];
    public long lastOfflineEarningTime = 0;
    public bool offlineEarningUtc = false;
    public bool soundEnabled = true;
    public bool musicEnabled = true;

    public void Initialize()
    {
        playerID = System.Guid.NewGuid().ToString();
        lastOfflineEarningTime = System.DateTime.UtcNow.Ticks;
        offlineEarningUtc = true;
        unlockedCars.Add(0); // Start with car 0
    }
}
