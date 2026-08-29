using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public class GraphicsOptimization : MonoBehaviour
{
    [Header("Graphics Settings")]
    [SerializeField] private bool enablePostProcessing = true;
    [SerializeField] private bool enableDynamicResolution = true;
    [SerializeField] private float targetFrameRate = 60f;

    [Header("Post-Processing")]
    [SerializeField] private PostProcessVolume postProcessVolume;
    [SerializeField] private bool useBloom = true;
    [SerializeField] private bool useAmbientOcclusion = true;
    [SerializeField] private bool useMotionBlur = false;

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

        // Configure post-processing
        if (enablePostProcessing && postProcessVolume != null)
        {
            ConfigurePostProcessing();
        }

        Debug.Log("[GraphicsOptimization] Mobile graphics optimized");
    }

    private void ConfigurePostProcessing()
    {
        // Get post-processing profile
        var profile = postProcessVolume.profile;

        // Bloom settings for glassmorphic effect
        if (profile.TryGetSettings(out Bloom bloom))
        {
            bloom.enabled.value = useBloom;
            bloom.intensity.value = 0.5f;
        }

        // Ambient Occlusion for depth
        if (profile.TryGetSettings(out AmbientOcclusion ao))
        {
            ao.enabled.value = useAmbientOcclusion;
            ao.intensity.value = 0.3f;
        }

        // Disable motion blur for performance
        if (profile.TryGetSettings(out MotionBlur mb))
        {
            mb.enabled.value = useMotionBlur;
        }

        Debug.Log("[GraphicsOptimization] Post-processing configured");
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
        if (postProcessVolume != null)
            postProcessVolume.enabled = enabled;
    }
}
