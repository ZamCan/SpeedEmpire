using UnityEngine;
using System;
using System.Collections.Generic;

[System.Serializable]
public class GarageCar
{
    public int carId;
    public string carName;
    public int speed = 50;
    public int acceleration = 30;
    public int handling = 40;
    public int nitro = 50;
    public string model3DPath;
    public int price = 50000;
    public int level = 1;
    public bool owned = false;
    public int timesUsed = 0;
    public float totalDistance = 0f;
}

public class GarageManager : MonoBehaviour
{
    [SerializeField] private int totalCarsAvailable = 20;
    
    private Dictionary<int, GarageCar> garage = new Dictionary<int, GarageCar>();
    private int selectedCar = 0;
    private PlayerManager playerManager;

    public event Action<int> OnCarUnlocked; // carId
    public event Action<int> OnCarSelected; // carId

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
        InitializeGarage();
    }

    private void InitializeGarage()
    {
        for (int i = 0; i < totalCarsAvailable; i++)
        {
            GarageCar car = new GarageCar
            {
                carId = i,
                carName = GetCarName(i),
                speed = 40 + (i * 3),
                acceleration = 20 + (i * 2),
                handling = 30 + (i * 2),
                nitro = 40 + (i * 2),
                price = 5000 + (i * 5000),
                model3DPath = $"Models/Cars/Car_{i}",
                owned = (i == 0) // Player starts with car 0
            };

            garage[i] = car;
        }

        Debug.Log("[GarageManager] Garage initialized with " + totalCarsAvailable + " cars");
    }

    public bool BuyCar(int carId)
    {
        if (!garage.ContainsKey(carId))
            return false;

        GarageCar car = garage[carId];

        if (car.owned)
        {
            Debug.LogError("[GarageManager] Car already owned");
            return false;
        }

        if (!playerManager.SpendCurrency(car.price))
        {
            Debug.LogError("[GarageManager] Not enough currency");
            return false;
        }

        car.owned = true;
        playerManager.UnlockCar(carId);
        Debug.Log($"[GarageManager] Car {carId} - {car.carName} purchased!");
        OnCarUnlocked?.Invoke(carId);

        return true;
    }

    public void SelectCar(int carId)
    {
        if (!garage.ContainsKey(carId) || !garage[carId].owned)
        {
            Debug.LogError("[GarageManager] Cannot select car - not owned");
            return;
        }

        selectedCar = carId;
        PlayerData playerData = playerManager.GetPlayerData();
        playerData.selectedCar = carId;
        playerManager.SavePlayerData();

        Debug.Log($"[GarageManager] Car {carId} selected");
        OnCarSelected?.Invoke(carId);
    }

    public void UpdateCarStats(int carId, int speed, int acceleration, int handling, int nitro)
    {
        if (!garage.ContainsKey(carId)) return;

        GarageCar car = garage[carId];
        car.speed = speed;
        car.acceleration = acceleration;
        car.handling = handling;
        car.nitro = nitro;
    }

    public void RecordRaceStat(int carId, float distance)
    {
        if (!garage.ContainsKey(carId)) return;

        GarageCar car = garage[carId];
        car.timesUsed++;
        car.totalDistance += distance;
    }

    public GarageCar GetCar(int carId) => garage.ContainsKey(carId) ? garage[carId] : null;
    public GarageCar GetSelectedCar() => garage.ContainsKey(selectedCar) ? garage[selectedCar] : null;
    public int GetSelectedCarId() => selectedCar;

    public List<GarageCar> GetOwnedCars()
    {
        List<GarageCar> ownedCars = new List<GarageCar>();
        foreach (var car in garage.Values)
        {
            if (car.owned)
                ownedCars.Add(car);
        }
        return ownedCars;
    }

    public List<GarageCar> GetAvailableCars()
    {
        List<GarageCar> available = new List<GarageCar>();
        foreach (var car in garage.Values)
        {
            if (!car.owned)
                available.Add(car);
        }
        return available;
    }

    private string GetCarName(int carId)
    {
        string[] carNames = new string[]
        {
            "Thunder", "Bolt", "Phoenix", "Inferno", "Cyclone",
            "Viper", "Raptor", "Cobra", "Dragon", "Titan",
            "Blaze", "Storm", "Eclipse", "Phantom", "Specter",
            "Wraith", "Banshee", "Reaper", "Demon", "Chaos"
        };
        return carNames[carId % carNames.Length];
    }
}
