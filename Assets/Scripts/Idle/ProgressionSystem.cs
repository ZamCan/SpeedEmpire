using UnityEngine;
using System;

public class ProgressionSystem : MonoBehaviour
{
    [SerializeField] private int baseExpPerRace = 100;
    [SerializeField] private float expMultiplierPerLevel = 1.1f;
    [SerializeField] private int baseExpForLevelUp = 500;

    private PlayerManager playerManager;
    private int currentLevel = 1;
    private int currentExp = 0;
    private int expForNextLevel = 0;

    public event Action<int> OnLevelUp;
    public event Action<int> OnExpGained;

    private void Start()
    {
        playerManager = GameManager.Instance.GetPlayerManager();
        CalculateExpForNextLevel();
    }

    public void AddExperience(int amount)
    {
        currentExp += amount;
        OnExpGained?.Invoke(currentExp);
        Debug.Log($"[ProgressionSystem] Added {amount} exp. Total: {currentExp}/{expForNextLevel}");

        while (currentExp >= expForNextLevel)
        {
            LevelUp();
        }
    }

    private void LevelUp()
    {
        currentLevel++;
        currentExp -= expForNextLevel;
        CalculateExpForNextLevel();

        PlayerData playerData = playerManager.GetPlayerData();
        playerData.level = currentLevel;
        playerManager.SavePlayerData();

        Debug.Log($"[ProgressionSystem] Level up! New level: {currentLevel}");
        OnLevelUp?.Invoke(currentLevel);
    }

    private void CalculateExpForNextLevel()
    {
        expForNextLevel = (int)(baseExpForLevelUp * Mathf.Pow(expMultiplierPerLevel, currentLevel - 1));
    }

    public void OnRaceCompleted(bool won, float raceTime)
    {
        if (!won) return;

        int baseReward = baseExpPerRace;
        float timeBonus = Mathf.Max(0, 1f - (raceTime / 300f)); // Bonus for faster races
        int totalExp = (int)(baseReward * (1 + timeBonus));

        AddExperience(totalExp);
    }

    public int GetCurrentLevel() => currentLevel;
    public int GetCurrentExp() => currentExp;
    public int GetExpForNextLevel() => expForNextLevel;
    public float GetExpPercentage() => (float)currentExp / expForNextLevel;
}
