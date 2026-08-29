using UnityEngine;
using System;
using System.Collections.Generic;

[System.Serializable]
public class CarUpgrade
{
    public int upgradeId;
    public string upgradeName;
    public int currentLevel;
    public int maxLevel = 10;
    public int baseCost = 1000;
    public float costMultiplier = 1.2f;
    public string stat; // "speed", "acceleration", "handling", "nitro"
    public float statIncrease = 5f;
}

public class UpgradeManager : MonoBehaviour
{
    private Dictionary<int, Dictionary<int, CarUpgrade>> carUpgrades = new Dictionary<int, Dictionary<int, CarUpgrade>>();
    private PlayerManager playerManager;

    public event Action<int, int> OnUpgradeComplete; // carId, upgradeId

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
        InitializeUpgrades();
    }

    private void InitializeUpgrades()
    {
        // Create upgrade templates for each car
        for (int carId = 0; carId < 20; carId++)
        {
            carUpgrades[carId] = new Dictionary<int, CarUpgrade>();
            
            // Create 4 upgrade tracks per car
            CarUpgrade speedUpgrade = new CarUpgrade 
            { 
                upgradeId = 0, 
                upgradeName = "Speed Boost", 
                stat = "speed" 
            };
            CarUpgrade accelUpgrade = new CarUpgrade 
            { 
                upgradeId = 1, 
                upgradeName = "Acceleration", 
                stat = "acceleration" 
            };
            CarUpgrade handlingUpgrade = new CarUpgrade 
            { 
                upgradeId = 2, 
                upgradeName = "Handling", 
                stat = "handling" 
            };
            CarUpgrade nitroUpgrade = new CarUpgrade 
            { 
                upgradeId = 3, 
                upgradeName = "Nitro Capacity", 
                stat = "nitro" 
            };

            carUpgrades[carId][0] = speedUpgrade;
            carUpgrades[carId][1] = accelUpgrade;
            carUpgrades[carId][2] = handlingUpgrade;
            carUpgrades[carId][3] = nitroUpgrade;
        }

        Debug.Log("[UpgradeManager] Upgrades initialized");
    }

    public bool UpgradeCar(int carId, int upgradeId)
    {
        if (!carUpgrades.ContainsKey(carId) || !carUpgrades[carId].ContainsKey(upgradeId))
        {
            Debug.LogError($"[UpgradeManager] Invalid car or upgrade ID");
            return false;
        }

        CarUpgrade upgrade = carUpgrades[carId][upgradeId];

        if (upgrade.currentLevel >= upgrade.maxLevel)
        {
            Debug.LogError($"[UpgradeManager] Upgrade already at max level");
            return false;
        }

        int cost = CalculateUpgradeCost(upgrade);
        if (!playerManager.SpendCurrency(cost))
        {
            Debug.LogError($"[UpgradeManager] Not enough currency. Need {cost}, have {playerManager.GetPlayerData().coins}");
            return false;
        }

        upgrade.currentLevel++;
        Debug.Log($"[UpgradeManager] Car {carId} - {upgrade.upgradeName} upgraded to level {upgrade.currentLevel}");
        OnUpgradeComplete?.Invoke(carId, upgradeId);
        
        return true;
    }

    private int CalculateUpgradeCost(CarUpgrade upgrade)
    {
        return (int)(upgrade.baseCost * Mathf.Pow(upgrade.costMultiplier, upgrade.currentLevel));
    }

    public int GetNextUpgradeCost(int carId, int upgradeId)
    {
        if (!carUpgrades.ContainsKey(carId) || !carUpgrades[carId].ContainsKey(upgradeId))
            return -1;

        return CalculateUpgradeCost(carUpgrades[carId][upgradeId]);
    }

    public CarUpgrade GetUpgrade(int carId, int upgradeId)
    {
        if (!carUpgrades.ContainsKey(carId) || !carUpgrades[carId].ContainsKey(upgradeId))
            return null;

        return carUpgrades[carId][upgradeId];
    }

    public Dictionary<int, CarUpgrade> GetCarUpgrades(int carId)
    {
        return carUpgrades.ContainsKey(carId) ? carUpgrades[carId] : new Dictionary<int, CarUpgrade>();
    }
}
