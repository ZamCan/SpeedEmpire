using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MainMenuUI : MonoBehaviour
{
    [Header("Canvas References")]
    [SerializeField] private Canvas mainCanvas;
    [SerializeField] private CanvasScaler canvasScaler;

    [Header("UI Panels")]
    [SerializeField] private RectTransform mainMenuPanel;
    [SerializeField] private RectTransform profilePanel;
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField] private RectTransform statsPanel;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button garageButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button profileButton;
    [SerializeField] private Button settingsButton;

    [Header("Profile Elements")]
    [SerializeField] private Text playerNameText;
    [SerializeField] private Text playerLevelText;
    [SerializeField] private Text coinsDisplayText;
    [SerializeField] private Text gemsDisplayText;
    [SerializeField] private Image playerAvatarImage;
    [SerializeField] private Image levelProgressBar;

    [Header("Color Scheme - Glassmorphic")]
    private Color primaryColor = new Color(0.2f, 0.4f, 0.8f, 0.95f); // Premium Blue
    private Color secondaryColor = new Color(0.1f, 0.2f, 0.4f, 0.9f); // Dark Blue
    private Color accentColor = new Color(0.0f, 0.8f, 1.0f, 1.0f); // Cyan Accent
    private Color textColorLight = new Color(0.95f, 0.95f, 0.95f, 1.0f); // Off-White
    private Color textColorDim = new Color(0.7f, 0.7f, 0.8f, 0.8f); // Muted Gray

    private PlayerManager playerManager;
    private CanvasGroup mainMenuCanvasGroup;

    private void Awake()
    {
        mainMenuCanvasGroup = mainMenuPanel.GetComponent<CanvasGroup>();
        if (mainMenuCanvasGroup == null)
            mainMenuCanvasGroup = mainMenuPanel.gameObject.AddComponent<CanvasGroup>();
    }

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
        InitializeUI();
        RegisterButtonListeners();
        UpdateProfileDisplay();
    }

    private void InitializeUI()
    {
        ApplyGlassmorphicStyle(mainMenuPanel);
        ApplyGlassmorphicStyle(profilePanel);
        ApplyGlassmorphicStyle(settingsPanel);
        ApplyGlassmorphicStyle(statsPanel);

        // Configure canvas for mobile optimization
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1080, 1920);
    }

    private void ApplyGlassmorphicStyle(RectTransform panel)
    {
        // Apply glassmorphic background
        Image backgroundImage = panel.GetComponent<Image>();
        if (backgroundImage != null)
        {
            // Create glassmorphic effect with semi-transparent gradient
            backgroundImage.color = new Color(0.15f, 0.25f, 0.45f, 0.75f);
            backgroundImage.raycastTarget = true;
        }

        // Add outline effect for premium feel
        Outline outline = panel.GetComponent<Outline>();
        if (outline == null)
            outline = panel.gameObject.AddComponent<Outline>();

        outline.effectColor = new Color(0.3f, 0.6f, 1.0f, 0.4f);
        outline.effectDistance = new Vector2(2f, 2f);
    }

    private void RegisterButtonListeners()
    {
        playButton.onClick.AddListener(OnPlayButtonClicked);
        garageButton.onClick.AddListener(OnGarageButtonClicked);
        leaderboardButton.onClick.AddListener(OnLeaderboardButtonClicked);
        profileButton.onClick.AddListener(OnProfileButtonClicked);
        settingsButton.onClick.AddListener(OnSettingsButtonClicked);
    }

    private void UpdateProfileDisplay()
    {
        PlayerData data = playerManager.GetPlayerData();

        playerNameText.text = data.playerName;
        playerNameText.color = textColorLight;
        playerLevelText.text = $"Level {data.level}";
        playerLevelText.color = accentColor;

        coinsDisplayText.text = FormatCurrency(data.coins);
        coinsDisplayText.color = textColorLight;

        gemsDisplayText.text = FormatCurrency(data.gems);
        gemsDisplayText.color = accentColor;

        // Update level progress
        float progressRatio = (data.experience % 1000) / 1000f;
        levelProgressBar.fillAmount = progressRatio;
        levelProgressBar.color = accentColor;
    }

    private string FormatCurrency(int amount)
    {
        if (amount >= 1000000)
            return (amount / 1000000f).ToString("F1") + "M";
        if (amount >= 1000)
            return (amount / 1000f).ToString("F1") + "K";
        return amount.ToString();
    }

    private void OnPlayButtonClicked()
    {
        Debug.Log("[MainMenuUI] Play button clicked");
        GameManager.Instance.GetGameStateManager().ChangeState(GameStateManager.GameState.InRace);
        FadeOutPanel(mainMenuPanel, 0.3f);
    }

    private void OnGarageButtonClicked()
    {
        Debug.Log("[MainMenuUI] Garage button clicked");
        GameManager.Instance.GetGameStateManager().ChangeState(GameStateManager.GameState.Garage);
        FadeOutPanel(mainMenuPanel, 0.3f);
    }

    private void OnLeaderboardButtonClicked()
    {
        Debug.Log("[MainMenuUI] Leaderboard button clicked");
        GameManager.Instance.GetGameStateManager().ChangeState(GameStateManager.GameState.Leaderboard);
        FadeOutPanel(mainMenuPanel, 0.3f);
    }

    private void OnProfileButtonClicked()
    {
        Debug.Log("[MainMenuUI] Profile button clicked");
        TogglePanel(profilePanel);
    }

    private void OnSettingsButtonClicked()
    {
        Debug.Log("[MainMenuUI] Settings button clicked");
        TogglePanel(settingsPanel);
    }

    private void TogglePanel(RectTransform panel)
    {
        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = panel.gameObject.AddComponent<CanvasGroup>();

        bool isActive = canvasGroup.alpha > 0.5f;
        FadePanel(panel, isActive ? 0f : 1f, 0.3f);
    }

    private void FadeOutPanel(RectTransform panel, float duration)
    {
        StartCoroutine(FadePanelCoroutine(panel, 0f, duration));
    }

    private void FadePanel(RectTransform panel, float targetAlpha, float duration)
    {
        StartCoroutine(FadePanelCoroutine(panel, targetAlpha, duration));
    }

    private System.Collections.IEnumerator FadePanelCoroutine(RectTransform panel, float targetAlpha, float duration)
    {
        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            yield break;

        float elapsedTime = 0f;
        float startAlpha = canvasGroup.alpha;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsedTime / duration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }
}
