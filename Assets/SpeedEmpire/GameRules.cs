using System;

namespace SpeedEmpire
{
    // Kept independent of Unity so progression can be checked without the editor.
    public static class GameRules
    {
        public const int TrackCount = 3;
        public const int CarCount = 3;
        public const int MaxUpgrade = 5;
        public const float WreckDamageThreshold = 100f;
        public const float WreckImpactSpeed = 24f;
        public const float WaterRecoverySeconds = 2.4f;
        public const float WreckRecoverySeconds = 2.8f;
        public const float OffRoadGrip = 0.42f;
        public static readonly string[] TrackNames = { "SUNSET COAST", "CACTUS CANYON", "NEON CITY" };
        public static readonly string[] CarNames = { "COMET", "BOLT", "NOVA" };
        public static readonly int[] CarPrices = { 0, 900, 2200 };

        public static int UpgradeCost(int level)
        {
            return level >= MaxUpgrade ? 0 : 250 + Math.Max(0, level) * 200;
        }

        public static int Reward(int rank, int track)
        {
            return Math.Max(1, 5 - Math.Max(1, Math.Min(4, rank))) * 100
                + Math.Max(0, Math.Min(TrackCount - 1, track)) * 75;
        }

        public static float RoadCenter(float z, int track)
        {
            float fade = Math.Min(1f, Math.Max(0f, z / 150f));
            return (float)(Math.Sin(z * (0.0045 + track * 0.0007)) * 23
                + Math.Sin(z * 0.011) * 5) * fade;
        }

        public static float ImpactDamage(float impactSpeed, float barrierAngle)
        {
            double angle = Math.Max(0, Math.Min(90, barrierAngle)) * Math.PI / 180;
            double closingSpeed = Math.Max(0, impactSpeed - 3);
            return (float)(closingSpeed * closingSpeed * Math.Sin(angle) * 0.22);
        }

        public static bool ShouldWreck(float impactSpeed, float barrierAngle, float totalDamage)
        {
            return totalDamage >= WreckDamageThreshold
                || (impactSpeed >= WreckImpactSpeed && barrierAngle >= 66);
        }
    }

    [Serializable]
    public class Progress
    {
        public int credits;
        public int unlockedTrack;
        public int ownedCars = 1;
        public int selectedCar;
        public int upgrade;
        public int wins;

        public void Normalize()
        {
            credits = Math.Max(0, credits);
            unlockedTrack = Math.Max(0, Math.Min(GameRules.TrackCount - 1, unlockedTrack));
            ownedCars = (ownedCars & ((1 << GameRules.CarCount) - 1)) | 1;
            selectedCar = Math.Max(0, Math.Min(GameRules.CarCount - 1, selectedCar));
            if ((ownedCars & (1 << selectedCar)) == 0) selectedCar = 0;
            upgrade = Math.Max(0, Math.Min(GameRules.MaxUpgrade, upgrade));
            wins = Math.Max(0, wins);
        }

        public bool SelectOrBuyCar(int car)
        {
            if (car < 0 || car >= GameRules.CarCount) return false;
            int mask = 1 << car;
            if ((ownedCars & mask) == 0)
            {
                if (credits < GameRules.CarPrices[car]) return false;
                credits -= GameRules.CarPrices[car];
                ownedCars |= mask;
            }
            selectedCar = car;
            return true;
        }

        public bool BuyUpgrade()
        {
            int cost = GameRules.UpgradeCost(upgrade);
            if (cost == 0 || credits < cost) return false;
            credits -= cost;
            upgrade++;
            return true;
        }

        public int FinishRace(int rank, int track)
        {
            if (track < 0 || track >= GameRules.TrackCount || track > unlockedTrack || rank < 1 || rank > 4)
                throw new ArgumentOutOfRangeException();
            int reward = GameRules.Reward(rank, track);
            credits = credits > int.MaxValue - reward ? int.MaxValue : credits + reward;
            if (rank == 1)
            {
                if (wins < int.MaxValue) wins++;
                unlockedTrack = Math.Min(GameRules.TrackCount - 1, Math.Max(unlockedTrack, track + 1));
            }
            return reward;
        }
    }
}
