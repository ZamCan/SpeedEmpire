using UnityEngine;

public class GraphicsOptimization : MonoBehaviour
{
    [Header("Graphics Settings")]
    [SerializeField] private bool enablePostProcessing = true;
    [SerializeField] private bool enableDynamicResolution = true;
    [SerializeField] private float targetFrameRate = 60f;

    [Header("LOD Settings")]
    [SerializeField] private int maxLODLevel = 2;
    [SerializeField] private float lodBias = 1f;

    private void Awake()
    {
        OptimizeGraphicsForMobile();
    }

    private void OptimizeGraphicsForMobile()
    {
        // Set target frame rate
        Application.targetFrameRate = (int)targetFrameRate;

        // Disable vsync for better performance
        QualitySettings.vSyncCount = 0;

        // Set LOD bias for mobile
        QualitySettings.lodBias = lodBias;

        // Optimize physics
        Physics.defaultSolverIterations = 6;
        Physics.defaultSolverVelocityIterations = 1;

        // Disable unnecessary features
        QualitySettings.maxQueuedFrames = 1;

        Debug.Log("[GraphicsOptimization] Mobile graphics optimized");
    }

    public void SetGraphicsQuality(int qualityLevel)
    {
        switch (qualityLevel)
        {
            case 0: // Low
                QualitySettings.SetQualityLevel(0);
                EnablePostProcessing(false);
                break;
            case 1: // Medium
                QualitySettings.SetQualityLevel(2);
                EnablePostProcessing(true);
                break;
            case 2: // High
                QualitySettings.SetQualityLevel(3);
                EnablePostProcessing(true);
                break;
            case 3: // Ultra
                QualitySettings.SetQualityLevel(5);
                EnablePostProcessing(true);
                break;
        }
    }

    private void EnablePostProcessing(bool enabled)
    {
        enablePostProcessing = enabled;
    }
}
