// Minimal test double. This is not Unity PhysX and does not resolve contacts.
using System;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class RequireComponent : Attribute
    {
        public RequireComponent(Type a, Type b) { }
    }

    public enum ForceMode { Force, Acceleration, Impulse }
    public enum Space { Self }
    public enum RigidbodyInterpolation { Interpolate }
    public enum CollisionDetectionMode { ContinuousDynamic }

    public class MonoBehaviour
    {
        internal Rigidbody TestBody;
        public Transform transform => TestBody.transform;
        public T GetComponent<T>() where T : class => TestBody as T;
    }

    public class Collider
    {
        internal object Attached = null;
        public T GetComponent<T>() where T : class => Attached as T;
    }

    public class BoxCollider : Collider { }

    public struct ContactPoint
    {
        public Vector3 normal;
    }

    public sealed class Collision
    {
        public Vector3 relativeVelocity;
        public ContactPoint contact;
        public int contactCount => 1;
        public ContactPoint GetContact(int index) => contact;
    }

    public struct Quaternion
    {
        internal float yaw;
        public static Quaternion identity => new Quaternion();
    }

    public class Transform
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 forward => new Vector3(MathF.Sin(rotation.yaw), 0, MathF.Cos(rotation.yaw));
        public Vector3 right => new Vector3(MathF.Cos(rotation.yaw), 0, -MathF.Sin(rotation.yaw));
        public Vector3 up => Vector3.up;
        public void Rotate(Vector3 axis, float angle, Space space) { }
    }

    public class Rigidbody
    {
        public readonly Transform transform = new Transform();
        public float mass = 1250;
        public Vector3 centerOfMass;
        public float linearDamping;
        public float angularDamping;
        public float maxAngularVelocity;
        public RigidbodyInterpolation interpolation;
        public CollisionDetectionMode collisionDetectionMode;
        public Vector3 inertiaTensor = new Vector3(1000, 1000, 1000);
        public Vector3 linearVelocity;
        public Vector3 angularVelocity;
        private Vector3 acceleration;
        private Vector3 angularAcceleration;

        public Vector3 position { get => transform.position; set => transform.position = value; }
        public Quaternion rotation { get => transform.rotation; set => transform.rotation = value; }

        public void AddForce(Vector3 force, ForceMode mode)
        {
            if (mode == ForceMode.Acceleration) acceleration += force;
            else if (mode == ForceMode.Force) acceleration += force / mass;
            else linearVelocity += force / mass;
        }

        public void AddTorque(Vector3 torque, ForceMode mode)
        {
            Vector3 angular = new Vector3(torque.x / inertiaTensor.x, torque.y / inertiaTensor.y, torque.z / inertiaTensor.z);
            if (mode == ForceMode.Impulse) angularVelocity += angular;
            else angularAcceleration += angular;
        }

        public void Step(float delta)
        {
            linearVelocity += acceleration * delta;
            angularVelocity += angularAcceleration * delta;
            linearVelocity *= 1f / (1f + linearDamping * delta);
            angularVelocity *= 1f / (1f + angularDamping * delta);
            transform.position += linearVelocity * delta;
            Quaternion rotation = transform.rotation;
            rotation.yaw += angularVelocity.y * delta;
            transform.rotation = rotation;
            acceleration = Vector3.zero;
            angularAcceleration = Vector3.zero;
        }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3();
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude < 1e-6f ? zero : this / magnitude;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 operator /(Vector3 a, float b) => a * (1f / b);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 ProjectOnPlane(Vector3 a, Vector3 normal) => a - normal * Dot(a, normal);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static float Angle(Vector3 a, Vector3 b)
        {
            float denominator = a.magnitude * b.magnitude;
            return denominator < 1e-9f ? 0 : MathF.Acos(Math.Clamp(Dot(a, b) / denominator, -1f, 1f)) * Mathf.Rad2Deg;
        }
    }

    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f;
        public static float Clamp(float v, float min, float max) => Math.Clamp(v, min, max);
        public static float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Abs(float a) => Math.Abs(a);
        public static float Sign(float a) => a >= 0 ? 1f : -1f;
    }

    public static class Time
    {
        public static float fixedDeltaTime = 0.02f;
    }
}
