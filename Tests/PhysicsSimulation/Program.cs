using System.Reflection;
using SpeedEmpire;
using UnityEngine;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

static void Invoke(object target, string name, params object[] arguments)
{
    typeof(ArcadeVehicle).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!
        .Invoke(target, arguments);
}

static ArcadeVehicle NewVehicle(bool autoRecover = false)
{
    var vehicle = new ArcadeVehicle { TestBody = new Rigidbody() };
    Invoke(vehicle, "Awake");
    vehicle.Configure(53f, 9f, 1f, autoRecover);
    vehicle.StartRaceAt(Vector3.zero, Quaternion.identity);
    return vehicle;
}

static void Step(ArcadeVehicle vehicle, float seconds)
{
    int steps = (int)MathF.Round(seconds / Time.fixedDeltaTime);
    for (int i = 0; i < steps; i++)
    {
        Invoke(vehicle, "FixedUpdate");
        vehicle.Body.Step(Time.fixedDeltaTime);
        Check(float.IsFinite(vehicle.Body.position.x) && float.IsFinite(vehicle.Body.position.z), "Simulation produced a non-finite position.");
    }
}

static void Impact(ArcadeVehicle vehicle, Vector3 relativeVelocity, Vector3 normal)
{
    Invoke(vehicle, "OnCollisionEnter", new Collision
    {
        relativeVelocity = relativeVelocity,
        contact = new ContactPoint { normal = normal }
    });
}

var normal = NewVehicle();
normal.SetControls(1, 0, false, false);
Step(normal, 30);
float normalSpeed = normal.SpeedKph;
Check(normal.Body.position.z > 400, "The car must advance when accelerating.");
Check(normalSpeed > 100 && normalSpeed < 220, $"Normal speed outside playable bounds: {normalSpeed} km/h.");

var boost = NewVehicle();
boost.SetControls(1, 0, true, false);
Step(boost, 30);
Check(boost.SpeedKph > normalSpeed + 10, "Boost should give a meaningful speed increase.");

var dirt = NewVehicle();
dirt.SetSurface(GameRules.OffRoadGrip, 0.003f);
dirt.SetControls(1, 0, false, false);
Step(dirt, 30);
Check(dirt.SpeedKph < normalSpeed * 0.75f, "Off-road grip and drag should reduce speed.");

normal.SetControls(0, 0, false, true);
Step(normal, 1);
Check(normal.SpeedKph < normalSpeed - 20, "Braking should slow the car.");
normal.SetControls(1, 0, true, true);
Step(normal, 10);
Check(normal.SpeedKph < 0.1f, "Holding the brake should stop the car without reversing or accelerating.");

var steer = NewVehicle();
steer.SetControls(1, 0, false, false);
Step(steer, 3);
steer.SetControls(1, 1, false, false);
Step(steer, 1);
Check(steer.transform.forward.x > 0.05f, "Right steering should rotate the car right.");
var agile = NewVehicle();
agile.Configure(53f, 9f, 1.3f, false);
agile.SetControls(1, 0, false, false);
Step(agile, 3);
agile.SetControls(1, 1, false, false);
Step(agile, 1);
Check(agile.transform.forward.x > steer.transform.forward.x, "Higher handling must improve the steering response.");

var lowImpact = NewVehicle();
Impact(lowImpact, new Vector3(12, 0, 0), new Vector3(-1, 0, 0));
Check(lowImpact.Condition == VehicleCondition.Driving && lowImpact.Damage > 0, "A moderate square collision must cause damage without a wreck.");
var scrape = NewVehicle();
Impact(scrape, new Vector3(0, 0, 30), new Vector3(-1, 0, 0));
Check(scrape.Condition == VehicleCondition.Driving && scrape.Damage < 1, "A parallel scrape should not wreck a car.");
var wreck = NewVehicle();
Impact(wreck, new Vector3(26, 0, 0), new Vector3(-1, 0, 0));
Check(wreck.Condition == VehicleCondition.Wrecked && !wreck.CanRecover, "A fast square impact must wreck and delay recovery.");
Step(wreck, GameRules.WreckRecoverySeconds + 0.1f);
Check(wreck.CanRecover, "Wreck recovery must unlock when the timer expires.");
Check(wreck.Recover(Vector3.zero, Quaternion.identity) && wreck.Condition == VehicleCondition.Driving, "Wreck recovery should restart the vehicle.");

