using UnityEngine;
using Firebase;
using Firebase.Database;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private GameStateManager gameStateManager;
    [SerializeField] private AdManager adManager;
    [SerializeField] private AudioManager audioManager;

    private DatabaseReference dbReference;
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
        InitializeGame();
    }

    private void InitializeGame()
    {
        Debug.Log("[GameManager] Initializing SpeedEmpire...");

        // Initialize Firebase
        InitializeFirebase();

        // Initialize Player Data
        playerManager.Initialize();

        // Initialize Game State
        gameStateManager.Initialize();

        // Initialize Ad Manager
        adManager.Initialize();

        // Initialize Audio
        audioManager.Initialize();

        isInitialized = true;
        Debug.Log("[GameManager] Game initialized successfully!");
    }

    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
            if (task.Result == DependencyStatus.Available)
            {
                dbReference = FirebaseDatabase.DefaultInstance.RootReference;
                Debug.Log("[Firebase] Connected successfully!");
            }
            else
            {
                Debug.LogError("[Firebase] Could not resolve all Firebase dependencies: " + task.Result);
            }
        });
    }

    public bool IsInitialized() => isInitialized;

    public PlayerManager GetPlayerManager() => playerManager;
    public GameStateManager GetGameStateManager() => gameStateManager;
    public AdManager GetAdManager() => adManager;
    public AudioManager GetAudioManager() => audioManager;
    public DatabaseReference GetDatabaseReference() => dbReference;
}
