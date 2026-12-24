using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

internal static class Program
{
    private static void Call(object instance, string method, params object[] args) =>
        instance.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(instance, args);

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Main()
    {
        CarBodyGeometry.Build(out CarBodyGeometry.Point[] bodyVertices, out int[] bodyTriangles);
        Check(bodyVertices.Length == 24 && bodyTriangles.Length == 132,
            "The sports car body must have a complete closed shell.");
        var edges = new Dictionary<(int, int), int>();
        for (int i = 0; i < bodyTriangles.Length; i += 3)
        {
            int a = bodyTriangles[i], b = bodyTriangles[i + 1], c = bodyTriangles[i + 2];
            Check(a >= 0 && b >= 0 && c >= 0 && a < bodyVertices.Length
                && b < bodyVertices.Length && c < bodyVertices.Length, "Car mesh indices must be valid.");
            var u = new Vector3(bodyVertices[b].X - bodyVertices[a].X,
                bodyVertices[b].Y - bodyVertices[a].Y, bodyVertices[b].Z - bodyVertices[a].Z);
            var v = new Vector3(bodyVertices[c].X - bodyVertices[a].X,
                bodyVertices[c].Y - bodyVertices[a].Y, bodyVertices[c].Z - bodyVertices[a].Z);
            Check(Vector3.Cross(u, v).magnitude > 0.001f, "Car body triangles must not be degenerate.");
            foreach (var edge in new[] { (a, b), (b, c), (c, a) })
            {
                var key = edge.Item1 < edge.Item2 ? edge : (edge.Item2, edge.Item1);
                int direction = edge.Item1 < edge.Item2 ? 1 : -1;
                edges.TryGetValue(key, out int sum);
                edges[key] = sum + direction;
            }
        }
        foreach (int balance in edges.Values)
            Check(balance == 0, "Car body mesh must be closed with consistent triangle winding.");

        var visuals = new WheelVisuals();
        var wheels = new[] { new Transform(), new Transform() };
        visuals.Initialize(wheels, 0.5f);
        visuals.transform.position = new Vector3(0f, 0f, 1f);
        Call(visuals, "LateUpdate");
        Check(Math.Abs(wheels[0].wheelRotation - 2f * Mathf.Rad2Deg) < 0.01f
            && wheels[0].wheelRotation == wheels[1].wheelRotation,
            "Wheel rotation must follow distance traveled and wheel radius.");
        visuals.transform.position = new Vector3(0f, 0f, 50f);
        Call(visuals, "LateUpdate");
        Check(Math.Abs(wheels[0].wheelRotation - 2f * Mathf.Rad2Deg) < 0.01f,
            "A respawn must not spin wheels as if driven.");
        var input = new InputHandler();
        var body = new Rigidbody();
        var car = new CarController();
        car.AddTestComponent(body);
        car.AddTestComponent(input);
        Call(car, "Start");

        Input.Pressed.Add(KeyCode.W);
        for (int i = 0; i < 120; i++) { Call(input, "Update"); Call(car, "FixedUpdate"); }
        Check(car.GetCurrentSpeed() >= 189, "Car must reach its normal speed.");
        Input.Pressed.Add(KeyCode.Space);
        for (int i = 0; i < 160; i++) { Call(input, "Update"); Call(car, "FixedUpdate"); }
        Check(car.IsNitroActive() && car.GetCurrentSpeed() > 200 && car.GetNitroAmount() < 0.2f,
            "Nitro must increase speed and drain while held.");
        for (int i = 0; i < 25; i++) { Call(input, "Update"); Call(car, "FixedUpdate"); }
        Check(!car.IsNitroActive(), "Holding nitro must not prevent expiration.");
        Input.Pressed.Clear();
        Input.Pressed.Add(KeyCode.S);
        Input.Pressed.Add(KeyCode.D);
        Call(input, "Update");
        float yaw = body.rotation.yaw;
        Call(car, "FixedUpdate");
        Check(body.rotation.yaw > yaw, "Braking must not reverse steering.");

        Input.Pressed.Clear();
        var throttle = new HoldDriveButton();
        throttle.Configure(0, true, false);
        var first = new PointerEventData { pointerId = 1 };
        var second = new PointerEventData { pointerId = 2 };
        throttle.OnPointerDown(first);
        throttle.OnPointerDown(second);
        throttle.OnPointerUp(first);
        Call(input, "Update");
        Check(input.GetAcceleration() == 1, "Releasing one finger must not cancel another.");
        HoldDriveButton.ResetAll();
        throttle.OnPointerDown(first);
        throttle.OnPointerUp(first);
        Call(input, "Update");
        Check(input.GetAcceleration() == 0, "A reset must discard stale touches.");
        var brake = new HoldDriveButton();
        brake.Configure(0, false, false, true);
        brake.OnPointerDown(first);
        Call(input, "Update");
        Check(input.GetAcceleration() == -1, "Touch brake must apply negative acceleration.");
        brake.OnPointerUp(first);

        var area = new ScreenSafeArea();
        var rect = new RectTransform();
        area.AddTestComponent(rect);
        Screen.width = 2000;
        Screen.height = 1000;
        Screen.safeArea = new Rect(100, 50, 1800, 900);
        area.Refresh();
        Check(Math.Abs(rect.anchorMin.x - 0.05f) < 0.001f && Math.Abs(rect.anchorMax.y - 0.95f) < 0.001f,
            "HUD anchors must account for screen insets.");
        Screen.safeArea = new Rect(0, 0, 0, 0);
        Call(area, "Update");
        Check(rect.anchorMin.x == 0 && rect.anchorMax.x == 1 && rect.anchorMax.y == 1,
            "Invalid safe area must fall back to the full screen.");

        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetString("PlayerDataJSON", "{invalid");
        var profile = new PlayerManager();
        profile.Initialize();
        Check(PlayerPrefs.GetString("PlayerDataCorruptJSON") == "{invalid",
            "Corrupt profile data must be retained for recovery.");
        Check(profile.GetPlayerData().coins == 5000 && profile.IsCarUnlocked(0),
            "A corrupt profile must not prevent startup.");
        int saveCount = PlayerPrefs.SaveCount;
        Check(profile.TrySelectOrPurchaseCar(1, 2000), "Affordable cars must be purchasable.");
        Check(profile.GetPlayerData().coins == 3000 && profile.IsCarUnlocked(1)
            && profile.GetPlayerData().selectedCar == 1 && PlayerPrefs.SaveCount == saveCount + 1,
            "Purchase, ownership and selection must be saved together.");
        Check(!profile.TrySelectOrPurchaseCar(2, 4000) && profile.GetPlayerData().coins == 3000,
            "Insufficient funds must not change the profile.");
        profile.AddCurrency(int.MaxValue);
        Check(profile.GetPlayerData().coins == int.MaxValue, "Currency additions must not overflow.");

        PlayerData data = profile.GetPlayerData();
        long start = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks;
        data.coins = 0;
        data.offlineEarningUtc = false;
        data.lastOfflineEarningTime = start - TimeSpan.TicksPerDay;
        Check(profile.ClaimOfflineEarnings(start, 100, 480) == 0 && data.offlineEarningUtc,
            "Legacy local timestamps must be migrated without an incorrect payout.");
        long twoMinutes = start + 2 * TimeSpan.TicksPerMinute;
        int beforeSave = PlayerPrefs.SaveCount;
        Check(profile.ClaimOfflineEarnings(twoMinutes, 100, 480) == 200
            && data.coins == 200 && PlayerPrefs.SaveCount == beforeSave + 1,
            "Offline earnings and their timestamp must be saved together.");
        Check(profile.ClaimOfflineEarnings(twoMinutes, 100, 480) == 0,
            "The same offline interval must not be paid twice.");
        long later = twoMinutes + 10 * TimeSpan.TicksPerHour;
        Check(profile.ClaimOfflineEarnings(later, 100, 480) == 48000,
            "Offline earnings must be capped at eight hours.");
        Check(profile.ClaimOfflineEarnings(twoMinutes, 100, 480) == 0
            && data.lastOfflineEarningTime == later,
            "A backwards device clock must not allow the same interval to be claimed again.");
        profile.MarkOfflineStart(twoMinutes);
        Check(data.lastOfflineEarningTime == later, "Marking offline must preserve a later timestamp after a clock rollback.");
        data.coins = int.MaxValue - 50;
        Check(profile.ClaimOfflineEarnings(later + TimeSpan.TicksPerMinute, 100, 480) == 50
            && data.coins == int.MaxValue, "Offline earnings must report the actual capped payout.");
        PlayerPrefs.DeleteAll();

        var idleProfile = new PlayerManager();
        idleProfile.Initialize();
        var idle = new IdleSystem();
        idle.Initialize(idleProfile);
        long initialMark = idleProfile.GetPlayerData().lastOfflineEarningTime;
        Call(idle, "OnApplicationPause", false);
        Check(idleProfile.GetPlayerData().lastOfflineEarningTime == initialMark,
            "An unsolicited resume must not pay or reset the offline timer.");
        idleProfile.GetPlayerData().lastOfflineEarningTime = initialMark - TimeSpan.TicksPerMinute;
        int beforeCheckpoint = PlayerPrefs.SaveCount;
        Time.unscaledDeltaTime = 60f;
        Call(idle, "Update");
        Check(idleProfile.GetPlayerData().lastOfflineEarningTime >= initialMark
            && PlayerPrefs.SaveCount == beforeCheckpoint + 1,
            "Foreground play must periodically checkpoint the offline timer.");
        Call(idle, "OnApplicationPause", true);
        long suspendedAt = idleProfile.GetPlayerData().lastOfflineEarningTime;
        Call(idle, "OnApplicationPause", true);
        Call(idle, "Update");
        Call(idle, "OnApplicationQuit");
        Check(idleProfile.GetPlayerData().lastOfflineEarningTime == suspendedAt,
            "Repeated pause notifications must not replace the offline start.");
        Call(idle, "OnApplicationPause", false);
        Check(idle.LastEarnings == 0, "A short suspend must not award a full minute.");
        Time.unscaledDeltaTime = 0.02f;
        PlayerPrefs.DeleteAll();

        var track = new TrackManager();
        track.Configure("Harbor", Vector3.zero, new Transform(), new Transform());
        var race = new RaceManager();
        GameManager.Instance = new GameManager();
        race.Configure(track, car, 2, false);
        Call(race, "Start");
        Check(!race.IsRaceActive(), "The race must not start while the main menu is open.");
        race.FinishRace(true);
        Check(!race.IsRaceFinished(), "An inactive race must not award a result.");
        race.InitializeRace();
        Check(race.GetRemainingTime() == 300 && race.GetNextCheckpoint() == 0,
            "New races must expose the timer and first checkpoint.");
        race.OnCheckpointPassed(1);
        race.OnCheckpointPassed(2);
        race.OnLapCrossFinishLine();
        Check(race.GetCurrentLap() == 0, "Skipping checkpoints must not complete a lap.");
        int savesBeforeWin = PlayerPrefs.SaveCount;
        for (int lap = 0; lap < 2; lap++)
        {
            race.OnCheckpointPassed(0);
            race.OnCheckpointPassed(1);
            race.OnCheckpointPassed(2);
            race.OnLapCrossFinishLine();
        }
        Check(race.IsRaceFinished() && race.WasWon() && GameManager.Instance.GetPlayerManager().GetPlayerData().raceWins == 1,
            "Valid laps must finish once and award a win.");
        Check(PlayerPrefs.SaveCount == savesBeforeWin + 1,
            "Race winnings and win statistics must be saved together.");
        int reward = GameManager.Instance.GetPlayerManager().GetPlayerData().coins;
        race.FinishRace(true);
        Check(reward > 5000 && reward == GameManager.Instance.GetPlayerManager().GetPlayerData().coins,
            "Finishing twice must not pay twice.");
        race.StopRace();
        Check(!race.IsRaceActive() && !race.IsRaceFinished(), "Returning to the menu must leave the race stopped.");
        race.InitializeRace();
        Time.deltaTime = 300f;
        Call(race, "Update");
        Check(race.IsRaceFinished() && !race.WasWon() && race.GetRemainingTime() == 0,
            "The race must time out at the deadline without awarding a win.");
        Time.deltaTime = 0.02f;

        var state = new GameStateManager();
        state.ChangeState(GameStateManager.GameState.InRace);
        state.PauseGame();
        state.PauseGame();
        Check(state.IsPaused() && Time.timeScale == 0, "Pause must freeze the race.");
        state.ResumeGame();
        Check(!state.IsPaused() && Time.timeScale == 1 && state.GetCurrentState() == GameStateManager.GameState.InRace,
            "Resume must return to the active race.");
        state.PauseGame();
        state.ChangeState(GameStateManager.GameState.MainMenu);
        Check(!state.IsPaused(), "Leaving the paused state must clear pause status.");
        Console.WriteLine("Driving, touch, offline earnings, persistence, race lifecycle and pause checks passed.");
    }
}
