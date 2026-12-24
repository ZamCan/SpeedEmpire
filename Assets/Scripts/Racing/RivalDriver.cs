using UnityEngine;

public class RivalDriver : MonoBehaviour
{
    private TrackManager track;
    private float progress;
    private float startProgress;
    private float speed;

    public void Initialize(TrackManager trackManager, float startProgress, float speedKph)
    {
        track = trackManager;
        this.startProgress = startProgress;
        speed = speedKph;
        Rigidbody body = GetComponent<Rigidbody>();
        if (body != null) body.isKinematic = true;
        ResetDriver();
    }

    public void ResetDriver()
    {
        progress = startProgress;
        transform.SetPositionAndRotation(track.GetWorldPointAt(progress, 0.55f),
            Quaternion.LookRotation(track.GetForwardAt(progress)));
    }

    private void Update()
    {
        if (track == null || Time.timeScale == 0f) return;
        progress = Mathf.Repeat(progress + speed / 3.6f * Time.deltaTime / track.GetCircuitLength(), 1f);
        transform.SetPositionAndRotation(track.GetWorldPointAt(progress, 0.55f),
            Quaternion.LookRotation(track.GetForwardAt(progress)));
    }
}
