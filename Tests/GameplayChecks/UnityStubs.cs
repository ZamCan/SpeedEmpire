using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string name) { } }
    [AttributeUsage(AttributeTargets.Class)] public class RequireComponent : Attribute { public RequireComponent(Type type) { } }

    public class MonoBehaviour
    {
        private readonly Dictionary<Type, object> components = new Dictionary<Type, object>();
        public Transform transform = new Transform();
        public bool enabled = true;
        public void AddTestComponent<T>(T component) => components[typeof(T)] = component;
        public T GetComponent<T>() where T : class => components.TryGetValue(typeof(T), out object value) ? (T)value : null;
    }

    public class Transform
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 forward = new Vector3(0, 0, 1);
        public float wheelRotation;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public void Rotate(Vector3 axis, float angle, Space space) { wheelRotation += angle; }
    }
    public enum Space { Self }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
    }

    public struct Rect
    {
        public float xMin, yMin, xMax, yMax;
        public Rect(float x, float y, float width, float height)
        {
            xMin = x; yMin = y; xMax = x + width; yMax = y + height;
        }
        public static bool operator ==(Rect a, Rect b) => a.xMin == b.xMin && a.yMin == b.yMin && a.xMax == b.xMax && a.yMax == b.yMax;
        public static bool operator !=(Rect a, Rect b) => !(a == b);
        public override bool Equals(object obj) => obj is Rect rect && this == rect;
        public override int GetHashCode() => HashCode.Combine(xMin, yMin, xMax, yMax);
    }

    public class RectTransform
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax;
    }

    public static class Screen
    {
        public static int width, height;
        public static Rect safeArea;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 v, float n) => new Vector3(v.x * n, v.y * n, v.z * n);
        public static Vector3 operator /(Vector3 v, float n) => new Vector3(v.x / n, v.y / n, v.z / n);
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    }

    public struct Quaternion
    {
        public float yaw;
        public static Quaternion identity => new Quaternion();
        public static Quaternion Euler(float x, float y, float z) => new Quaternion { yaw = y };
        public static Quaternion LookRotation(Vector3 forward) =>
            Euler(0f, MathF.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 0f);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion { yaw = a.yaw + b.yaw };
    }

    public enum RigidbodyConstraints { FreezePositionY = 1, FreezeRotationX = 2, FreezeRotationZ = 4 }
    public enum RigidbodyInterpolation { Interpolate }
    public class Rigidbody
    {
        public float drag, angularDrag;
        public bool isKinematic, useGravity;
        public RigidbodyConstraints constraints;
        public RigidbodyInterpolation interpolation;
        public Vector3 velocity, angularVelocity, position;
        public Quaternion rotation;
        public void MovePosition(Vector3 p) => position = p;
        public void MoveRotation(Quaternion q) => rotation = q;
    }
    public class Collider
    {
        public CarController car;
        public RivalDriver rival;
        public Rigidbody attachedRigidbody;
        public T GetComponentInParent<T>() where T : class => car as T ?? rival as T;
    }
    public class Collision { public Vector3 relativeVelocity; }
    public class ParticleSystem { public void Play() { } public void Stop() { } }
    public static class Time { public static float fixedDeltaTime = 0.02f; public static float deltaTime = 0.02f; public static float unscaledDeltaTime = 0.02f; public static float timeScale = 1f; }
    public static class Debug { public static void Log(object value) { } public static void LogError(object value) { } public static void LogWarning(object value) { } }
    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        public static int SaveCount;
        public static bool HasKey(string key) => Values.ContainsKey(key);
        public static string GetString(string key) => Values.TryGetValue(key, out string value) ? value : "";
        public static void SetString(string key, string value) => Values[key] = value;
        public static void Save() => SaveCount++;
        public static void DeleteAll() { Values.Clear(); SaveCount = 0; }
    }

    public static class JsonUtility
    {
        private static readonly System.Text.Json.JsonSerializerOptions Options =
            new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        public static string ToJson<T>(T value) => System.Text.Json.JsonSerializer.Serialize(value, Options);
        public static T FromJson<T>(string value)
        {
            try { return System.Text.Json.JsonSerializer.Deserialize<T>(value, Options); }
            catch (System.Text.Json.JsonException error) { throw new ArgumentException("Invalid JSON", error); }
        }
    }

    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f;
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Abs(float x) => MathF.Abs(x);
        public static float Clamp(float x, float a, float b) => Math.Clamp(x, a, b);
        public static float Clamp01(float x) => Clamp(x, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => Clamp01((v - a) / (b - a));
        public static float MoveTowards(float a, float b, float delta) => MathF.Abs(b - a) <= delta ? b : a + MathF.Sign(b - a) * delta;
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static float Repeat(float v, float length) => v - MathF.Floor(v / length) * length;
    }

    public enum KeyCode { W, UpArrow, S, DownArrow, A, LeftArrow, D, RightArrow, Space }
    public static class Input
    {
        public static readonly HashSet<KeyCode> Pressed = new HashSet<KeyCode>();
        public static bool GetKey(KeyCode key) => Pressed.Contains(key);
    }
}

namespace UnityEngine.EventSystems
{
    public class PointerEventData { public int pointerId; }
    public interface IPointerDownHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerExitHandler { void OnPointerExit(PointerEventData e); }
}

public class GameManager
{
    public static GameManager Instance { get; set; }
    private readonly PlayerManager player = new PlayerManager();
    public GameManager() { player.Initialize(); }
    public void InitializeGame() { }
    public PlayerManager GetPlayerManager() => player;
}
