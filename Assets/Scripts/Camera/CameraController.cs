using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Transform targetCar;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0, 2, -5);
    [SerializeField] private float followSmoothness = 0.1f;
    [SerializeField] private float rotationSmoothness = 0.05f;

    [Header("Dynamic Adjustment")]
    [SerializeField] private bool enableDynamicFOV = true;
    [SerializeField] private float minFOV = 50f;
    [SerializeField] private float maxFOV = 70f;

    private Camera mainCamera;
    private Vector3 targetPosition;
    private float baseSpeed = 0f;

    private void Start()
    {
        mainCamera = GetComponent<Camera>();
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (targetCar == null) return;

        UpdateCameraPosition();
        UpdateCameraRotation();
        UpdateDynamicFOV();
    }

    private void UpdateCameraPosition()
    {
        targetPosition = targetCar.position + targetCar.TransformDirection(cameraOffset);
        transform.position = Vector3.Lerp(transform.position, targetPosition, followSmoothness);
    }

    private void UpdateCameraRotation()
    {
        Vector3 directionToTarget = targetCar.position - transform.position;
        Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, rotationSmoothness);
    }

    private void UpdateDynamicFOV()
    {
        if (!enableDynamicFOV || targetCar.GetComponent<CarController>() == null) return;

        CarController carController = targetCar.GetComponent<CarController>();
        float speedRatio = carController.GetCurrentSpeed() / carController.GetMaxSpeed();
        float newFOV = Mathf.Lerp(minFOV, maxFOV, speedRatio);
        mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, newFOV, Time.deltaTime * 2f);
    }

    public void SetTargetCar(Transform car)
    {
        targetCar = car;
    }
}
