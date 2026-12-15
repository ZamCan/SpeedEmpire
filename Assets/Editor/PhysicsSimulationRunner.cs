using System;
using System.Reflection;
using SpeedEmpire;
using UnityEditor;
using UnityEngine;

namespace SpeedEmpire.Editor
{
    [InitializeOnLoad]
    public static class PhysicsSimulationRunner
    {
        private const string PendingKey = "SpeedEmpire.RunPhysicsSimulation";
        private const float StepSize = 0.02f;
        private static readonly MethodInfo VehicleStep = typeof(ArcadeVehicle).GetMethod(
            "FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo CreateCar = typeof(SpeedEmpireGame).GetMethod(
            "CreateCar", BindingFlags.Instance | BindingFlags.NonPublic);

        static PhysicsSimulationRunner()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Speed Empire/Run Physics Simulation")]
        public static void Start()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.delayCall += Run;
                return;
            }

            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Scenes/SpeedEmpire.unity")
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/SpeedEmpire.unity");
            SessionState.SetBool(PendingKey, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false))
                return;
            SessionState.EraseBool(PendingKey);
            EditorApplication.delayCall += Run;
        }

        private static T PrivateField<T>(SpeedEmpireGame game, string name)
        {
            FieldInfo field = typeof(SpeedEmpireGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new InvalidOperationException("Missing game field: " + name);
            return (T)field.GetValue(game);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static ArcadeVehicle NewCar(SpeedEmpireGame game, Transform parent, string name)
        {
            if (CreateCar == null || VehicleStep == null)
                throw new InvalidOperationException("Physics test hooks were not found.");
            Transform car = (Transform)CreateCar.Invoke(game, new object[] { name, Color.cyan, parent });
            ArcadeVehicle vehicle = car.GetComponent<ArcadeVehicle>();
            vehicle.Configure(53f, 9f, 1f, false);
            return vehicle;
        }

        private static void Simulate(float seconds, params ArcadeVehicle[] cars)
        {
            int steps = Mathf.RoundToInt(seconds / StepSize);
            for (int i = 0; i < steps; i++)
            {
                foreach (ArcadeVehicle car in cars)
                    VehicleStep.Invoke(car, null);
                Physics.Simulate(StepSize);
            }
        }

        private static void Run()
        {
            SpeedEmpireGame game = UnityEngine.Object.FindFirstObjectByType<SpeedEmpireGame>();
            if (game == null)
            {
                EditorUtility.DisplayDialog("Speed Empire physics", "Open the SpeedEmpire scene and enter Play mode, then run the test again.", "OK");
                return;
            }
            if (PrivateField<object>(game, "state").ToString() != "Menu")
            {
                EditorUtility.DisplayDialog("Speed Empire physics", "Return to the garage menu before running the simulation.", "OK");
                return;
            }

            int track = PrivateField<int>(game, "track");
            GameObject world = PrivateField<GameObject>(game, "world");
            Transform player = PrivateField<Transform>(game, "player");
            Transform[] rivals = PrivateField<Transform[]>(game, "rivals");
            bool[] rivalActive = new bool[rivals.Length];
            bool playerActive = player.gameObject.activeSelf;
            SimulationMode previousMode = Physics.simulationMode;
            float previousStep = Time.fixedDeltaTime;
            bool gameWasEnabled = game.enabled;
            ArcadeVehicle first = null;
            ArcadeVehicle second = null;
            string result;

            try
            {
                game.enabled = false;
                player.gameObject.SetActive(false);
                for (int i = 0; i < rivals.Length; i++)
                {
                    rivalActive[i] = rivals[i].gameObject.activeSelf;
                    rivals[i].gameObject.SetActive(false);
                }

                Physics.simulationMode = SimulationMode.Script;
                Time.fixedDeltaTime = StepSize;
                first = NewCar(game, world.transform, "Physics test car 1");
                second = NewCar(game, world.transform, "Physics test car 2");
                second.gameObject.SetActive(false);

                float center = GameRules.RoadCenter(100f, track);
                first.StartRaceAt(new Vector3(center, 0.18f, 100), Quaternion.identity);
                first.SetControls(1, 0, false, false);
                Physics.SyncTransforms();
                Simulate(2f, first);
                Require(first.transform.position.z > 105f, "Car did not accelerate on generated tarmac.");
                Require(first.transform.position.y > -0.5f && first.transform.position.y < 2f, "Car did not remain on the tarmac collider.");
                Debug.Log("[Speed Empire Physics] PASS: acceleration and tarmac contact");

                first.StartRaceAt(new Vector3(center + 7f, 0.18f, 100), Quaternion.Euler(0, 90, 0));
                first.SetControls(0, 0, false, false);
                first.Body.linearVelocity = Vector3.right * 12f;
                Physics.SyncTransforms();
                Simulate(0.7f, first);
                Require(first.Damage > 0 && first.Condition == VehicleCondition.Driving,
                    "Moderate perpendicular guardrail collision did not cause nonfatal damage.");
                Debug.Log("[Speed Empire Physics] PASS: moderate guardrail collision");

                first.StartRaceAt(new Vector3(center + 7f, 0.18f, 100), Quaternion.Euler(0, 90, 0));
                first.Body.linearVelocity = Vector3.right * 32f;
                Physics.SyncTransforms();
                Simulate(0.7f, first);
                Require(first.Condition == VehicleCondition.Wrecked, "High-speed guardrail collision did not wreck the car.");
                Simulate(GameRules.WreckRecoverySeconds + 0.1f, first);
                Require(first.CanRecover && first.Recover(new Vector3(center, 0.18f, 100), Quaternion.identity),
                    "Wreck recovery did not work after the timer.");
                Debug.Log("[Speed Empire Physics] PASS: high-speed wreck and recovery");

                float crashCenter = GameRules.RoadCenter(300f, track);
                first.StartRaceAt(new Vector3(crashCenter - 4f, 0.18f, 300), Quaternion.Euler(0, 90, 0));
                second.gameObject.SetActive(true);
                second.StartRaceAt(new Vector3(crashCenter + 4f, 0.18f, 300), Quaternion.Euler(0, -90, 0));
                first.SetControls(0, 0, false, false);
                second.SetControls(0, 0, false, false);
                first.Body.linearVelocity = Vector3.right * 20f;
                second.Body.linearVelocity = Vector3.left * 20f;
                Physics.SyncTransforms();
                Simulate(0.7f, first, second);
                Require(first.Condition == VehicleCondition.Wrecked && second.Condition == VehicleCondition.Wrecked,
                    "High-speed head-on car collision did not wreck both cars.");
                second.gameObject.SetActive(false);
                Debug.Log("[Speed Empire Physics] PASS: two-car collision");

                if (track == 0)
                {
                    float waterCenter = GameRules.RoadCenter(520f, track);
                    Vector3 safePosition = new Vector3(waterCenter, 0.18f, 500);
                    first.StartRaceAt(new Vector3(waterCenter + 16f, 0.1f, 520), Quaternion.identity);
                    first.RememberSafePose(safePosition, Quaternion.identity);
                    first.SetControls(0, 0, false, false);
                    Physics.SyncTransforms();
                    Simulate(0.2f, first);
                    Require(first.Condition == VehicleCondition.Drowning, "Coastal water trigger did not stall the car.");
                    Simulate(GameRules.WaterRecoverySeconds + 0.1f, first);
                    Require(first.Condition == VehicleCondition.Driving && Vector3.Distance(first.transform.position, safePosition) < 3f,
                        "Water recovery did not return the car to the safe road position.");
                    Debug.Log("[Speed Empire Physics] PASS: water stall and recovery");
                }
                else Debug.Log("[Speed Empire Physics] SKIP: water exists on Sunset Coast only.");

                result = "Passed: tarmac, acceleration, guardrail impacts, wreck recovery and car collision."
                    + (track == 0 ? " Coastal water recovery also passed." : " Water was not tested: select Sunset Coast and run again.");
                Debug.Log("[Speed Empire Physics] " + result);
            }
            catch (Exception exception)
            {
                Exception error = exception is TargetInvocationException && exception.InnerException != null
                    ? exception.InnerException : exception;
                result = "FAILED: " + error.Message + "\nSee the Console for details.";
                Debug.LogException(error);
            }
            finally
            {
                if (first != null) UnityEngine.Object.DestroyImmediate(first.gameObject);
                if (second != null) UnityEngine.Object.DestroyImmediate(second.gameObject);
                player.gameObject.SetActive(playerActive);
                for (int i = 0; i < rivals.Length; i++) rivals[i].gameObject.SetActive(rivalActive[i]);
                Physics.simulationMode = previousMode;
                Time.fixedDeltaTime = previousStep;
                game.enabled = gameWasEnabled;
            }
            EditorUtility.DisplayDialog("Speed Empire physics simulation", result, "OK");
        }
    }
}
