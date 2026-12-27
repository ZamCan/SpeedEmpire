using UnityEngine;

public class InputHandler : MonoBehaviour
{
    private static float touchAcceleration;
    private static float touchSteering;
    private static bool touchNitro;
    private float acceleration;
    private float steering;
    private bool nitroPressed;
    private bool autoThrottle;

    private void Update()
    {
        bool brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        bool throttle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        if (brake || touchAcceleration < 0f)
            acceleration = -1f;
        else if (autoThrottle)
            acceleration = 1f;
        else if (Mathf.Abs(touchAcceleration) > 0.01f)
            acceleration = touchAcceleration;
        else
            acceleration = throttle ? 1f : 0f;
        steering = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
            - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        steering = Mathf.Abs(touchSteering) > Mathf.Abs(steering) ? touchSteering : steering;
        nitroPressed = Input.GetKey(KeyCode.Space) || touchNitro;
    }

    public void SetAutoThrottle(bool enabled)
    {
        autoThrottle = enabled;
        acceleration = enabled ? 1f : 0f;
        steering = 0f;
        nitroPressed = false;
    }

    public static void SetTouchInput(float throttle, float steer, bool nitro)
    {
        touchAcceleration = Mathf.Clamp(throttle, -1f, 1f);
        touchSteering = Mathf.Clamp(steer, -1f, 1f);
        touchNitro = nitro;
    }

    public static void ClearTouchInput() => SetTouchInput(0f, 0f, false);
    public float GetAcceleration() => acceleration;
    public float GetSteering() => steering;
    public bool GetNitroInput() => nitroPressed;
}
