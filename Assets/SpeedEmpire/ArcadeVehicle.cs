using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedEmpire
{
    public enum VehicleCondition
    {
        Driving,
        Wrecked,
        Drowning
    }

    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class ArcadeVehicle : MonoBehaviour
    {
        private Rigidbody body;
        private float throttle;
        private float steering;
        private float targetSpeed = 58f;
        private float acceleration = 9f;
        private float handling = 1f;
        private float surfaceGrip = 1f;
        private float surfaceDrag;
        private float conditionTimer;
        private float damage;
        private bool boosting;
        private bool braking;
        private bool autoRecover;
        private readonly List<Transform> wheelVisuals = new List<Transform>(4);
        private Vector3 safePosition;
        private Quaternion safeRotation = Quaternion.identity;
        private bool hasSafePose;

        public VehicleCondition Condition { get; private set; }
        public float Damage => damage;
        public float SpeedKph => Mathf.Abs(Vector3.Dot(body.linearVelocity, transform.forward)) * 3.6f;
        public bool CanRecover => Condition == VehicleCondition.Wrecked && conditionTimer <= 0f;
        public Rigidbody Body => body;
        public event Action<float> Impacted;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 1250f;
            body.centerOfMass = new Vector3(0, 0.52f, 0);
            body.linearDamping = 0.12f;
            body.angularDamping = 1.8f;
            body.maxAngularVelocity = 7f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            safePosition = transform.position;
            safeRotation = transform.rotation;
            hasSafePose = true;
        }

        public void Configure(float maximumSpeed, float engineAcceleration, float carHandling, bool recoverAutomatically)
        {
            targetSpeed = maximumSpeed;
            acceleration = engineAcceleration;
            handling = carHandling;
            autoRecover = recoverAutomatically;
        }

        public void SetControls(float throttleInput, float steeringInput, bool useBoost, bool useBrakes)
        {
            throttle = Mathf.Clamp01(throttleInput);
            steering = Mathf.Clamp(steeringInput, -1f, 1f);
            boosting = useBoost;
            braking = useBrakes;
        }

        public void AddWheelVisual(Transform wheel)
        {
            wheelVisuals.Add(wheel);
        }

        public void SetSurface(float grip, float extraDrag)
        {
            surfaceGrip = Mathf.Clamp(grip, GameRules.OffRoadGrip, 1f);
            surfaceDrag = Mathf.Max(0f, extraDrag);
        }

        public void RememberSafePose(Vector3 position, Quaternion rotation)
        {
            safePosition = position;
            safeRotation = rotation;
            hasSafePose = true;
        }

        public void StartRaceAt(Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            damage = 0;
            Condition = VehicleCondition.Driving;
            conditionTimer = 0;
            throttle = 0;
            steering = 0;
            boosting = false;
            braking = false;
            RememberSafePose(position, rotation);
        }

        public void Drown()
        {
            if (Condition != VehicleCondition.Driving) return;
            Condition = VehicleCondition.Drowning;
            conditionTimer = GameRules.WaterRecoverySeconds;
            throttle = 0;
            steering = 0;
            boosting = false;
        }

        public bool Recover(Vector3 position, Quaternion rotation)
        {
            if (Condition != VehicleCondition.Wrecked && Condition != VehicleCondition.Drowning) return false;
            if (Condition == VehicleCondition.Wrecked && !CanRecover && !autoRecover) return false;
            ResetTo(position, rotation);
            return true;
        }

        private void ResetTo(Vector3 position, Quaternion rotation)
        {
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            damage = Mathf.Max(0, damage - 60f);
            Condition = VehicleCondition.Driving;
            conditionTimer = 0;
        }

        private void FixedUpdate()
        {
            float delta = Time.fixedDeltaTime;
            if (Condition == VehicleCondition.Drowning)
            {
                conditionTimer -= delta;
                body.AddForce(Vector3.down * 2.2f, ForceMode.Acceleration);
                body.linearVelocity = Vector3.Lerp(body.linearVelocity, Vector3.zero, delta * 0.65f);
                if (conditionTimer <= 0 && hasSafePose) ResetTo(safePosition, safeRotation);
                return;
            }

            if (Condition == VehicleCondition.Wrecked)
            {
                conditionTimer -= delta;
                body.AddForce(-body.linearVelocity * 1.2f, ForceMode.Acceleration);
                if (autoRecover && conditionTimer <= 0 && hasSafePose) ResetTo(safePosition, safeRotation);
                return;
            }

            if (transform.position.y < -1.5f)
            {
                Drown();
                return;
            }

            float forwardSpeed = Vector3.Dot(body.linearVelocity, transform.forward);
            float wheelRotation = forwardSpeed / 0.41f * Mathf.Rad2Deg * delta;
            foreach (Transform wheel in wheelVisuals)
                if (wheel != null) wheel.Rotate(Vector3.right, wheelRotation, Space.Self);

            float availableGrip = surfaceGrip;
            float maximumSpeed = targetSpeed + (boosting ? 15f : 0f);
            float drivingThrottle = braking ? 0f : throttle;
            body.AddForce(transform.forward * drivingThrottle * acceleration * availableGrip, ForceMode.Acceleration);

            if (boosting && drivingThrottle > 0)
                body.AddForce(transform.forward * 4.5f * availableGrip, ForceMode.Acceleration);
            if (braking)
            {
                float brakeAcceleration = Mathf.Min(17f, Mathf.Abs(forwardSpeed) / delta);
                body.AddForce(-transform.forward * Mathf.Sign(forwardSpeed) * brakeAcceleration, ForceMode.Acceleration);
            }

            float speedExcess = Mathf.Max(0, forwardSpeed - maximumSpeed);
            body.AddForce(-transform.forward * speedExcess * 2f, ForceMode.Acceleration);

            float lateralSpeed = Vector3.Dot(body.linearVelocity, transform.right);
            body.AddForce(-transform.right * lateralSpeed * 3.8f * availableGrip, ForceMode.Acceleration);
            Vector3 planarVelocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            body.AddForce(-planarVelocity * planarVelocity.magnitude * (0.00045f + surfaceDrag), ForceMode.Acceleration);

            float maximumYawRate = Mathf.Min(1.4f, 9.81f * 0.85f * availableGrip * handling / Mathf.Max(4f, Mathf.Abs(forwardSpeed)));
            float targetYawRate = steering * maximumYawRate * Mathf.Sign(forwardSpeed);
            body.AddTorque(Vector3.up * (targetYawRate - body.angularVelocity.y) * 4f * body.inertiaTensor.y, ForceMode.Force);

            Vector3 upright = Vector3.Cross(transform.up, Vector3.up);
            body.AddTorque(upright * 2200f, ForceMode.Force);
            body.AddTorque(new Vector3(-body.angularVelocity.x, 0, -body.angularVelocity.z) * 500f, ForceMode.Force);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Condition != VehicleCondition.Driving || collision.contactCount == 0) return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < 4f) return;

            ContactPoint contact = collision.GetContact(0);
            if (contact.normal.y > 0.65f) return;
            Vector3 barrierTangent = Vector3.Cross(contact.normal, Vector3.up);
            float barrierAngle = barrierTangent.sqrMagnitude < 0.01f
                ? 90f
                : Vector3.Angle(collision.relativeVelocity, barrierTangent.normalized);
            barrierAngle = Mathf.Min(barrierAngle, 180f - barrierAngle);
            Impacted?.Invoke(impactSpeed);

            damage = Mathf.Min(150f, damage + GameRules.ImpactDamage(impactSpeed, barrierAngle));
            if (GameRules.ShouldWreck(impactSpeed, barrierAngle, damage))
            {
                Condition = VehicleCondition.Wrecked;
                conditionTimer = GameRules.WreckRecoverySeconds;
                throttle = 0;
                boosting = false;
                return;
            }

            if (impactSpeed > 7f && barrierAngle > 35f)
            {
                float direction = Mathf.Sign(Vector3.Dot(contact.normal, transform.right));
                body.AddTorque(Vector3.up * direction * (impactSpeed - 7f) * 110f, ForceMode.Impulse);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<WaterVolume>() != null) Drown();
        }
    }

}
