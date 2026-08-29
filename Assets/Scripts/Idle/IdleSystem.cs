using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class IdleSystem : MonoBehaviour
{
    [SerializeField] private float offlineEarningRate = 100f; // coins per minute offline
    [SerializeField] private float maxOfflineEarningDuration = 480f; // 8 hours

    private PlayerManager playerManager;
    private float lastActiveTime;
    private bool calculatePending = false;

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
        lastActiveTime = Time.time;
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            // App is paused - save current time
            PlayerPrefs.SetFloat("LastActiveTime", System.DateTime.Now.Ticks);
            Debug.Log("[IdleSystem] App paused, time saved");
        }
        else
        {
            // App is resumed - calculate offline earnings
            CalculateOfflineEarnings();
        }
    }

    private void CalculateOfflineEarnings()
    {
        if (!PlayerPrefs.HasKey("LastActiveTime")) return;

        long lastActiveTicks = long.Parse(PlayerPrefs.GetString("LastActiveTime", "0"));
        System.DateTime lastActiveDateTime = new System.DateTime(lastActiveTicks);
        System.TimeSpan offlineTime = System.DateTime.Now - lastActiveDateTime;

        float offlineMinutes = (float)offlineTime.TotalMinutes;
        offlineMinutes = Mathf.Min(offlineMinutes, maxOfflineEarningDuration);

        int earningsAmount = (int)(offlineMinutes * offlineEarningRate);
        playerManager.AddCurrency(earningsAmount);

        Debug.Log($"[IdleSystem] Offline for {offlineMinutes}m, earned {earningsAmount} coins");
    }
}
