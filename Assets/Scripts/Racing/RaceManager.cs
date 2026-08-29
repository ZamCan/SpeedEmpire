using UnityEngine;
using System;
using System.Collections.Generic;

public class RaceManager : MonoBehaviour
{
    [SerializeField] private TrackManager trackManager;
    [SerializeField] private CarController playerCar;
    [SerializeField] private float raceTimeout = 300f; // 5 minutes
    [SerializeField] private int lapsToWin = 3;

    private float raceTimer = 0f;
    private int currentLap = 0;
    private float bestLapTime = float.MaxValue;
    private float currentLapTime = 0f;
    private bool raceActive = false;
    private bool raceFinished = false;

    private List<RaceData> raceHistory = new List<RaceData>();

    public event Action<int> OnLapComplete;
    public event Action OnRaceFinish;

    private void Start()
    {
        InitializeRace();
    }

    private void Update()
    {
        if (!raceActive || raceFinished) return;

        raceTimer += Time.deltaTime;
        currentLapTime += Time.deltaTime;

        // Check race timeout
        if (raceTimer > raceTimeout)
        {
            FinishRace(false);
        }
    }

    public void InitializeRace()
    {
        raceActive = true;
        raceFinished = false;
        raceTimer = 0f;
        currentLap = 0;
        currentLapTime = 0f;
        bestLapTime = float.MaxValue;

        if (playerCar != null)
        {
            playerCar.ResetCar(trackManager.GetStartPosition());
        }

        Debug.Log("[RaceManager] Race initialized");
    }

    public void OnLapCrossFinishLine()
    {
        currentLap++;
        
        if (currentLapTime < bestLapTime)
        {
            bestLapTime = currentLapTime;
        }

        Debug.Log($"[RaceManager] Lap {currentLap} completed in {currentLapTime:F2}s");
        OnLapComplete?.Invoke(currentLap);

        currentLapTime = 0f;

        // Check if race is finished
        if (currentLap >= lapsToWin)
        {
            FinishRace(true);
        }
    }

    public void FinishRace(bool won)
    {
        raceActive = false;
        raceFinished = true;

        RaceData raceData = new RaceData
        {
            raceTime = raceTimer,
            lapsCompleted = currentLap,
            bestLapTime = bestLapTime,
            won = won,
            timestamp = System.DateTime.Now
        };

        raceHistory.Add(raceData);

        if (won)
        {
            PlayerManager pm = GameManager.Instance.GetPlayerManager();
            int reward = (int)(5000 * (1 + (20 - raceTimer) / 20f)); // Bonus for speed
            pm.AddCurrency(reward);
            pm.AddRaceWin();
            Debug.Log($"[RaceManager] Race won! Earned {reward} coins");
        }
        else
        {
            Debug.Log("[RaceManager] Race failed - timeout");
        }

        OnRaceFinish?.Invoke();
    }

    public float GetRaceTimer() => raceTimer;
    public int GetCurrentLap() => currentLap;
    public float GetBestLapTime() => bestLapTime;
    public bool IsRaceActive() => raceActive;
    public bool IsRaceFinished() => raceFinished;
}

[System.Serializable]
public class RaceData
{
    public float raceTime;
    public int lapsCompleted;
    public float bestLapTime;
    public bool won;
    public System.DateTime timestamp;
}
