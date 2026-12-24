using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private GameStateManager gameStateManager;
    [SerializeField] private AdManager adManager;
    [SerializeField] private AudioManager audioManager;

    private bool isInitialized = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (!isInitialized) InitializeGame();
    }

    public void InitializeGame()
    {
        if (isInitialized) return;
        Debug.Log("[GameManager] Initializing SpeedEmpire...");

        if (playerManager == null) playerManager = GetComponent<PlayerManager>();
        if (playerManager == null) playerManager = gameObject.AddComponent<PlayerManager>();
        if (gameStateManager == null) gameStateManager = GetComponent<GameStateManager>();
        if (gameStateManager == null) gameStateManager = gameObject.AddComponent<GameStateManager>();
        if (adManager == null) adManager = GetComponent<AdManager>();
        if (adManager == null) adManager = gameObject.AddComponent<AdManager>();
        if (audioManager == null) audioManager = GetComponent<AudioManager>();
        if (audioManager == null) audioManager = gameObject.AddComponent<AudioManager>();

        // Initialize Player Data
        if (!playerManager.IsInitialized()) playerManager.Initialize();

        // Initialize Game State
        gameStateManager.Initialize();

        // Initialize Ad Manager
        adManager.Initialize();

        // Initialize Audio
        audioManager.Initialize();

        isInitialized = true;
        Debug.Log("[GameManager] Game initialized successfully!");
    }

    public bool IsInitialized() => isInitialized;

    public PlayerManager GetPlayerManager() => playerManager;
    public GameStateManager GetGameStateManager() => gameStateManager;
    public AdManager GetAdManager() => adManager;
    public AudioManager GetAudioManager() => audioManager;
}
