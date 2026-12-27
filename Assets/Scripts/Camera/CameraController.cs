using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Camera Settings")]
    [SerializeField] private Transform targetCar;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0, 5, -9);
    [SerializeField] private float followSmoothness = 8f;
    [SerializeField] private float rotationSmoothness = 10f;

    [Header("Dynamic Adjustment")]
    [SerializeField] private bool enableDynamicFOV = true;
    [SerializeField] private float minFOV = 50f;
    [SerializeField] private float maxFOV = 70f;
    [SerializeField] private float steadyFOV = 62f;
    private bool steadyView;

    private Camera mainCamera;
    private Vector3 targetPosition;
    private CarController carController;

    private void Start()
    {
        mainCamera = GetComponent<Camera>();
        if (mainCamera == null)
            mainCamera = Camera.main;
        if (targetCar != null)
            carController = targetCar.GetComponent<CarController>();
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
        float blend = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, targetPosition, blend);
    }

    private void UpdateCameraRotation()
    {
        Vector3 directionToTarget = targetCar.position - transform.position;
        Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
        float blend = 1f - Mathf.Exp(-rotationSmoothness * Time.deltaTime);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, blend);
    }

    private void UpdateDynamicFOV()
    {
        if (steadyView || !enableDynamicFOV || mainCamera == null || carController == null) return;

        float speedRatio = carController.GetCurrentSpeed() / carController.GetMaxSpeed();
        float newFOV = Mathf.Lerp(minFOV, maxFOV, speedRatio);
        float blend = 1f - Mathf.Exp(-2f * Time.deltaTime);
        mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, newFOV, blend);
    }

    public void SetSteadyView(bool enabled)
    {
        steadyView = enabled;
        if (mainCamera == null) mainCamera = GetComponent<Camera>();
        if (steadyView && mainCamera != null) mainCamera.fieldOfView = steadyFOV;
    }

    public void SetTargetCar(Transform car)
    {
        targetCar = car;
        carController = car != null ? car.GetComponent<CarController>() : null;
        if (targetCar != null)
        {
            transform.position = targetCar.position + targetCar.TransformDirection(cameraOffset);
            transform.LookAt(targetCar.position);
        }
    }
}
