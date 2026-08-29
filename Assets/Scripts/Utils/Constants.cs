using UnityEngine;

public static class GameConstants
{
    // Game Settings
    public const int MAX_CARS = 20;
    public const int MAX_TRACKS = 10;
    public const int LAPS_TO_WIN = 3;
    public const float RACE_TIMEOUT = 300f; // 5 minutes

    // Currency
    public const int STARTING_COINS = 5000;
    public const int STARTING_GEMS = 100;
    public const int DAILY_BONUS = 500;

    // Monetization
    public const int MIN_LEVEL_FOR_PREMIUM = 5;
    public const float AD_FREQUENCY = 0.3f; // Show ad 30% of the time

    // UI
    public const float UI_ANIMATION_DURATION = 0.3f;
    public const float POPUP_FADE_DURATION = 0.2f;

    // Performance
    public const int TARGET_FPS = 60;
    public const float FIXED_TIMESTEP = 0.016f; // 60 FPS

    // Cloud Save
    public const int CLOUD_SAVE_INTERVAL = 300; // Save every 5 minutes
}
