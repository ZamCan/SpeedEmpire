using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ResettableHazard : MonoBehaviour
{
    private Rigidbody body;
    private Vector3 startPosition;
    private Quaternion startRotation;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        startPosition = body.position;
        startRotation = body.rotation;
    }

    public void ResetHazard()
    {
        body.velocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = startPosition;
        body.rotation = startRotation;
    }
}
