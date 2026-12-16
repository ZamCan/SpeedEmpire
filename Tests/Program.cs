using SpeedEmpire;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

var progress = new Progress();
Check(!progress.SelectOrBuyCar(1), "A car cannot be bought without enough credits.");
Check(progress.credits == 0 && progress.selectedCar == 0, "A failed purchase must not change progress.");
Check(progress.FinishRace(1, 0) == 400 && progress.unlockedTrack == 1, "Winning unlocks the next track and pays its reward.");
Check(progress.FinishRace(4, 1) == 175 && progress.unlockedTrack == 1, "A loss pays credits but does not unlock a track.");
Check(progress.BuyUpgrade() && progress.upgrade == 1 && progress.credits == 325, "The upgrade must deduct its price.");
Check(!progress.BuyUpgrade() && progress.upgrade == 1, "An unaffordable upgrade must fail.");
progress.credits = 900;
Check(progress.SelectOrBuyCar(1) && progress.selectedCar == 1 && progress.credits == 0, "Buying a car unlocks and selects it.");
Check(progress.SelectOrBuyCar(0) && progress.SelectOrBuyCar(1) && progress.credits == 0, "Owned cars can be reselected for free.");
progress.upgrade = GameRules.MaxUpgrade;
Check(!progress.BuyUpgrade(), "An upgrade cannot exceed its maximum level.");
progress.unlockedTrack = 99;
progress.selectedCar = 2;
progress.credits = -1;
progress.Normalize();
Check(progress.unlockedTrack == 2 && progress.selectedCar == 0 && progress.credits == 0, "Saved values must be normalized.");
progress.credits = int.MaxValue;
progress.FinishRace(1, 2);
Check(progress.credits == int.MaxValue && progress.unlockedTrack == 2, "Rewards and unlocks must not overflow.");
bool rejected = false;
try { new Progress().FinishRace(1, 2); }
catch (ArgumentOutOfRangeException) { rejected = true; }
Check(rejected, "Locked races cannot award progress.");
Check(GameRules.ImpactDamage(0, 90) == 0, "A stationary car cannot take collision damage.");
Check(GameRules.ImpactDamage(12, 90) < GameRules.WreckDamageThreshold, "A normal-speed barrier impact should deflect, not wreck.");
Check(GameRules.ImpactDamage(30, 0) == 0, "A glancing rail scrape should not cause a heavy wreck.");
Check(GameRules.ShouldWreck(25, 80, GameRules.ImpactDamage(25, 80)), "A fast, near-perpendicular barrier impact should wreck the car.");
Check(!GameRules.ShouldWreck(12, 90, GameRules.ImpactDamage(12, 90)), "An ordinary perpendicular impact should only turn or damage the car.");
Check(GameRules.WaterRecoverySeconds > 0 && GameRules.WreckRecoverySeconds > 0, "Water and wreck recovery must have finite timers.");
for (int track = 0; track < GameRules.TrackCount; track++)
{
    Check(GameRules.RoadCenter(0, track) == 0, "Each road starts at the grid.");
    Check(GameRules.RoadHeight(0, track) == 0, "Each road starts at ground level.");
    for (int z = 0; z < 2200; z += 5)
    {
        Check(Math.Abs(GameRules.RoadCenter(z + 5, track) - GameRules.RoadCenter(z, track)) < 2, "Road curves must remain driveable.");
        float height = GameRules.RoadHeight(z, track);
        float next = GameRules.RoadHeight(z + 5, track);
        Check(float.IsFinite(height) && height >= 0 && Math.Abs(next - height) / 5 < 0.04f,
            "Road elevation must be finite, above sea level, and within a 4% grade.");
        float leftBank = GameRules.RoadBankSlope(z, track);
        float rightBank = GameRules.RoadBankSlope(z, track);
        Check(Math.Abs(leftBank) < 0.13f && Math.Abs(leftBank - rightBank) < 1e-6,
            "Road bank must stay below 7.5 degrees and be symmetric.");
        float leftShoulder = GameRules.RoadSurfaceHeight(z, -GameRules.RoadHalfWidth, track);
        float rightShoulder = GameRules.RoadSurfaceHeight(z, GameRules.RoadHalfWidth, track);
        Check(Math.Abs(leftShoulder - rightShoulder) < 2.3f,
            "Road bank must not create extreme crossfall.");
        Check(Math.Abs(GameRules.TerrainHeight(z, GameRules.RoadHalfWidth + GameRules.ShoulderWidth, track)
            - (height - 0.025f)) < 1e-5,
            "The terrain must meet the road shoulder without a gap.");
        Check(Math.Abs(GameRules.RoadSurfaceHeight(z, GameRules.RoadHalfWidth + GameRules.ShoulderWidth, track)
            - height) < 1e-5, "The road bank must transition smoothly to the shoulder.");
        for (int side = -1; side <= 1; side += 2)
            Check(float.IsFinite(GameRules.TerrainHeight(z, side * 180f, track)), "Distant terrain must have finite elevation.");
        if (track == 0)
            Check(height > GameRules.CoastalWaterLevel, "The coastal road must remain above the water surface.");
    }
}
Console.WriteLine("All progression, track, and collision checks passed.");
