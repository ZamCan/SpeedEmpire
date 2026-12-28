using UnityEngine;
public class CarController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float maxSpeed = 190f;
    [SerializeField] private float acceleration = 95f;
    [SerializeField] private float deceleration = 150f;
    [SerializeField] private float turnSpeed = 105f;

    [Header("Nitro Boost")]
    [SerializeField] private float nitroMaxDuration = 3.5f;
    [SerializeField] private float nitroCooldown = 8f;
    [SerializeField] private float nitroSpeedMultiplier = 1.35f;
    [SerializeField] private ParticleSystem nitroEffect;

    [Header("Physics")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float dragOnGround = 0.15f;

    private float currentSpeed = 0f;
    private float currentNitro = 1f;
    private float nitroTimer = 0f;
    private bool nitroActive = false;
    private bool nitroAvailable = true;

    private InputHandler inputHandler;
    private bool isOnTrack = true;

    private void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        inputHandler = GetComponent<InputHandler>();
        rb.drag = dragOnGround;
        rb.angularDrag = 5f;
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY
            | RigidbodyConstraints.FreezeRotationX
            | RigidbodyConstraints.FreezeRotationZ;
        currentNitro = 1f;
    }

    private void FixedUpdate()
    {
        if (!isOnTrack) return;

        HandleInput();
        UpdateSpeed();
        UpdateNitro();
        ApplyForces();
    }

    private void HandleInput()
    {
        if (inputHandler == null) return;

        float inputAccel = inputHandler.GetAcceleration();
        float inputSteer = inputHandler.GetSteering();
        bool inputNitro = inputHandler.GetNitroInput();

        // Handle acceleration/deceleration
        if (inputNitro && !nitroActive && nitroAvailable && currentNitro > 0)
            ActivateNitro();

        if (inputAccel > 0)
        {
            float limit = maxSpeed * (nitroActive ? nitroSpeedMultiplier : 1f);
            currentSpeed = Mathf.Min(currentSpeed + (acceleration * inputAccel * Time.fixedDeltaTime), limit);
        }
        else if (inputAccel < 0)
        {
            currentSpeed = Mathf.Max(currentSpeed + (deceleration * inputAccel * Time.fixedDeltaTime), 0);
        }
        else
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * 0.22f * Time.fixedDeltaTime);
        }

        if (Mathf.Abs(inputSteer) > 0.01f && currentSpeed > 1f)
        {
            float speedFactor = Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(currentSpeed / 90f));
            Quaternion turn = Quaternion.Euler(0f, inputSteer * turnSpeed * speedFactor
                * Time.fixedDeltaTime, 0f);
            rb.MoveRotation(rb.rotation * turn);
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
            currentNitro = Mathf.Clamp01(nitroTimer / nitroMaxDuration);
            if (nitroTimer <= 0)
            {
                nitroActive = false;
                nitroAvailable = false;
                currentNitro = 0f;
                if (nitroEffect != null) nitroEffect.Stop();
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

    private void ApplyForces()
    {
        Vector3 moveDirection = transform.forward * (currentSpeed / 3.6f);
        rb.velocity = new Vector3(moveDirection.x, rb.velocity.y, moveDirection.z);
    }

    public void ActivateNitro()
    {
        if (nitroActive || !nitroAvailable || currentNitro <= 0) return;

        nitroActive = true;
        nitroTimer = nitroMaxDuration;
        if (nitroEffect != null) nitroEffect.Play();
        Debug.Log("[CarController] Nitro activated!");
    }

    public float GetCurrentSpeed() => currentSpeed;
    public float GetMaxSpeed() => maxSpeed;
    public bool IsNitroActive() => nitroActive;
    public float GetNitroAmount() => currentNitro;

    public void SetCarData(CarData data)
    {
        if (data == null) return;
        maxSpeed = Mathf.Max(80f, data.speed);
        acceleration = Mathf.Max(35f, data.acceleration);
        turnSpeed = Mathf.Max(50f, data.handling);
    }

    public void ResetCar(Vector3 startPosition)
        => ResetCar(startPosition, transform.rotation);

    public void ResetCar(Vector3 position, Quaternion rotation)
    {
        currentNitro = 1f;
        nitroActive = false;
        nitroAvailable = true;
        nitroTimer = 0f;
        if (nitroEffect != null) nitroEffect.Stop();
        RecoverAt(position, rotation);
    }

    public void RecoverAt(Vector3 position, Quaternion rotation)
    {
        currentSpeed = 0f;
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = position;
            rb.rotation = rotation;
        }
        transform.SetPositionAndRotation(position, rotation);
    }

    private void OnCollisionEnter(Collision collision)
    {
        float impact = collision.relativeVelocity.magnitude;
        if (impact > 2f)
            currentSpeed *= Mathf.Lerp(0.8f, 0.3f, Mathf.InverseLerp(2f, 30f, impact));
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
