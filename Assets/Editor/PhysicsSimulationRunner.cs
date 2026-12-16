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

        private static Vector3 RoadPoint(int track, float z, float lateral = 0f)
        {
            return new Vector3(GameRules.RoadCenter(z, track) + lateral,
                GameRules.RoadSurfaceHeight(z, lateral, track) + 0.18f, z);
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

                Transform road = world.transform.Find("Road");
                Require(road != null, "Generated road not found.");
                MeshCollider roadCollider = road.GetComponent<MeshCollider>();
                Require(roadCollider != null, "Generated road collider not found.");
                Transform shoulders = world.transform.Find("Paved shoulders");
                Require(shoulders != null, "Generated shoulder collider not found.");
                MeshCollider shoulderCollider = shoulders.GetComponent<MeshCollider>();
                Require(shoulderCollider != null, "Generated shoulder collider not found.");
                Transform terrain = world.transform.Find(track == 0 ? "Distant coastal land" : "Roadside terrain");
                Require(terrain != null, "Generated terrain collider not found.");
                MeshCollider terrainCollider = terrain.GetComponent<MeshCollider>();
                Require(terrainCollider != null, "Generated terrain collider not found.");
                for (float z = 25f; z < 2200f; z += 25f)
                {
                    foreach (float lane in new[] { -8f, 0f, 8f })
                    {
                        Vector3 origin = RoadPoint(track, z, lane) + Vector3.up * 20f;
                        Require(roadCollider.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, 40f),
                            "A road collider gap was found at " + z + "m, lane " + lane + "m.");
                        Require(Mathf.Abs(hit.point.y - GameRules.RoadSurfaceHeight(z, lane, track)) < 0.2f
                            && hit.normal.y > 0.98f, "Road height, banking, or slope was incorrect near " + z + "m.");
                    }
                    foreach (float shoulder in new[] { -11.2f, 11.2f })
                    {
                        Vector3 origin = RoadPoint(track, z, shoulder) + Vector3.up * 20f;
                        Require(shoulderCollider.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, 40f)
                            && Mathf.Abs(hit.point.y - (GameRules.RoadSurfaceHeight(z, shoulder, track) - 0.025f)) < 0.2f,
                            "The paved shoulder does not meet the road at " + z + "m.");
                    }
                    foreach (float offset in track == 0 ? new[] { -55f, 55f } : new[] { -35f, 35f })
                    {
                        Vector3 point = new Vector3(GameRules.RoadCenter(z, track) + offset,
                            GameRules.TerrainHeight(z, offset, track), z);
                        Require(terrainCollider.Raycast(new Ray(point + Vector3.up * 20f, Vector3.down),
                                out RaycastHit terrainHit, 40f)
                            && Mathf.Abs(terrainHit.point.y - point.y) < 2.5f,
                            "Terrain mesh does not match the landscape at " + z + "m, offset " + offset + "m.");
                    }
                }
                Debug.Log("[Speed Empire Physics] PASS: 261 banked road, 174 shoulder and 174 terrain collider samples");

                first.StartRaceAt(RoadPoint(track, 100f), Quaternion.identity);
                first.SetControls(1, 0, false, false);
                Physics.SyncTransforms();
                Simulate(2f, first);
                Require(first.transform.position.z > 105f, "Car did not accelerate on generated tarmac.");
                float actualRoadHeight = GameRules.RoadSurfaceHeight(first.transform.position.z,
                    first.transform.position.x - GameRules.RoadCenter(first.transform.position.z, track), track);
                Require(first.transform.position.y > actualRoadHeight - 0.5f && first.transform.position.y < actualRoadHeight + 2f,
                    "Car did not remain on the tarmac collider.");
                Debug.Log("[Speed Empire Physics] PASS: acceleration and tarmac contact");

                first.StartRaceAt(RoadPoint(track, 100f, 7f), Quaternion.Euler(0, 90, 0));
                first.SetControls(0, 0, false, false);
                first.Body.linearVelocity = Vector3.right * 12f;
                Physics.SyncTransforms();
                Simulate(0.7f, first);
                Require(first.Damage > 0 && first.Condition == VehicleCondition.Driving,
                    "Moderate perpendicular guardrail collision did not cause nonfatal damage.");
                Debug.Log("[Speed Empire Physics] PASS: moderate guardrail collision");

                first.StartRaceAt(RoadPoint(track, 100f, 7f), Quaternion.Euler(0, 90, 0));
                first.Body.linearVelocity = Vector3.right * 32f;
                Physics.SyncTransforms();
                Simulate(0.7f, first);
                Require(first.Condition == VehicleCondition.Wrecked, "High-speed guardrail collision did not wreck the car.");
                Simulate(GameRules.WreckRecoverySeconds + 0.1f, first);
                Require(first.CanRecover && first.Recover(RoadPoint(track, 100f), Quaternion.identity),
                    "Wreck recovery did not work after the timer.");
                Debug.Log("[Speed Empire Physics] PASS: high-speed wreck and recovery");

                first.StartRaceAt(RoadPoint(track, 300f, -4f), Quaternion.Euler(0, 90, 0));
                second.gameObject.SetActive(true);
                second.StartRaceAt(RoadPoint(track, 300f, 4f), Quaternion.Euler(0, -90, 0));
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
                    Vector3 safePosition = RoadPoint(track, 500f);
                    first.StartRaceAt(new Vector3(waterCenter + 16f, GameRules.CoastalWaterLevel + 0.15f, 520), Quaternion.identity);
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

                result = "Passed: road geography, tarmac, acceleration, guardrail impacts, wreck recovery and car collision."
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
