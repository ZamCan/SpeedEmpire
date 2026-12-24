using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TrafficDriver : MonoBehaviour
{
    private TrackManager track;
    private Rigidbody body;
    private float startProgress;
    private float progress;
    private float speed;
    private float lane;
    private int direction;

    public void Initialize(TrackManager trackManager, float initialProgress, float speedKph,
        int travelDirection, float laneOffset)
    {
        track = trackManager;
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        startProgress = initialProgress;
        speed = speedKph;
        direction = travelDirection < 0 ? -1 : 1;
        lane = laneOffset;
        ResetVehicle();
    }

    public void ResetVehicle()
    {
        progress = startProgress;
        Vector3 forward = track.GetForwardAt(progress);
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        body.position = track.GetWorldPointAt(progress, 0.55f) + right * lane;
        body.rotation = Quaternion.LookRotation(forward * direction);
    }

    private void FixedUpdate()
    {
        if (track == null) return;
        progress = Mathf.Repeat(progress + direction * (speed / 3.6f)
            * Time.fixedDeltaTime / track.GetCircuitLength(), 1f);
        Vector3 forward = track.GetForwardAt(progress);
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        body.MovePosition(track.GetWorldPointAt(progress, 0.55f) + right * lane);
        body.MoveRotation(Quaternion.LookRotation(forward * direction));
    }
}
