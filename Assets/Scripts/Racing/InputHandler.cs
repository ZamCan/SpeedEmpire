using UnityEngine;

public class InputHandler : MonoBehaviour
{
    private float acceleration = 0f;
    private float steering = 0f;
    private bool nitroPressed = false;

    private void Update()
    {
        // Mobile input (touch)
        if (Input.touchCount > 0)
        {
            HandleTouchInput();
        }
        // Keyboard input (for testing)
        else
        {
            HandleKeyboardInput();
        }
    }

    private void HandleKeyboardInput()
    {
        acceleration = Input.GetAxis("Vertical");
        steering = Input.GetAxis("Horizontal");
        nitroPressed = Input.GetKey(KeyCode.Space);
    }

    private void HandleTouchInput()
    {
        Touch touch = Input.GetTouch(0);
        float screenWidth = Screen.width;
        float screenHeight = Screen.height;

        // Left side = steering, Right side = acceleration
        if (touch.position.x < screenWidth / 2)
        {
            // Steering (left half)
            steering = (touch.position.x - (screenWidth / 4)) / (screenWidth / 4);
            steering = Mathf.Clamp(steering, -1f, 1f);
        }
        else
        {
            // Acceleration (right half)
            acceleration = (touch.position.y - (screenHeight / 2)) / (screenHeight / 2);
            acceleration = Mathf.Clamp(acceleration, -1f, 1f);
        }

        // Nitro button (double tap or specific area)
        if (touch.phase == TouchPhase.Began && touch.position.y > screenHeight * 0.8f)
        {
            nitroPressed = true;
        }
    }

    public float GetAcceleration() => acceleration;
    public float GetSteering() => steering;
    public bool GetNitroInput() => nitroPressed;
}
