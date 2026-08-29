using UnityEngine;
using GoogleMobileAds.Api;
using System;

public class AdManager : MonoBehaviour
{
    private BannerView bannerView;
    private InterstitialAd interstitialAd;
    private RewardedAd rewardedAd;

    private string bannerAdUnitId = "ca-app-pub-xxxxxxxxxxxxxxxx/yyyyyyyyyyyyyy"; // Replace with your ad unit ID
    private string interstitialAdUnitId = "ca-app-pub-xxxxxxxxxxxxxxxx/yyyyyyyyyyyyyy";
    private string rewardedAdUnitId = "ca-app-pub-xxxxxxxxxxxxxxxx/yyyyyyyyyyyyyy";

    private bool adsInitialized = false;

    public event Action OnRewardedAdClosed;
    public event Action<bool> OnRewardedAdCompleted; // true = completed, false = skipped

    public void Initialize()
    {
        Debug.Log("[AdManager] Initializing Google Mobile Ads SDK...");
        MobileAds.Initialize((InitializationStatus initStatus) => {
            Debug.Log("[AdManager] Mobile Ads SDK initialized");
            adsInitialized = true;
            LoadBannerAd();
            LoadInterstitialAd();
            LoadRewardedAd();
        });
    }

    private void LoadBannerAd()
    {
        if (!adsInitialized) return;

        bannerView = new BannerView(bannerAdUnitId, AdSize.Banner, AdPosition.Bottom);

        bannerView.OnBannerAdLoaded += () => {
            Debug.Log("[AdManager] Banner ad loaded");
        };

        bannerView.OnBannerAdLoadFailed += (LoadAdError error) => {
            Debug.LogWarning($"[AdManager] Banner ad failed to load: {error}");
        };

        AdRequest request = new AdRequest();
        bannerView.LoadAd(request);
    }

    private void LoadInterstitialAd()
    {
        if (!adsInitialized) return;

        AdRequest request = new AdRequest();

        InterstitialAd.Load(interstitialAdUnitId, request, (InterstitialAd ad, LoadAdError error) => {
            if (error != null || ad == null)
            {
                Debug.LogWarning($"[AdManager] Interstitial ad failed to load: {error}");
                return;
            }

            interstitialAd = ad;
            Debug.Log("[AdManager] Interstitial ad loaded");

            interstitialAd.OnAdFullScreenContentClosed += () => {
                Debug.Log("[AdManager] Interstitial ad closed");
                LoadInterstitialAd(); // Reload for next time
            };
        });
    }

    private void LoadRewardedAd()
    {
        if (!adsInitialized) return;

        AdRequest request = new AdRequest();

        RewardedAd.Load(rewardedAdUnitId, request, (RewardedAd ad, LoadAdError error) => {
            if (error != null || ad == null)
            {
                Debug.LogWarning($"[AdManager] Rewarded ad failed to load: {error}");
                return;
            }

            rewardedAd = ad;
            Debug.Log("[AdManager] Rewarded ad loaded");

            rewardedAd.OnAdFullScreenContentClosed += () => {
                Debug.Log("[AdManager] Rewarded ad closed");
                OnRewardedAdClosed?.Invoke();
                LoadRewardedAd(); // Reload for next time
            };
        });
    }

    public void ShowBannerAd()
    {
        if (bannerView != null)
            bannerView.Show();
    }

    public void HideBannerAd()
    {
        if (bannerView != null)
            bannerView.Hide();
    }

    public void ShowInterstitialAd()
    {
        if (interstitialAd != null && interstitialAd.CanShowAd())
        {
            interstitialAd.Show();
        }
        else
        {
            Debug.LogWarning("[AdManager] Interstitial ad not ready");
        }
    }

    public void ShowRewardedAd()
    {
        if (rewardedAd != null && rewardedAd.CanShowAd())
        {
            rewardedAd.Show((Reward reward) => {
                Debug.Log($"[AdManager] User earned reward: {reward.Amount} {reward.Type}");
                OnRewardedAdCompleted?.Invoke(true);
            });
        }
        else
        {
            Debug.LogWarning("[AdManager] Rewarded ad not ready");
        }
    }

    public bool IsAdsInitialized() => adsInitialized;
}
