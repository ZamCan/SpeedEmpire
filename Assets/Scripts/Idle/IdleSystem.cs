using System;
using UnityEngine;

public class IdleSystem : MonoBehaviour
{
    private const float ForegroundCheckpointSeconds = 60f;
    [SerializeField] private int offlineEarningRate = 100;
    [SerializeField] private int maxOfflineEarningDuration = 480;

    private PlayerManager playerManager;
    private bool suspended;
    private float foregroundElapsed;

    public int LastEarnings { get; private set; }

    public void Initialize(PlayerManager player)
    {
        if (playerManager != null) return;
        if (player == null || !player.IsInitialized())
        {
            Debug.LogError("[IdleSystem] Cannot initialize without an initialized player profile.");
            return;
        }

        playerManager = player;
        ClaimEarnings();
    }

    private void Start()
    {
        if (playerManager != null) return;
        if (GameManager.Instance == null)
        {
            Debug.LogError("[IdleSystem] GameManager is missing.");
            enabled = false;
            return;
        }
        GameManager.Instance.InitializeGame();
        Initialize(GameManager.Instance.GetPlayerManager());
    }

    private void Update()
    {
        if (playerManager == null || suspended) return;
        foregroundElapsed += Time.unscaledDeltaTime;
        if (foregroundElapsed < ForegroundCheckpointSeconds) return;
        playerManager.MarkOfflineStart(DateTime.UtcNow.Ticks);
        foregroundElapsed = 0f;
    }

    private void OnApplicationPause(bool paused)
    {
        if (playerManager == null) return;
        if (paused && !suspended)
        {
            playerManager.MarkOfflineStart(DateTime.UtcNow.Ticks);
            suspended = true;
            foregroundElapsed = 0f;
        }
        else if (!paused && suspended)
        {
            ClaimEarnings();
            suspended = false;
            foregroundElapsed = 0f;
        }
    }

    private void OnApplicationQuit()
    {
        if (playerManager != null && !suspended)
            playerManager.MarkOfflineStart(DateTime.UtcNow.Ticks);
    }

    private void ClaimEarnings()
    {
        LastEarnings = playerManager.ClaimOfflineEarnings(DateTime.UtcNow.Ticks,
            offlineEarningRate, maxOfflineEarningDuration);
        if (LastEarnings > 0)
            Debug.Log($"[IdleSystem] Earned {LastEarnings} coins while away.");
    }
}
