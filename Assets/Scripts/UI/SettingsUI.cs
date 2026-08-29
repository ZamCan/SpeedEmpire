using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsUI : MonoBehaviour
{
    [Header("Settings Panel")]
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private CanvasGroup settingsPanelCanvasGroup;

    [Header("Audio Settings")]
    [SerializeField] private Toggle soundToggle;
    [SerializeField] private Toggle musicToggle;
    [SerializeField] private Slider volumeSlider;

    [Header("Graphics Settings")]
    [SerializeField] private Dropdown qualityDropdown;
    [SerializeField] private Toggle shadowsToggle;
    [SerializeField] private Toggle particlesToggle;

    [Header("Game Settings")]
    [SerializeField] private Toggle vibrationToggle;
    [SerializeField] private Dropdown difficultyDropdown;
    [SerializeField] private TextMeshProUGUI versionDisplay;

    [Header("Buttons")]
    [SerializeField] private Button resetDataButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button backButton;

    [Header("Color Scheme")]
    private Color glassBackground = new Color(0.1f, 0.2f, 0.35f, 0.8f);
    private Color toggleActiveColor = new Color(0.0f, 0.85f, 1.0f, 1.0f);
    private Color textPrimary = new Color(0.95f, 0.95f, 0.95f, 1.0f);

    private AudioManager audioManager;

    private void Start()
    {
        audioManager = GameManager.Instance.GetAudioManager();
        InitializeSettings();
        RegisterListeners();
        LoadSettings();
    }

    private void InitializeSettings()
    {
        // Apply glassmorphic styling
        Image bgImage = settingsPanel.GetComponent<Image>();
        if (bgImage != null)
            bgImage.color = glassBackground;

        // Configure dropdowns
        qualityDropdown.AddOptions(new System.Collections.Generic.List<string> { "Low", "Medium", "High", "Ultra" });
        difficultyDropdown.AddOptions(new System.Collections.Generic.List<string> { "Easy", "Normal", "Hard", "Expert" });

        versionDisplay.text = $"Version {Application.version}";
        versionDisplay.color = new Color(0.6f, 0.65f, 0.7f, 0.8f);

        Debug.Log("[SettingsUI] Initialized");
    }

    private void RegisterListeners()
    {
        soundToggle.onValueChanged.AddListener(OnSoundToggled);
        musicToggle.onValueChanged.AddListener(OnMusicToggled);
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        qualityDropdown.onValueChanged.AddListener(OnQualityChanged);
        shadowsToggle.onValueChanged.AddListener(OnShadowsToggled);
        particlesToggle.onValueChanged.AddListener(OnParticlesToggled);
        vibrationToggle.onValueChanged.AddListener(OnVibrationToggled);
        resetDataButton.onClick.AddListener(OnResetDataClicked);
        creditsButton.onClick.AddListener(OnCreditsClicked);
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void LoadSettings()
    {
        soundToggle.isOn = audioManager.IsSoundEnabled();
        musicToggle.isOn = audioManager.IsMusicEnabled();
        qualityDropdown.value = QualitySettings.GetQualityLevel();
        shadowsToggle.isOn = QualitySettings.shadows != ShadowQuality.Disable;
    }

    private void OnSoundToggled(bool enabled)
    {
        audioManager.SetSoundEnabled(enabled);
        Debug.Log($"[SettingsUI] Sound {(enabled ? "enabled" : "disabled")}");
    }

    private void OnMusicToggled(bool enabled)
    {
        audioManager.SetMusicEnabled(enabled);
        Debug.Log($"[SettingsUI] Music {(enabled ? "enabled" : "disabled")}");
    }

    private void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat("MasterVolume", value);
    }

    private void OnQualityChanged(int qualityIndex)
    {
        QualitySettings.SetQualityLevel(qualityIndex);
        Debug.Log($"[SettingsUI] Quality set to {QualitySettings.names[qualityIndex]}");
    }

    private void OnShadowsToggled(bool enabled)
    {
        QualitySettings.shadows = enabled ? ShadowQuality.All : ShadowQuality.Disable;
        Debug.Log($"[SettingsUI] Shadows {(enabled ? "enabled" : "disabled")}");
    }

    private void OnParticlesToggled(bool enabled)
    {
        Debug.Log($"[SettingsUI] Particles {(enabled ? "enabled" : "disabled")}");
    }

    private void OnVibrationToggled(bool enabled)
    {
        PlayerPrefs.SetInt("VibrationEnabled", enabled ? 1 : 0);
        Debug.Log($"[SettingsUI] Vibration {(enabled ? "enabled" : "disabled")}");
    }

    private void OnResetDataClicked()
    {
        if (PlayerPrefs.HasKey("PlayerDataJSON"))
        {
            PlayerPrefs.DeleteKey("PlayerDataJSON");
            Debug.Log("[SettingsUI] Player data reset");
        }
    }

    private void OnCreditsClicked()
    {
        Debug.Log("[SettingsUI] Credits clicked");
    }

    private void OnBackClicked()
    {
        settingsPanelCanvasGroup.alpha = 0f;
        settingsPanel.gameObject.SetActive(false);
    }
}
