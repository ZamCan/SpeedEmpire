using UnityEngine;
using System;
using System.Collections.Generic;

public class RaceManager : MonoBehaviour
{
    [SerializeField] private TrackManager trackManager;
    [SerializeField] private CarController playerCar;
    [SerializeField] private float raceTimeout = 300f; // 5 minutes
    [SerializeField] private int lapsToWin = 3;
    [SerializeField] private bool startAutomatically = true;

    private float raceTimer = 0f;
    private int currentLap = 0;
    private float bestLapTime = float.MaxValue;
    private float currentLapTime = 0f;
    private bool raceActive = false;
    private bool raceFinished = false;
    private int nextCheckpoint;
    private bool wonRace;
    private int lastReward;
    public bool IsFreeDrive { get; private set; }

    private List<RaceData> raceHistory = new List<RaceData>();

    public event Action<int> OnLapComplete;
    public event Action OnRaceFinish;
    public event Action<bool, int> OnRaceResult;

    private void Start()
    {
        if (startAutomatically) InitializeRace();
    }

    private void Update()
    {
        if (!raceActive || raceFinished || IsFreeDrive) return;

        raceTimer += Time.deltaTime;
        currentLapTime += Time.deltaTime;

        // Check race timeout
        if (raceTimer >= raceTimeout)
        {
            FinishRace(false);
        }
    }

    public void InitializeRace() => BeginSession(false);
    public void InitializeFreeDrive() => BeginSession(true);

    private void BeginSession(bool freeDrive)
    {
        if (trackManager == null || playerCar == null)
        {
            Debug.LogError("[RaceManager] Cannot start a race without a track and player car.");
            return;
        }

        IsFreeDrive = freeDrive;
        raceActive = true;
        raceFinished = false;
        raceTimer = 0f;
        currentLap = 0;
        currentLapTime = 0f;
        bestLapTime = float.MaxValue;
        nextCheckpoint = 0;
        wonRace = false;
        lastReward = 0;

        playerCar.ResetCar(trackManager.GetStartPosition(), trackManager.GetStartRotation());

        Debug.Log("[RaceManager] Race initialized");
    }

    public void OnLapCrossFinishLine()
    {
        if (!raceActive || raceFinished || nextCheckpoint != TrackManager.CheckpointCount) return;

        currentLap++;
        nextCheckpoint = 0;
        if (IsFreeDrive) return;
        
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

    public void OnCheckpointPassed(int index)
    {
        if (raceActive && !raceFinished && index == nextCheckpoint && index < TrackManager.CheckpointCount)
            nextCheckpoint++;
    }

    public void ResetPlayerToTrack()
    {
        if (!raceActive || trackManager == null || playerCar == null) return;
        trackManager.GetRecoveryPose(nextCheckpoint, out Vector3 position, out Quaternion rotation);
        playerCar.RecoverAt(position, rotation);
    }

    public void FinishRace(bool won)
    {
        if (!raceActive || raceFinished || IsFreeDrive) return;
        raceActive = false;
        raceFinished = true;
        wonRace = won;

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
            int reward = Mathf.RoundToInt(1500f + Mathf.Clamp(90f - raceTimer, 0f, 90f) * 35f);
            if (GameManager.Instance != null && GameManager.Instance.GetPlayerManager() != null)
            {
                lastReward = GameManager.Instance.GetPlayerManager().RecordRaceWin(reward);
            }
            else
            {
                Debug.LogError("[RaceManager] Cannot record winnings without a player profile.");
            }
            Debug.Log($"[RaceManager] Race won! Earned {lastReward} coins");
        }
        else
        {
            Debug.Log("[RaceManager] Race failed - timeout");
        }

        OnRaceResult?.Invoke(won, Mathf.Max(0, raceData.lapsCompleted));
        OnRaceFinish?.Invoke();
    }

    public void Configure(TrackManager track, CarController car, int laps = 3, bool autoStart = true)
    {
        trackManager = track;
        playerCar = car;
        lapsToWin = Mathf.Max(1, laps);
        startAutomatically = autoStart;
    }

    public void StopRace()
    {
        raceActive = false;
        raceFinished = false;
        IsFreeDrive = false;
    }

    public void SetTimeout(float seconds) => raceTimeout = Mathf.Max(30f, seconds);
    public float GetRaceTimer() => raceTimer;
    public float GetRemainingTime() => Mathf.Max(0f, raceTimeout - raceTimer);
    public int GetNextCheckpoint() => nextCheckpoint;
    public int GetCurrentLap() => currentLap;
    public float GetBestLapTime() => bestLapTime;
    public bool IsRaceActive() => raceActive;
    public bool IsRaceFinished() => raceFinished;
    public bool WasWon() => wonRace;
    public int GetLastReward() => lastReward;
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
