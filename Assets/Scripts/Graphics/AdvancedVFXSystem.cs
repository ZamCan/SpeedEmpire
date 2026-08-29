using UnityEngine;
using System.Collections;

public class AdvancedVFXSystem : MonoBehaviour
{
    [Header("Particle System References")]
    [SerializeField] private ParticleSystem nitroTrailPrefab;
    [SerializeField] private ParticleSystem driftSmokePrefab;
    [SerializeField] private ParticleSystem collisionImpactPrefab;
    [SerializeField] private ParticleSystem speedLinePrefab;

    [Header("Visual Settings")]
    [SerializeField] private float particleDensityMultiplier = 1f;
    [SerializeField] private bool enableAdvancedLighting = true;

    private CarController targetCar;
    private ParticleSystem activeNitroEffect;

    private void Start()
    {
        targetCar = GetComponentInParent<CarController>();
        Debug.Log("[AdvancedVFXSystem] Initialized");
    }

    public void PlayNitroEffect(Transform carTransform)
    {
        if (activeNitroEffect != null)
            return;

        activeNitroEffect = Instantiate(nitroTrailPrefab, carTransform.position, Quaternion.identity);
        activeNitroEffect.Play();
    }

    public void StopNitroEffect()
    {
        if (activeNitroEffect != null)
        {
            activeNitroEffect.Stop();
            Destroy(activeNitroEffect.gameObject, 2f);
            activeNitroEffect = null;
        }
    }

    public void PlayDriftEffect(Vector3 position)
    {
        ParticleSystem driftEffect = Instantiate(driftSmokePrefab, position, Quaternion.identity);
        driftEffect.Play();
        Destroy(driftEffect.gameObject, 3f);
    }

    public void PlayCollisionEffect(Vector3 position, Vector3 normal)
    {
        ParticleSystem collisionEffect = Instantiate(collisionImpactPrefab, position, Quaternion.LookRotation(normal));
        collisionEffect.Play();
        Destroy(collisionEffect.gameObject, 2f);
    }

    public void PlaySpeedLines(Transform carTransform, float speedRatio)
    {
        if (speedRatio < 0.6f) return;

        ParticleSystem speedLines = Instantiate(speedLinePrefab, carTransform.position, Quaternion.identity);
        var emission = speedLines.emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(speedRatio * 100f);
        speedLines.Play();
        Destroy(speedLines.gameObject, 1f);
    }

    public void ConfigureParticleQuality(int qualityLevel)
    {
        particleDensityMultiplier = qualityLevel switch
        {
            0 => 0.3f, // Low
            1 => 0.6f, // Medium
            2 => 0.8f, // High
            _ => 1.0f, // Ultra
        };
    }
}
