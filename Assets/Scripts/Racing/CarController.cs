using UnityEngine;
using System.Collections.Generic;

public class CarController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float maxSpeed = 200f;
    [SerializeField] private float acceleration = 50f;
    [SerializeField] private float deceleration = 30f;
    [SerializeField] private float turnSpeed = 5f;
    [SerializeField] private float driftFactor = 1.5f;

    [Header("Nitro Boost")]
    [SerializeField] private float nitroMaxDuration = 5f;
    [SerializeField] private float nitroCooldown = 10f;
    [SerializeField] private float nitroSpeedMultiplier = 1.5f;
    [SerializeField] private ParticleSystem nitroEffect;

    [Header("Physics")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float dragOnGround = 2f;
    [SerializeField] private float angularDrag = 5f;

    [Header("Wheels")]
    [SerializeField] private WheelCollider[] wheels = new WheelCollider[4];
    [SerializeField] private Transform[] wheelMeshes = new Transform[4];

    private float currentSpeed = 0f;
    private float currentNitro = 0f;
    private float nitroTimer = 0f;
    private bool nitroActive = false;
    private bool nitroAvailable = true;

    private InputHandler inputHandler;
    private CarData carData;
    private bool isOnTrack = true;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        inputHandler = GetComponent<InputHandler>();
    }

    private void Start()
    {
        // Initialize car physics
        rb.drag = dragOnGround;
        rb.angularDrag = angularDrag;
        rb.isKinematic = false;
    }

    private void FixedUpdate()
    {
        if (!isOnTrack) return;

        HandleInput();
        UpdateSpeed();
        UpdateNitro();
        UpdateWheels();
        ApplyForces();
    }

    private void HandleInput()
    {
        if (inputHandler == null) return;

        float inputAccel = inputHandler.GetAcceleration();
        float inputSteer = inputHandler.GetSteering();
        bool inputNitro = inputHandler.GetNitroInput();

        // Handle acceleration/deceleration
        if (inputAccel > 0)
        {
            currentSpeed = Mathf.Min(currentSpeed + (acceleration * inputAccel * Time.fixedDeltaTime), maxSpeed);
        }
        else if (inputAccel < 0)
        {
            currentSpeed = Mathf.Max(currentSpeed + (deceleration * inputAccel * Time.fixedDeltaTime), 0);
        }
        else
        {
            currentSpeed = Mathf.Lerp(currentSpeed, 0, Time.fixedDeltaTime * deceleration * 0.5f);
        }

        // Handle steering
        if (inputSteer != 0)
        {
            float steerAngle = inputSteer * turnSpeed * currentSpeed / maxSpeed;
            transform.Rotate(0, steerAngle * Time.fixedDeltaTime, 0);
        }

        // Handle nitro
        if (inputNitro && nitroAvailable && currentNitro > 0)
        {
            ActivateNitro();
        }
    }

    private void UpdateSpeed()
    {
        float speedMultiplier = nitroActive ? nitroSpeedMultiplier : 1f;
        float boostedMaxSpeed = maxSpeed * speedMultiplier;
        currentSpeed = Mathf.Min(currentSpeed, boostedMaxSpeed);
    }

    private void UpdateNitro()
    {
        if (nitroActive)
        {
            nitroTimer -= Time.fixedDeltaTime;
            if (nitroTimer <= 0)
            {
                nitroActive = false;
                nitroAvailable = false;
                nitroEffect.Stop();
            }
        }
        else if (!nitroAvailable)
        {
            currentNitro += Time.fixedDeltaTime / nitroCooldown;
            if (currentNitro >= 1f)
            {
                currentNitro = 1f;
                nitroAvailable = true;
            }
        }
    }

    private void UpdateWheels()
    {
        float wheelRotationSpeed = currentSpeed / (2 * Mathf.PI * 0.5f); // Assume wheel radius of 0.5

        for (int i = 0; i < wheels.Length; i++)
        {
            // Rotate wheel meshes
            if (wheelMeshes[i] != null)
            {
                wheelMeshes[i].Rotate(wheelRotationSpeed * Time.fixedDeltaTime, 0, 0);
            }
        }
    }

    private void ApplyForces()
    {
        Vector3 moveDirection = transform.forward * currentSpeed;
        rb.velocity = new Vector3(moveDirection.x, rb.velocity.y, moveDirection.z);
    }

    public void ActivateNitro()
    {
        if (!nitroAvailable || currentNitro <= 0) return;

        nitroActive = true;
        nitroTimer = nitroMaxDuration;
        nitroEffect.Play();
        Debug.Log("[CarController] Nitro activated!");
    }

    public float GetCurrentSpeed() => currentSpeed;
    public float GetMaxSpeed() => maxSpeed;
    public bool IsNitroActive() => nitroActive;
    public float GetNitroAmount() => currentNitro;

    public void SetCarData(CarData data)
    {
        carData = data;
        maxSpeed += carData.speed;
        acceleration += carData.acceleration;
        turnSpeed += carData.handling;
    }

    public void ResetCar(Vector3 startPosition)
    {
        currentSpeed = 0f;
        currentNitro = 0f;
        nitroActive = false;
        transform.position = startPosition;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}

[System.Serializable]
public class CarData
{
    public int carId;
    public string carName;
    public int speed = 50;
    public int acceleration = 30;
    public int handling = 40;
    public int nitro = 50;
    public string model3DPath;
    public int price = 50000;
    public int level = 1;
}
