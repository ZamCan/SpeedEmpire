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
    for (int z = 0; z < 2200; z += 5)
        Check(Math.Abs(GameRules.RoadCenter(z + 5, track) - GameRules.RoadCenter(z, track)) < 2, "Road curves must remain driveable.");
}
Console.WriteLine("All progression, track, and collision checks passed.");
