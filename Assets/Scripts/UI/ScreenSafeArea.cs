using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class ScreenSafeArea : MonoBehaviour
{
    private RectTransform rectTransform;
    private Rect previousArea;
    private int previousWidth;
    private int previousHeight;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        Rect area = Screen.safeArea;
        if (area != previousArea || Screen.width != previousWidth || Screen.height != previousHeight)
            Refresh();
    }

    public void Refresh()
    {
        int width = Screen.width;
        int height = Screen.height;
        if (width <= 0 || height <= 0) return;
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        Rect area = Screen.safeArea;
        float left = Mathf.Clamp01(area.xMin / width);
        float bottom = Mathf.Clamp01(area.yMin / height);
        float right = Mathf.Clamp01(area.xMax / width);
        float top = Mathf.Clamp01(area.yMax / height);
        if (right <= left || top <= bottom)
        {
            Debug.LogWarning("[ScreenSafeArea] Invalid safe area; using the full screen.");
            left = bottom = 0f;
            right = top = 1f;
        }

        rectTransform.anchorMin = new Vector2(left, bottom);
        rectTransform.anchorMax = new Vector2(right, top);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        previousArea = area;
        previousWidth = width;
        previousHeight = height;
    }
}
