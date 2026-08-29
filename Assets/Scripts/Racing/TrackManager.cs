using UnityEngine;
using System.Collections.Generic;

public class TrackManager : MonoBehaviour
{
    [SerializeField] private Transform startPosition;
    [SerializeField] private Transform finishLine;
    [SerializeField] private List<Transform> checkpoints = new List<Transform>();
    [SerializeField] private string trackName = "Downtown Circuit";
    [SerializeField] private int trackDifficulty = 1; // 1-5
    [SerializeField] private int trackLength = 8000; // in meters
    [SerializeField] private bool hasWeatherEffects = true;

    private int lastCheckpointPassed = -1;

    private void Start()
    {
        ValidateTrack();
    }

    private void ValidateTrack()
    {
        if (startPosition == null)
            Debug.LogError("[TrackManager] Start position not set!");
        if (finishLine == null)
            Debug.LogError("[TrackManager] Finish line not set!");
        if (checkpoints.Count == 0)
            Debug.LogWarning("[TrackManager] No checkpoints defined!");

        Debug.Log($"[TrackManager] Loaded track: {trackName} (Difficulty: {trackDifficulty}/5)");
    }

    public Vector3 GetStartPosition() => startPosition != null ? startPosition.position : Vector3.zero;
    public Transform GetFinishLine() => finishLine;
    public List<Transform> GetCheckpoints() => checkpoints;
    public string GetTrackName() => trackName;
    public int GetTrackDifficulty() => trackDifficulty;
    public int GetTrackLength() => trackLength;
    public bool HasWeatherEffects() => hasWeatherEffects;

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
}
