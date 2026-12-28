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
    public int SplitPlace { get; private set; }
    public int FinishPlace { get; private set; }
    public int FieldSize => 1 + rivals.Count;

    private sealed class RivalProgress
    {
        public long gates;
        public long crossingTick;
    }
    private readonly Dictionary<RivalDriver, RivalProgress> rivals = new Dictionary<RivalDriver, RivalProgress>();
    private long physicsTick;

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

    private void FixedUpdate()
    {
        if (raceActive && !IsFreeDrive) physicsTick++;
    }

    public void RegisterRival(RivalDriver driver)
    {
        if (driver != null && !rivals.ContainsKey(driver))
            rivals.Add(driver, new RivalProgress());
    }

    public void OnRivalGatePassed(RivalDriver driver, int index)
    {
        if (!raceActive || IsFreeDrive || driver == null || !rivals.TryGetValue(driver, out RivalProgress rival))
            return;
        int next = (int)(rival.gates % (TrackManager.CheckpointCount + 1));
        int expected = next == TrackManager.CheckpointCount ? -1 : next;
        if (index != expected || rival.gates >= (long)lapsToWin * (TrackManager.CheckpointCount + 1)) return;
        rival.gates++;
        rival.crossingTick = physicsTick;
    }

    private void UpdateSplitPlace()
    {
        long playerGates = (long)currentLap * (TrackManager.CheckpointCount + 1) + nextCheckpoint;
        SplitPlace = 1;
        foreach (RivalProgress rival in rivals.Values)
        {
            // Crossings in the same physics step share a split. Give the player that place.
            if (rival.gates > playerGates || (rival.gates == playerGates && rival.crossingTick < physicsTick))
                SplitPlace++;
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
        SplitPlace = 0;
        FinishPlace = 0;
        physicsTick = 0;
        foreach (RivalProgress rival in rivals.Values)
        {
            rival.gates = 0;
            rival.crossingTick = 0;
        }

        playerCar.ResetCar(trackManager.GetStartPosition(), trackManager.GetStartRotation());

        Debug.Log("[RaceManager] Race initialized");
    }

    public void OnLapCrossFinishLine()
    {
        if (!raceActive || raceFinished || nextCheckpoint != TrackManager.CheckpointCount) return;

        currentLap++;
        nextCheckpoint = 0;
        if (IsFreeDrive) return;
        UpdateSplitPlace();
        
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
        if (!raceActive || raceFinished || index != nextCheckpoint || index >= TrackManager.CheckpointCount) return;
        nextCheckpoint++;
        if (!IsFreeDrive) UpdateSplitPlace();
    }

    public void ResetPlayerToTrack()
    {
        if (!raceActive || trackManager == null || playerCar == null) return;
        trackManager.GetRecoveryPose(nextCheckpoint, out Vector3 position, out Quaternion rotation);
        playerCar.RecoverAt(position, rotation);
    }

    public void FinishRace(bool completedCourse)
    {
        if (!raceActive || raceFinished || IsFreeDrive) return;
        if (completedCourse && currentLap < lapsToWin) return;
        raceActive = false;
        raceFinished = true;
        FinishPlace = completedCourse ? SplitPlace : 0;
        wonRace = FinishPlace == 1;

        RaceData raceData = new RaceData
        {
            raceTime = raceTimer,
            lapsCompleted = currentLap,
            bestLapTime = bestLapTime,
            won = wonRace,
            place = FinishPlace,
            timestamp = System.DateTime.Now
        };

        raceHistory.Add(raceData);

        if (FinishPlace > 0)
        {
            int reward = Mathf.RoundToInt(1500f + Mathf.Clamp(90f - raceTimer, 0f, 90f) * 35f);
            // Every finisher earns credits. First retains the original full payout.
            reward = Mathf.RoundToInt(reward / (1f + 0.5f * (FinishPlace - 1)));
            if (GameManager.Instance != null && GameManager.Instance.GetPlayerManager() != null)
            {
                lastReward = GameManager.Instance.GetPlayerManager().RecordRaceFinish(reward, wonRace);
            }
            else
            {
                Debug.LogError("[RaceManager] Cannot record winnings without a player profile.");
            }
            Debug.Log($"[RaceManager] Finished {FinishPlace}/{FieldSize}. Earned {lastReward} coins.");
        }
        else
        {
            Debug.Log("[RaceManager] Race failed - timeout");
        }

        OnRaceResult?.Invoke(wonRace, Mathf.Max(0, raceData.lapsCompleted));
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
    public int place;
    public System.DateTime timestamp;
}
