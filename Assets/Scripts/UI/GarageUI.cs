using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class GarageUI : MonoBehaviour
{
    [Header("Garage Canvas")]
    [SerializeField] private Canvas garageCanvas;
    [SerializeField] private RectTransform carListContainer;
    [SerializeField] private RectTransform carDetailsPanel;
    [SerializeField] private ScrollRect carScrollView;

    [Header("Car Display")]
    [SerializeField] private Image carPreviewImage;
    [SerializeField] private TextMeshProUGUI carNameDisplay;
    [SerializeField] private TextMeshProUGUI carTierDisplay;
    [SerializeField] private TextMeshProUGUI carDescriptionDisplay;

    [Header("Stats Display")]
    [SerializeField] private Image speedStatBar;
    [SerializeField] private Image accelerationStatBar;
    [SerializeField] private Image handlingStatBar;
    [SerializeField] private Image nitroStatBar;

    [Header("Upgrade System")]
    [SerializeField] private Button upgradeSpeedButton;
    [SerializeField] private Button upgradeAccelButton;
    [SerializeField] private Button upgradeHandlingButton;
    [SerializeField] private Button selectCarButton;
    [SerializeField] private TextMeshProUGUI upgradeCostDisplay;

    [Header("Color Scheme")]
    private Color rarityCommon = new Color(0.6f, 0.6f, 0.65f, 1.0f); // Silver
    private Color rarityRare = new Color(0.2f, 0.5f, 1.0f, 1.0f); // Blue
    private Color rarityEpic = new Color(0.8f, 0.2f, 1.0f, 1.0f); // Purple
    private Color rarityLegendary = new Color(1.0f, 0.7f, 0.0f, 1.0f); // Gold
    private Color textPrimary = new Color(0.95f, 0.95f, 0.95f, 1.0f);
    private Color statBarFill = new Color(0.0f, 0.85f, 1.0f, 1.0f);

    private PlayerManager playerManager;
    private List<CarData> availableCars;
    private int selectedCarIndex = 0;

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
        InitializeGarage();
        LoadAvailableCars();
        DisplayCarDetails(0);
    }

    private void InitializeGarage()
    {
        ApplyGlassmorphicStyle(garageCanvas.GetComponent<RectTransform>());
        RegisterUpgradeListeners();
        Debug.Log("[GarageUI] Initialized");
    }

    private void ApplyGlassmorphicStyle(RectTransform element)
    {
        Image bgImage = element.GetComponent<Image>();
        if (bgImage != null)
        {
            bgImage.color = new Color(0.1f, 0.15f, 0.3f, 0.8f);
        }
    }

    private void LoadAvailableCars()
    {
        // This would be loaded from a database/scriptable object
        availableCars = new List<CarData>
        {
            new CarData { carId = 0, carName = "Thunder", speed = 85, acceleration = 75, handling = 70, nitro = 60 },
            new CarData { carId = 1, carName = "Velocity", speed = 90, acceleration = 80, handling = 65, nitro = 70 },
            new CarData { carId = 2, carName = "Phantom", speed = 95, acceleration = 85, handling = 75, nitro = 80 },
        };
    }

    private void DisplayCarDetails(int carIndex)
    {
        selectedCarIndex = carIndex;
        CarData car = availableCars[carIndex];

        // Update car display
        carNameDisplay.text = car.carName;
        carNameDisplay.color = GetRarityColor(car.level);

        carTierDisplay.text = $"TIER {car.level}";
        carTierDisplay.color = GetRarityColor(car.level);

        carDescriptionDisplay.text = $"High-performance racing machine optimized for competitive speed racing.";
        carDescriptionDisplay.color = new Color(0.7f, 0.75f, 0.8f, 0.9f);

        // Update stat bars
        UpdateStatBar(speedStatBar, car.speed / 100f);
        UpdateStatBar(accelerationStatBar, car.acceleration / 100f);
        UpdateStatBar(handlingStatBar, car.handling / 100f);
        UpdateStatBar(nitroStatBar, car.nitro / 100f);

        // Update button state
        bool isOwned = playerManager.IsCarUnlocked(car.carId);
        selectCarButton.interactable = isOwned;
        selectCarButton.GetComponentInChildren<TextMeshProUGUI>().text = isOwned ? "SELECT" : $"UNLOCK - {car.price}";
    }

    private void UpdateStatBar(Image statBar, float fillAmount)
    {
        statBar.fillAmount = Mathf.Clamp01(fillAmount);
        statBar.color = statBarFill;
    }

    private Color GetRarityColor(int level)
    {
        return level switch
        {
            1 => rarityCommon,
            2 => rarityRare,
            3 => rarityEpic,
            _ => rarityLegendary,
        };
    }

    private void RegisterUpgradeListeners()
    {
        upgradeSpeedButton.onClick.AddListener(() => UpgradeCarStat("Speed", 500));
        upgradeAccelButton.onClick.AddListener(() => UpgradeCarStat("Acceleration", 500));
        upgradeHandlingButton.onClick.AddListener(() => UpgradeCarStat("Handling", 500));
        selectCarButton.onClick.AddListener(OnSelectCar);
    }

    private void UpgradeCarStat(string statType, int cost)
    {
        if (playerManager.SpendCurrency(cost))
        {
            Debug.Log($"[GarageUI] {statType} upgraded for {cost} coins");
            DisplayCarDetails(selectedCarIndex);
        }
        else
        {
            Debug.LogWarning("[GarageUI] Insufficient funds");
        }
    }

    private void OnSelectCar()
    {
        playerManager.GetPlayerData().selectedCar = selectedCarIndex;
        Debug.Log($"[GarageUI] Car {selectedCarIndex} selected");
    }
}
