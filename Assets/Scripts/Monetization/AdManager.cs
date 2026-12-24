using UnityEngine;
using System;

public class AdManager : MonoBehaviour
{
    public event Action OnRewardedAdClosed;
    public event Action<bool> OnRewardedAdCompleted;

    public void Initialize()
    {
        Debug.Log("[AdManager] Ads are disabled until production ad-unit IDs and an SDK are configured.");
    }

    public void ShowBannerAd() => Debug.LogWarning("[AdManager] No ad SDK is configured.");
    public void HideBannerAd() { }
    public void ShowInterstitialAd() => Debug.LogWarning("[AdManager] No ad SDK is configured.");

    public void ShowRewardedAd()
    {
        Debug.LogWarning("[AdManager] Rewarded ads are unavailable; no reward was granted.");
        OnRewardedAdCompleted?.Invoke(false);
    }

    public bool IsAdsInitialized() => false;
}
