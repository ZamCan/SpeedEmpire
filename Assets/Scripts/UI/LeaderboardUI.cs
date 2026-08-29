using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class LeaderboardUI : MonoBehaviour
{
    [Header("Leaderboard Canvas")]
    [SerializeField] private Canvas leaderboardCanvas;
    [SerializeField] private RectTransform leaderboardContainer;
    [SerializeField] private ScrollRect leaderboardScrollView;
    [SerializeField] private RectTransform leaderboardItemPrefab;

    [Header("Filters")]
    [SerializeField] private Button globalButton;
    [SerializeField] private Button friendsButton;
    [SerializeField] private Button weeklyButton;
    [SerializeField] private Button monthlyButton;

    [Header("Player Position")]
    [SerializeField] private TextMeshProUGUI playerRankDisplay;
    [SerializeField] private TextMeshProUGUI playerScoreDisplay;

    [Header("Color Scheme")]
    private Color rankGold = new Color(1.0f, 0.85f, 0.0f, 1.0f);
    private Color rankSilver = new Color(0.85f, 0.85f, 0.9f, 1.0f);
    private Color rankBronze = new Color(0.8f, 0.5f, 0.2f, 1.0f);
    private Color textPrimary = new Color(0.95f, 0.95f, 0.95f, 1.0f);
    private Color textSecondary = new Color(0.6f, 0.65f, 0.7f, 1.0f);
    private Color glassBackground = new Color(0.1f, 0.2f, 0.35f, 0.65f);

    private List<LeaderboardEntry> currentLeaderboard;
    private enum LeaderboardFilter { Global, Friends, Weekly, Monthly }
    private LeaderboardFilter currentFilter = LeaderboardFilter.Global;

    private void Start()
    {
        InitializeLeaderboard();
        RegisterFilterListeners();
        LoadLeaderboard(LeaderboardFilter.Global);
    }

    private void InitializeLeaderboard()
    {
        Debug.Log("[LeaderboardUI] Initialized");
    }

    private void RegisterFilterListeners()
    {
        globalButton.onClick.AddListener(() => LoadLeaderboard(LeaderboardFilter.Global));
        friendsButton.onClick.AddListener(() => LoadLeaderboard(LeaderboardFilter.Friends));
        weeklyButton.onClick.AddListener(() => LoadLeaderboard(LeaderboardFilter.Weekly));
        monthlyButton.onClick.AddListener(() => LoadLeaderboard(LeaderboardFilter.Monthly));
    }

    private void LoadLeaderboard(LeaderboardFilter filter)
    {
        currentFilter = filter;
        Debug.Log($"[LeaderboardUI] Loading {filter} leaderboard");

        // Mock data - would be loaded from Firebase
        currentLeaderboard = GenerateMockLeaderboard();
        DisplayLeaderboard();
    }

    private List<LeaderboardEntry> GenerateMockLeaderboard()
    {
        return new List<LeaderboardEntry>
        {
            new LeaderboardEntry { rank = 1, playerName = "ShadowRacer", score = 125000, totalWins = 487 },
            new LeaderboardEntry { rank = 2, playerName = "VelocityKing", score = 118500, totalWins = 445 },
            new LeaderboardEntry { rank = 3, playerName = "NitroMaster", score = 112000, totalWins = 423 },
            new LeaderboardEntry { rank = 4, playerName = "PhantomEdge", score = 98750, totalWins = 395 },
            new LeaderboardEntry { rank = 5, playerName = "LightningBolt", score = 95200, totalWins = 378 },
        };
    }

    private void DisplayLeaderboard()
    {
        // Clear existing items
        foreach (Transform child in leaderboardContainer)
        {
            Destroy(child.gameObject);
        }

        // Display leaderboard entries
        foreach (var entry in currentLeaderboard)
        {
            RectTransform itemRect = Instantiate(leaderboardItemPrefab, leaderboardContainer);
            DisplayLeaderboardItem(itemRect, entry);
        }
    }

    private void DisplayLeaderboardItem(RectTransform itemRect, LeaderboardEntry entry)
    {
        // Get components
        TextMeshProUGUI rankText = itemRect.Find("RankText").GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI playerNameText = itemRect.Find("PlayerName").GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI scoreText = itemRect.Find("Score").GetComponent<TextMeshProUGUI>();
        Image rankIcon = itemRect.Find("RankIcon").GetComponent<Image>();

        // Set data
        rankText.text = $"#{entry.rank}";
        playerNameText.text = entry.playerName;
        scoreText.text = FormatScore(entry.score);

        // Apply rank colors
        Color rankColor = entry.rank switch
        {
            1 => rankGold,
            2 => rankSilver,
            3 => rankBronze,
            _ => textSecondary,
        };

        rankText.color = rankColor;
        rankIcon.color = rankColor;
        playerNameText.color = textPrimary;
        scoreText.color = new Color(0.0f, 0.85f, 1.0f, 1.0f);

        // Apply glass effect
        Image bgImage = itemRect.GetComponent<Image>();
        bgImage.color = glassBackground;
    }

    private string FormatScore(int score)
    {
        if (score >= 1000000)
            return (score / 1000000f).ToString("F1") + "M";
        if (score >= 1000)
            return (score / 1000f).ToString("F1") + "K";
        return score.ToString();
    }

    [System.Serializable]
    private class LeaderboardEntry
    {
        public int rank;
        public string playerName;
        public int score;
        public int totalWins;
    }
}
