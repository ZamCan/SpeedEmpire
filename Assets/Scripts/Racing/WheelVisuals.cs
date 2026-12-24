using UnityEngine;

public class WheelVisuals : MonoBehaviour
{
    private Transform[] wheels;
    private float radius;
    private Vector3 previousPosition;

    public void Initialize(Transform[] wheelPivots, float wheelRadius)
    {
        wheels = wheelPivots;
        radius = wheelRadius;
        previousPosition = transform.position;
    }

    private void OnEnable()
    {
        previousPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 displacement = transform.position - previousPosition;
        previousPosition = transform.position;
        if (wheels == null || radius <= 0f || displacement.magnitude > 10f) return;
        float angle = Vector3.Dot(displacement, transform.forward) / radius * Mathf.Rad2Deg;
        foreach (Transform wheel in wheels)
            wheel.Rotate(Vector3.right, angle, Space.Self);
    }
}
