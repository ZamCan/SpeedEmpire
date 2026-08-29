using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RaceHUD : MonoBehaviour
{
    [Header("HUD Canvas")]
    [SerializeField] private Canvas raceCanvas;
    [SerializeField] private CanvasScaler canvasScaler;

    [Header("Speed & Performance")]
    [SerializeField] private TextMeshProUGUI speedDisplay;
    [SerializeField] private Image speedometerFill;
    [SerializeField] private TextMeshProUGUI raceTimerDisplay;
    [SerializeField] private TextMeshProUGUI lapCounterDisplay;

    [Header("Nitro System")]
    [SerializeField] private Image nitroBar;
    [SerializeField] private Image nitroBorder;
    [SerializeField] private TextMeshProUGUI nitroPercentDisplay;

    [Header("Race Info")]
    [SerializeField] private TextMeshProUGUI bestLapDisplay;
    [SerializeField] private TextMeshProUGUI currentLapDisplay;
    [SerializeField] private Image positionIndicator;

    [Header("Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button settingsButton;

    [Header("Color Scheme - Premium Glass")]
    private Color primaryAccent = new Color(0.0f, 0.85f, 1.0f, 1.0f); // Cyan
    private Color warningColor = new Color(1.0f, 0.4f, 0.2f, 1.0f); // Orange-Red
    private Color successColor = new Color(0.2f, 0.9f, 0.4f, 1.0f); // Green
    private Color textPrimary = new Color(0.95f, 0.95f, 0.95f, 1.0f);
    private Color textSecondary = new Color(0.7f, 0.75f, 0.8f, 0.9f);

    private CarController playerCar;
    private RaceManager raceManager;
    private float raceElapsedTime = 0f;
    private bool isVisible = true;

    private void Start()
    {
        InitializeHUD();
        RegisterListeners();
    }

    private void InitializeHUD()
    {
        // Setup canvas for mobile
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1080, 1920);

        // Apply glassmorphic styling
        ApplyGlassmorphicBackground();

        // Get references
        playerCar = FindObjectOfType<CarController>();
        raceManager = FindObjectOfType<RaceManager>();

        Debug.Log("[RaceHUD] Initialized successfully");
    }

    private void ApplyGlassmorphicBackground()
    {
        // Apply semi-transparent backgrounds to all HUD elements
        ApplyGlassEffect(speedometerFill.transform.parent as RectTransform);
        ApplyGlassEffect(nitroBar.transform.parent as RectTransform);
        ApplyGlassEffect(raceTimerDisplay.transform.parent as RectTransform);
    }

    private void ApplyGlassEffect(RectTransform element)
    {
        Image bgImage = element.GetComponent<Image>();
        if (bgImage != null)
        {
            bgImage.color = new Color(0.1f, 0.2f, 0.35f, 0.6f); // Semi-transparent dark blue
        }

        // Add subtle border
        Outline outline = element.GetComponent<Outline>();
        if (outline == null)
            outline = element.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.2f, 0.6f, 0.95f, 0.3f);
        outline.effectDistance = new Vector2(1.5f, 1.5f);
    }

    private void RegisterListeners()
    {
        pauseButton.onClick.AddListener(OnPauseClicked);
        settingsButton.onClick.AddListener(OnSettingsClicked);
    }

    private void Update()
    {
        if (playerCar == null || raceManager == null) return;

        UpdateSpeedometer();
        UpdateNitroBar();
        UpdateRaceTimer();
        UpdateLapCounter();
    }

    private void UpdateSpeedometer()
    {
        float currentSpeed = playerCar.GetCurrentSpeed();
        float maxSpeed = playerCar.GetMaxSpeed();
        float speedRatio = Mathf.Clamp01(currentSpeed / maxSpeed);

        // Update display
        speedDisplay.text = currentSpeed.ToString("F0");
        speedDisplay.color = textPrimary;

        // Update speedometer fill
        speedometerFill.fillAmount = speedRatio;

        // Color based on speed
        if (speedRatio > 0.9f)
            speedometerFill.color = warningColor; // High speed warning
        else if (speedRatio > 0.6f)
            speedometerFill.color = primaryAccent; // Normal
        else
            speedometerFill.color = new Color(0.3f, 0.6f, 0.9f, 1.0f); // Low speed
    }

    private void UpdateNitroBar()
    {
        float nitroAmount = playerCar.GetNitroAmount();
        bool nitroActive = playerCar.IsNitroActive();

        nitroBar.fillAmount = nitroAmount;

        // Color based on nitro state
        if (nitroActive)
        {
            nitroBar.color = new Color(1.0f, 0.85f, 0.0f, 1.0f); // Gold when active
            nitroBorder.color = new Color(1.0f, 0.9f, 0.2f, 0.8f);
        }
        else if (nitroAmount >= 1.0f)
        {
            nitroBar.color = successColor; // Green when ready
            nitroBorder.color = new Color(0.2f, 0.95f, 0.4f, 0.6f);
        }
        else
        {
            nitroBar.color = primaryAccent; // Cyan when charging
            nitroBorder.color = new Color(0.0f, 0.7f, 0.95f, 0.5f);
        }

        nitroPercentDisplay.text = (nitroAmount * 100f).ToString("F0") + "%";
        nitroPercentDisplay.color = textPrimary;
    }

    private void UpdateRaceTimer()
    {
        float totalTime = raceManager.GetRaceTimer();
        int minutes = (int)(totalTime / 60f);
        int seconds = (int)(totalTime % 60f);
        int milliseconds = (int)((totalTime % 1f) * 100f);

        raceTimerDisplay.text = $"{minutes:D2}:{seconds:D2}";
        raceTimerDisplay.color = textPrimary;
    }

    private void UpdateLapCounter()
    {
        int currentLap = raceManager.GetCurrentLap();
        float bestLap = raceManager.GetBestLapTime();

        lapCounterDisplay.text = $"LAP {currentLap}";
        lapCounterDisplay.color = accentColor;

        if (bestLap < float.MaxValue)
        {
            int minutes = (int)(bestLap / 60f);
            int seconds = (int)(bestLap % 60f);
            bestLapDisplay.text = $"BEST: {minutes:D2}:{seconds:D2}";
            bestLapDisplay.color = successColor;
        }
    }

    private Color accentColor => primaryAccent;

    private void OnPauseClicked()
    {
        Debug.Log("[RaceHUD] Pause clicked");
        GameManager.Instance.GetGameStateManager().PauseGame();
    }

    private void OnSettingsClicked()
    {
        Debug.Log("[RaceHUD] Settings clicked");
        // Open settings panel
    }

    public void ToggleHUD()
    {
        isVisible = !isVisible;
        raceCanvas.enabled = isVisible;
    }
}
