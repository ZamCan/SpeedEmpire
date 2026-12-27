using UnityEngine;

public class RivalDriver : MonoBehaviour
{
    private TrackManager track;
    private float progress;
    private float startProgress;
    private float speed;
    private float lane;
    private Rigidbody body;

    public void Initialize(TrackManager trackManager, float startProgress, float speedKph)
        => Initialize(trackManager, startProgress, speedKph, 0f);

    public void Initialize(TrackManager trackManager, float startProgress, float speedKph, float laneOffset)
    {
        track = trackManager;
        this.startProgress = startProgress;
        speed = speedKph;
        lane = laneOffset;
        body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }
        ResetDriver();
    }

    public void ResetDriver()
    {
        progress = startProgress;
        PlaceOnRoad(true);
    }

    private void FixedUpdate()
    {
        if (track == null || Time.timeScale == 0f) return;
        progress = Mathf.Repeat(progress + speed / 3.6f * Time.fixedDeltaTime / track.GetCircuitLength(), 1f);
        PlaceOnRoad(false);
    }

    private void PlaceOnRoad(bool teleport)
    {
        Vector3 forward = track.GetForwardAt(progress);
        Vector3 position = track.GetWorldPointAt(progress, 0.55f) + Vector3.Cross(Vector3.up, forward) * lane;
        Quaternion rotation = Quaternion.LookRotation(forward);
        if (body == null)
        {
            transform.SetPositionAndRotation(position, rotation);
            return;
        }
        if (teleport)
        {
            body.position = position;
            body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            return;
        }
        body.MovePosition(position);
        body.MoveRotation(rotation);
    }
}