var water = NewVehicle();
water.RememberSafePose(new Vector3(2, 0, 20), Quaternion.identity);
Invoke(water, "OnTriggerEnter", new Collider { Attached = new WaterVolume() });
Check(water.Condition == VehicleCondition.Drowning, "Entering water must stall the engine.");
Step(water, GameRules.WaterRecoverySeconds + 0.1f);
Check(water.Condition == VehicleCondition.Driving && MathF.Abs(water.Body.position.z - 20) < 0.1f, "Water recovery must return to the saved pose.");

var ai = NewVehicle(true);
Impact(ai, new Vector3(26, 0, 0), new Vector3(-1, 0, 0));
Step(ai, GameRules.WreckRecoverySeconds + 0.1f);
Check(ai.Condition == VehicleCondition.Driving, "AI should recover automatically from a wreck.");

for (int i = 0; i < 250; i++)
{
    var car = NewVehicle();
    float speed = i % 45;
    float angle = (i * 17) % 91;
    float radians = angle / Mathf.Rad2Deg;
    Impact(car, new Vector3(MathF.Sin(radians) * speed, 0, MathF.Cos(radians) * speed), new Vector3(-1, 0, 0));
    Check(float.IsFinite(car.Damage) && car.Damage >= 0, "Impact damage must be finite and non-negative.");
}

for (int i = 0; i < 60; i++)
{
    var car = NewVehicle();
    float grip = i % 2 == 0 ? 1f : GameRules.OffRoadGrip;
    car.SetSurface(grip, grip == 1f ? 0f : 0.003f);
    for (int phase = 0; phase < 20; phase++)
    {
        float steering = MathF.Sin((i + phase) * 0.47f);
        car.SetControls(1f, steering, phase % 4 == 0, phase % 7 == 0);
        Step(car, 0.5f);
        Check(float.IsFinite(car.SpeedKph) && car.SpeedKph < 400f, "Stress scenario produced invalid speed.");
    }
}

for (int track = 0; track < GameRules.TrackCount; track++)
{
    foreach (float targetLane in new[] { -4.7f, 0f, 4.7f })
    {
        var aiDriver = NewVehicle(true);
        float z = 22f;
        float x = GameRules.RoadCenter(z, track) + targetLane;
        float heading = MathF.Atan2(GameRules.RoadCenter(z + 5f, track) - GameRules.RoadCenter(z, track), 5f);
        aiDriver.StartRaceAt(new Vector3(x, GameRules.RoadSurfaceHeight(z, targetLane, track), z),
            new Quaternion { yaw = heading });
        float maxDeviation = 0;
        for (int frame = 0; frame < 6000 && aiDriver.Body.position.z < 2200f; frame++)
        {
            z = aiDriver.Body.position.z;
            x = aiDriver.Body.position.x;
            float lane = x - GameRules.RoadCenter(z, track);
            maxDeviation = MathF.Max(maxDeviation, MathF.Abs(lane - targetLane));
            float grip = MathF.Abs(lane) <= 9.5f ? 1f : GameRules.OffRoadGrip;
            float steering = GameRules.RivalSteering(z, x, aiDriver.transform.rotation.yaw,
                aiDriver.SpeedKph / 3.6f, grip, track, targetLane);
            aiDriver.SetSurface(grip, grip < 0.5f ? 0.003f : 0f);
            aiDriver.SetControls(1f, steering, false, false);
            Invoke(aiDriver, "FixedUpdate");
            aiDriver.Body.Step(Time.fixedDeltaTime);
        }
        Check(aiDriver.Body.position.z >= 2200f, $"Track {track + 1} could not be completed in the approximate simulation.");
        Check(maxDeviation < 4.5f, $"Track {track + 1} AI drifted from lane {targetLane:0.0}: {maxDeviation:0.00}m.");
        Console.WriteLine($"PASS: track {track + 1}, lane {targetLane:0.0}m, max lateral error {maxDeviation:0.00}m.");
    }
}

Console.WriteLine($"PASS: source-driven approximate simulation; normal {normalSpeed:0.0} km/h, boost {boost.SpeedKph:0.0} km/h, off-road {dirt.SpeedKph:0.0} km/h; braking, steering, 250 impact scenarios, wreck and water recovery.");
Console.WriteLine("PASS: 60 ten-second mixed-control stress scenarios.");
Console.WriteLine("NOTE: integration uses a simplified test double, not Unity PhysX or the generated track colliders.");
