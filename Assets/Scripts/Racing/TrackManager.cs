using UnityEngine;
using System.Collections.Generic;

public class TrackManager : MonoBehaviour
{
    public const int CheckpointCount = 3;
    private const float RecoveryClearanceMeters = 5f;
    [SerializeField] private Transform startPosition;
    [SerializeField] private Transform finishLine;
    [SerializeField] private List<Transform> checkpoints = new List<Transform>();
    [SerializeField] private string trackName = "Downtown Circuit";
    [SerializeField] private int trackDifficulty = 1; // 1-5
    [SerializeField] private int trackLength = 8000; // in meters
    [SerializeField] private bool hasWeatherEffects = true;

    private int lastCheckpointPassed = -1;
    private CircuitLayout layout;
    private Vector3 trackCenter;

    private void Start()
    {
        if (startPosition != null || finishLine != null) ValidateTrack();
    }

    public void Configure(string name, Vector3 center, Transform start, Transform finish)
    {
        trackName = name;
        trackCenter = center;
        startPosition = start;
        finishLine = finish;
        SelectLayout(0, name);
    }

    public void SelectLayout(int index, string name)
    {
        layout = new CircuitLayout(index);
        trackName = name;
        trackLength = Mathf.RoundToInt((float)layout.Length);
        if (startPosition != null)
            startPosition.SetPositionAndRotation(GetWorldPointAt(0.025f, 0.55f),
                Quaternion.LookRotation(GetForwardAt(0.025f)));
        if (finishLine != null)
            finishLine.SetPositionAndRotation(GetWorldPointAt(0f, 0.1f),
                Quaternion.LookRotation(GetForwardAt(0f)));
    }

    private void ValidateTrack()
    {
        if (startPosition == null)
            Debug.LogError("[TrackManager] Start position not set!");
        if (finishLine == null)
            Debug.LogError("[TrackManager] Finish line not set!");
        Debug.Log($"[TrackManager] Loaded track: {trackName} (Difficulty: {trackDifficulty}/5)");
    }

    public Vector3 GetStartPosition() => startPosition != null ? startPosition.position : Vector3.zero;
    public Quaternion GetStartRotation() => startPosition != null ? startPosition.rotation : Quaternion.identity;
    public Transform GetFinishLine() => finishLine;
    public List<Transform> GetCheckpoints() => checkpoints;
    public string GetTrackName() => trackName;
    public int GetTrackDifficulty() => trackDifficulty;
    public int GetTrackLength() => trackLength;
    public bool HasWeatherEffects() => hasWeatherEffects;
    public float GetCircuitLength() => layout != null ? (float)layout.Length : 1f;

    // Gate zero is the finish. The remaining gates are ordered around the lap.
    public static float GateProgress(int gateNumber) => (float)gateNumber / (CheckpointCount + 1);

    public void GetRecoveryPose(int passedCheckpoints, out Vector3 position, out Quaternion rotation)
    {
        if (passedCheckpoints == 0)
        {
            position = GetStartPosition();
            rotation = GetStartRotation();
            return;
        }

        float progress = GateProgress(passedCheckpoints) + RecoveryClearanceMeters / GetCircuitLength();
        position = GetWorldPointAt(progress, 0.55f);
        rotation = Quaternion.LookRotation(GetForwardAt(progress));
    }

    public Vector3 GetWorldPointAt(float progress, float height = 0f)
    {
        if (layout == null) return trackCenter + Vector3.up * height;
        layout.Sample(progress, out float x, out float z, out _, out _);
        return trackCenter + new Vector3(x, height, z);
    }

    public Vector3 GetForwardAt(float progress)
    {
        if (layout == null) return Vector3.forward;
        layout.Sample(progress, out _, out _, out float x, out float z);
        return new Vector3(x, 0f, z);
    }

    public void OnCheckpointPassed(int checkpointIndex)
    {
        if (checkpointIndex > lastCheckpointPassed)
        {
            lastCheckpointPassed = checkpointIndex;
            Debug.Log($"[TrackManager] Checkpoint {checkpointIndex + 1}/{checkpoints.Count} passed");
        }
    }

    public void ResetCheckpoints()
    {
        lastCheckpointPassed = -1;
    }

    public bool IsCheckpointComplete(int checkpointIndex) => checkpointIndex <= lastCheckpointPassed;
}
