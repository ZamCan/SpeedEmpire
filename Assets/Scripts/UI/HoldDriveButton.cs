using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoldDriveButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private static bool left;
    private static bool right;
    private static bool throttle;
    private static bool brake;
    private static bool nitro;
    private static int resetGeneration;

    private float buttonSteering;
    private bool buttonThrottle;
    private bool buttonBrake;
    private bool buttonNitro;
    private readonly HashSet<int> pointers = new HashSet<int>();
    private int pointerGeneration;

    public static void ResetAll()
    {
        left = false;
        right = false;
        throttle = false;
        brake = false;
        nitro = false;
        unchecked { resetGeneration++; }
        InputHandler.ClearTouchInput();
    }

    public void Configure(float steer, bool accelerate, bool boost, bool decelerate = false)
    {
        buttonSteering = steer;
        buttonThrottle = accelerate;
        buttonNitro = boost;
        buttonBrake = decelerate;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        SynchronizeReset();
        pointers.Add(eventData.pointerId);
        Apply();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        SynchronizeReset();
        pointers.Remove(eventData.pointerId);
        Apply();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SynchronizeReset();
        pointers.Remove(eventData.pointerId);
        Apply();
    }

    private void Apply()
    {
        bool held = pointers.Count > 0;
        if (buttonSteering < 0f) left = held;
        if (buttonSteering > 0f) right = held;
        if (buttonThrottle) throttle = held;
        if (buttonBrake) brake = held;
        if (buttonNitro) nitro = held;
        InputHandler.SetTouchInput((throttle ? 1f : 0f) - (brake ? 1f : 0f),
            (right ? 1f : 0f) - (left ? 1f : 0f), nitro);
    }

    private void OnDisable()
    {
        SynchronizeReset();
        pointers.Clear();
        Apply();
    }

    private void SynchronizeReset()
    {
        if (pointerGeneration == resetGeneration) return;
        pointers.Clear();
        pointerGeneration = resetGeneration;
    }
}
