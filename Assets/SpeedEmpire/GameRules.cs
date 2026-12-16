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
        public const float CoastalWaterLevel = -1.2f;
        public const float RoadHalfWidth = 9f;
        public const float ShoulderWidth = 2.7f;
        public const float MaximumRoadBankDegrees = 7f;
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

        public static float RoadHeight(float z, int track)
        {
            double distance = Math.Max(0, z);
            double fade = Math.Min(1, distance / 200);
            double baseHeight = track == 0 ? 3.2 : 3.8;
            double hills = 2.1 * Math.Sin(distance * (0.0034 + track * 0.0004))
                + 0.8 * Math.Sin(distance * 0.008 + track * 0.6);
            return (float)((baseHeight + hills) * fade);
        }

        public static float RoadCurvature(float z, int track)
        {
            const double sample = 5;
            double previous = RoadCenter((float)(z - sample), track);
            double current = RoadCenter(z, track);
            double next = RoadCenter((float)(z + sample), track);
            double firstDerivative = (next - previous) / (sample * 2);
            double secondDerivative = (next - 2 * current + previous) / (sample * sample);
            return (float)(secondDerivative / Math.Pow(1 + firstDerivative * firstDerivative, 1.5));
        }

        public static float RoadBankSlope(float z, int track)
        {
            double designSpeed = 25;
            double slope = -RoadCurvature(z, track) * designSpeed * designSpeed / 9.81;
            double maximumSlope = Math.Tan(MaximumRoadBankDegrees * Math.PI / 180);
            return (float)Math.Max(-maximumSlope, Math.Min(maximumSlope, slope));
        }

        public static float RoadSurfaceHeight(float z, float lateralOffset, int track)
        {
            float absoluteOffset = (float)Math.Abs(lateralOffset);
            float bankFade = (float)Math.Max(0, Math.Min(1, (RoadHalfWidth + ShoulderWidth - absoluteOffset) / ShoulderWidth));
            return RoadHeight(z, track) + lateralOffset * RoadBankSlope(z, track) * bankFade;
        }

        public static float TerrainHeight(float z, float lateralOffset, int track)
        {
            double offset = Math.Abs(lateralOffset);
            double blend = Math.Min(1, Math.Max(0, (offset - RoadHalfWidth - ShoulderWidth) / 55));
            double hill = 3.5 + 2.2 * Math.Sin(z * 0.012 + lateralOffset * 0.045 + track)
                + 1.1 * Math.Sin(z * 0.027 - lateralOffset * 0.06);
            double scale = track == 1 ? 2.2 : track == 2 ? 0.3 : 1.1;
            float edgeHeight = RoadHeight(z, track) - 0.025f;
            return (float)(edgeHeight + blend * hill * scale);
        }

        public static float RivalSteering(float z, float x, float headingRadians, float speed, float grip, int track, float laneOffset)
        {
            double lookAhead = Math.Max(20, Math.Min(65, Math.Abs(speed) * 0.85));
            double targetZ = z + lookAhead;
            double targetX = RoadCenter((float)targetZ, track) + laneOffset;
            double headingError = Math.Atan2(targetX - x, targetZ - z) - headingRadians;
            headingError = Math.Atan2(Math.Sin(headingError), Math.Cos(headingError));
            double targetYawRate = 2 * Math.Abs(speed) * Math.Sin(headingError) / lookAhead;
            double maxYawRate = Math.Min(1.4, 9.81 * 0.85 * Math.Max(OffRoadGrip, Math.Min(1, grip)) / Math.Max(4, Math.Abs(speed)));
            return (float)Math.Max(-1, Math.Min(1, targetYawRate / maxYawRate));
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
