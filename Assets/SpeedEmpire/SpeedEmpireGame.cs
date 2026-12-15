using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedEmpire
{
    public sealed class SpeedEmpireGame : MonoBehaviour
    {
        private enum ScreenState { Menu, Racing, Paused, Results }
        private const float Length = 2200f;
        private const float RoadHalfWidth = 9f;
        private const string SaveKey = "SpeedEmpire.Progress.v1";
        private readonly Rect leftButton = new Rect(24, 427, 120, 86);
        private readonly Rect rightButton = new Rect(154, 427, 120, 86);
        private readonly Rect boostButton = new Rect(796, 417, 140, 96);
        private readonly List<Material> materials = new List<Material>();
        private readonly Transform[] rivals = new Transform[3];
        private readonly float[] rivalDistance = new float[3];
        private readonly float[] rivalLane = { -4.5f, 0f, 4.5f };
        private readonly Color[] carColors = { new Color(0.1f, 0.9f, 0.92f), new Color(1f, 0.38f, 0.25f), new Color(0.78f, 0.4f, 1f) };
        private Progress progress;
        private ScreenState state;
        private GameObject world;
        private Mesh roadMesh;
        private Transform player;
        private Camera gameCamera;
        private AudioSource engine;
        private AudioClip engineClip;
        private Shader flatShader;
        private int track;
        private int raceRank;
        private int raceReward;
        private float distance;
        private float lane;
        private float speed;
        private float nitro;
        private float elapsed;
        private float collisionCooldown;
        private bool boostHeld;
        private GUIStyle titleStyle;
        private GUIStyle textStyle;
        private GUIStyle smallStyle;
        private GUIStyle buttonStyle;
        private GUIStyle boxStyle;
        private float guiScale;
        private Vector2 guiOffset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindObjectOfType<SpeedEmpireGame>() == null)
                new GameObject("SpeedEmpire").AddComponent<SpeedEmpireGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            flatShader = Resources.Load<Shader>("SpeedEmpireFlat");
            if (flatShader == null)
                throw new InvalidOperationException("The bundled SpeedEmpireFlat shader is missing.");
            LoadProgress();
            CreateCamera();
            CreateAudio();
            BuildWorld();
            PositionPreview();
        }

        private void LoadProgress()
        {
            string json = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(json))
            {
                progress = new Progress();
                return;
            }
            try
            {
                progress = JsonUtility.FromJson<Progress>(json);
                if (progress == null) throw new FormatException("Save data was empty.");
                progress.Normalize();
            }
            catch (Exception exception)
            {
                Debug.LogError("Could not load SpeedEmpire progress; starting a new profile. " + exception.Message);
                progress = new Progress();
            }
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Race Camera");
            gameCamera = cameraObject.AddComponent<Camera>();
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.fieldOfView = 62;
            gameCamera.farClipPlane = 350;
            cameraObject.AddComponent<AudioListener>();
        }

        private void CreateAudio()
        {
            engine = gameObject.AddComponent<AudioSource>();
            engine.loop = true;
            engine.volume = 0.08f;
            int sampleRate = 22050;
            float[] samples = new float[sampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                samples[i] = Mathf.Sin(t * Mathf.PI * 2 * 55) * 0.6f
                    + Mathf.Sin(t * Mathf.PI * 2 * 110) * 0.2f;
            }
            engineClip = AudioClip.Create("Engine", samples.Length, 1, sampleRate, false);
            engineClip.SetData(samples, 0);
            engine.clip = engineClip;
        }

        private Material MakeMaterial(Color color)
        {
            Material material = new Material(flatShader);
            material.color = color;
            materials.Add(material);
            return material;
        }

        private GameObject Block(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(block.GetComponent<Collider>());
            return block;
        }

        private Transform CreateCar(string name, Color color, Transform parent)
        {
            Transform car = new GameObject(name).transform;
            car.SetParent(parent, false);
            Material body = MakeMaterial(color);
            Material glass = MakeMaterial(new Color(0.12f, 0.22f, 0.32f));
            Material wheels = MakeMaterial(new Color(0.08f, 0.09f, 0.12f));
            Material lights = MakeMaterial(new Color(1f, 0.86f, 0.5f));
            Block("Body", new Vector3(0, 0.7f, 0), new Vector3(2.4f, 0.75f, 4.4f), body, car);
            Block("Cabin", new Vector3(0, 1.25f, -0.25f), new Vector3(1.8f, 0.65f, 2.1f), glass, car);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                    Block("Wheel", new Vector3(x * 1.2f, 0.4f, z * 1.3f), new Vector3(0.35f, 0.65f, 0.85f), wheels, car);
                Block("Headlight", new Vector3(x * 0.8f, 0.76f, 2.22f), new Vector3(0.45f, 0.18f, 0.05f), lights, car);
            }
            return car;
        }

        private void BuildWorld()
        {
            if (world != null) Destroy(world);
            if (roadMesh != null) Destroy(roadMesh);
            foreach (Material material in materials) Destroy(material);
            materials.Clear();
            world = new GameObject("Generated " + GameRules.TrackNames[track]);
            Transform root = world.transform;
            Color[] skies = { new Color(0.55f, 0.79f, 0.93f), new Color(1f, 0.72f, 0.48f), new Color(0.24f, 0.22f, 0.48f) };
            Color[] grounds = { new Color(0.31f, 0.72f, 0.61f), new Color(0.88f, 0.66f, 0.39f), new Color(0.22f, 0.27f, 0.38f) };
            Color[] accents = { new Color(1f, 0.45f, 0.38f), new Color(0.95f, 0.35f, 0.22f), new Color(0.2f, 0.9f, 0.95f) };
            gameCamera.backgroundColor = skies[track];
            RenderSettings.fog = true;
            RenderSettings.fogColor = skies[track];
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 160;
            RenderSettings.fogEndDistance = 330;
            Material ground = MakeMaterial(grounds[track]);
            Material road = MakeMaterial(new Color(0.19f, 0.23f, 0.29f));
            Material markings = MakeMaterial(new Color(1f, 0.95f, 0.75f));
            Material accent = MakeMaterial(accents[track]);
            Material prop = MakeMaterial(track == 1 ? new Color(0.35f, 0.62f, 0.35f) : new Color(0.25f, 0.55f, 0.5f));
            Material trunk = MakeMaterial(new Color(0.51f, 0.35f, 0.25f));
            Block("Ground", new Vector3(0, -0.2f, Length / 2), new Vector3(400, 0.3f, Length + 500), ground, root);

            const int segments = 440;
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            int[] triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float z = Length * i / segments;
                float center = GameRules.RoadCenter(z, track);
                vertices[i * 2] = new Vector3(center - RoadHalfWidth, 0, z);
                vertices[i * 2 + 1] = new Vector3(center + RoadHalfWidth, 0, z);
                if (i == segments) continue;
                int v = i * 2;
                int t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            GameObject roadObject = new GameObject("Road");
            roadObject.transform.SetParent(root, false);
            roadMesh = new Mesh { name = "Generated road", vertices = vertices, triangles = triangles };
            roadMesh.RecalculateNormals();
            roadObject.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            roadObject.AddComponent<MeshRenderer>().sharedMaterial = road;

            for (int i = 0; i < 110; i++)
            {
                float z = i * 20f + 10;
                float center = GameRules.RoadCenter(z, track);
                float nextCenter = GameRules.RoadCenter(z + 5, track);
                float angle = Mathf.Atan2(nextCenter - center, 5) * Mathf.Rad2Deg;
                GameObject dash = Block("Lane marking", new Vector3(center, 0.025f, z), new Vector3(0.22f, 0.03f, 7), markings, root);
                dash.transform.rotation = Quaternion.Euler(0, angle, 0);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (i % 2 == 0)
                    {
                        Block("Roadside marker", new Vector3(center + side * 10, 0.5f, z), new Vector3(0.45f, 1, 0.45f), accent, root);
                        float height = track == 2 ? 5 + (i % 7) * 1.8f : 2 + (i % 4);
                        float x = center + side * (18 + i % 3 * 5);
                        if (track == 0)
                        {
                            Block("Palm trunk", new Vector3(x, height / 2, z), new Vector3(0.8f, height, 0.8f), trunk, root);
                            Block("Palm crown", new Vector3(x, height, z), new Vector3(5, 1, 5), prop, root);
                        }
                        else if (track == 1)
                        {
                            Block("Cactus", new Vector3(x, height / 2, z), new Vector3(1.3f, height, 1.3f), prop, root);
                            Block("Cactus arms", new Vector3(x, height * 0.65f, z), new Vector3(3.2f, 0.7f, 0.8f), prop, root);
                        }
                        else
                        {
                            Block("Building", new Vector3(x, height / 2, z), new Vector3(7, height, 7), prop, root);
                            Block("Neon sign", new Vector3(x - side * 3.55f, height * 0.7f, z), new Vector3(0.12f, 0.7f, 4), accent, root);
                        }
                    }
                }
            }
            Block("Finish line", new Vector3(GameRules.RoadCenter(Length - 5, track), 0.04f, Length - 5), new Vector3(18, 0.06f, 2), markings, root);
            StaticBatchingUtility.Combine(world);
            player = CreateCar("Player", carColors[progress.selectedCar], root);
            for (int i = 0; i < rivals.Length; i++)
                rivals[i] = CreateCar("Rival " + (i + 1), carColors[(i + 1) % carColors.Length], root);
        }

        private void PositionPreview()
        {
            player.position = new Vector3(0, 0, 4);
            player.rotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < rivals.Length; i++)
            {
                rivals[i].position = new Vector3((i - 1) * 4, 0, 18);
                rivals[i].rotation = Quaternion.Euler(0, 180, 0);
            }
            gameCamera.transform.position = new Vector3(0, 5, -12);
            gameCamera.transform.LookAt(new Vector3(0, 1, 8));
        }

        private void StartRace()
        {
            distance = 0;
            lane = 0;
            speed = 25;
            nitro = 1;
            elapsed = 0;
            collisionCooldown = 0;
            for (int i = 0; i < rivals.Length; i++) rivalDistance[i] = 18 + i * 7;
            state = ScreenState.Racing;
            engine.Play();
        }

        private void Update()
        {
            if (state != ScreenState.Racing) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Pause();
                return;
            }
            float steer = 0;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || Touching(leftButton)) steer -= 1;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || Touching(rightButton)) steer += 1;
            boostHeld = Input.GetKey(KeyCode.Space) || Touching(boostButton);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            elapsed += dt;
            collisionCooldown = Mathf.Max(0, collisionCooldown - dt);
            bool boosting = boostHeld && nitro > 0.01f;
            nitro = Mathf.Clamp01(nitro + (boosting ? -0.23f : 0.045f) * dt);
            float topSpeed = 63 + progress.selectedCar * 2 + progress.upgrade * 1.5f + (boosting ? 24 : 0);
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) topSpeed *= 0.55f;
            speed = Mathf.MoveTowards(speed, topSpeed, (boosting ? 17 : 9) * dt);
            lane = Mathf.Clamp(lane + steer * (10 + speed * 0.045f) * dt, -RoadHalfWidth + 1.2f, RoadHalfWidth - 1.2f);
            distance += speed * dt;
            float center = GameRules.RoadCenter(distance, track);
            float heading = Mathf.Atan2(GameRules.RoadCenter(distance + 5, track) - center, 5) * Mathf.Rad2Deg;
            player.position = new Vector3(center + lane, 0, distance);
            player.rotation = Quaternion.Euler(0, heading + steer * 8, 0);
            for (int i = 0; i < rivals.Length; i++)
            {
                rivalDistance[i] += (56 + i * 1.5f + track * 1.2f + Mathf.Sin(elapsed * 0.3f + i) * 1.4f) * dt;
                float rivalZ = Mathf.Min(Length, rivalDistance[i]);
                float rivalCenter = GameRules.RoadCenter(rivalZ, track);
                rivals[i].position = new Vector3(rivalCenter + rivalLane[i], 0, rivalZ);
                float rivalHeading = Mathf.Atan2(GameRules.RoadCenter(rivalZ + 5, track) - rivalCenter, 5) * Mathf.Rad2Deg;
                rivals[i].rotation = Quaternion.Euler(0, rivalHeading, 0);
                if (collisionCooldown <= 0 && Mathf.Abs(distance - rivalDistance[i]) < 3.8f && Mathf.Abs(lane - rivalLane[i]) < 2.4f)
                {
                    speed *= 0.62f;
                    lane = Mathf.Clamp(lane + (lane >= rivalLane[i] ? 1.5f : -1.5f), -7.8f, 7.8f);
                    collisionCooldown = 1.2f;
                }
            }
            Vector3 target = player.position + new Vector3(-Mathf.Sin(heading * Mathf.Deg2Rad) * 11, 6, -Mathf.Cos(heading * Mathf.Deg2Rad) * 11);
            gameCamera.transform.position = Vector3.Lerp(gameCamera.transform.position, target, 1 - Mathf.Exp(-5 * dt));
            gameCamera.transform.LookAt(player.position + new Vector3(0, 1.2f, 13));
            gameCamera.fieldOfView = Mathf.Lerp(gameCamera.fieldOfView, boosting ? 72 : 62, dt * 3);
            engine.pitch = Mathf.Clamp(0.7f + speed / 100, 0.7f, 1.7f);
            if (distance >= Length) FinishRace();
        }

        private void FinishRace()
        {
            raceRank = 1;
            for (int i = 0; i < rivals.Length; i++)
                if (rivalDistance[i] >= Length) raceRank++;
            raceReward = progress.FinishRace(raceRank, track);
            SaveProgress();
            state = ScreenState.Results;
            engine.Stop();
        }

        private void Pause()
        {
            state = ScreenState.Paused;
            engine.Pause();
        }

        private void Resume()
        {
            state = ScreenState.Racing;
            engine.UnPause();
        }

        private void ReturnToMenu()
        {
            engine.Stop();
            state = ScreenState.Menu;
            BuildWorld();
            PositionPreview();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && state == ScreenState.Racing) Pause();
            if (paused && progress != null) SaveProgress();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && state == ScreenState.Racing) Pause();
        }

        private void OnDestroy()
        {
            if (engineClip != null) Destroy(engineClip);
            if (roadMesh != null) Destroy(roadMesh);
            foreach (Material material in materials) if (material != null) Destroy(material);
        }

        private void UpdateGuiTransform()
        {
            Rect safe = Screen.safeArea;
            guiScale = Mathf.Min(safe.width / 960f, safe.height / 540f);
            guiOffset = new Vector2(safe.x + (safe.width - 960 * guiScale) / 2,
                Screen.height - safe.yMax + (safe.height - 540 * guiScale) / 2);
        }

        private bool Touching(Rect rect)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                Vector2 point = new Vector2(touch.position.x, Screen.height - touch.position.y);
                point = (point - guiOffset) / guiScale;
                if (rect.Contains(point)) return true;
            }
            return false;
        }

        private void InitStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = Color.white;
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            textStyle.normal.textColor = Color.white;
            smallStyle = new GUIStyle(textStyle) { fontSize = 15 };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold, wordWrap = true };
            boxStyle = new GUIStyle(GUI.skin.box);
        }

        private void Panel(Rect rect)
        {
            Color old = GUI.color;
            GUI.color = new Color(0.08f, 0.14f, 0.22f, 0.88f);
            GUI.Box(rect, GUIContent.none, boxStyle);
            GUI.color = old;
        }

        private void OnGUI()
        {
            UpdateGuiTransform();
            if (guiScale <= 0) return;
            InitStyles();
            GUI.matrix = Matrix4x4.TRS(guiOffset, Quaternion.identity, Vector3.one * guiScale);
            if (state == ScreenState.Menu) DrawMenu();
            else if (state == ScreenState.Racing) DrawRace();
            else if (state == ScreenState.Paused) DrawPause();
            else DrawResults();
        }

        private void DrawMenu()
        {
            Panel(new Rect(190, 18, 580, 500));
            GUI.Label(new Rect(200, 30, 560, 62), "SPEED EMPIRE", titleStyle);
            GUI.Label(new Rect(220, 92, 520, 25), "BRIGHT ROADS. BIG RIVALRIES.", smallStyle);
            GUI.Label(new Rect(220, 122, 520, 28), "CREDITS  " + progress.credits + "     WINS  " + progress.wins, textStyle);
            GUI.Label(new Rect(260, 163, 440, 26), "DESTINATION", smallStyle);
            if (GUI.Button(new Rect(225, 195, 70, 42), "<", buttonStyle))
            {
                track = (track + progress.unlockedTrack) % (progress.unlockedTrack + 1);
                BuildWorld();
                PositionPreview();
            }
            GUI.Label(new Rect(300, 195, 360, 42), GameRules.TrackNames[track] + "  " + (track + 1) + "/3", textStyle);
            if (GUI.Button(new Rect(665, 195, 70, 42), ">", buttonStyle))
            {
                track = (track + 1) % (progress.unlockedTrack + 1);
                BuildWorld();
                PositionPreview();
            }
            GUI.Label(new Rect(250, 240, 460, 24), "Win a race to unlock the next destination", smallStyle);
            GUI.Label(new Rect(250, 275, 460, 26), "GARAGE  |  ENGINE " + progress.upgrade + "/" + GameRules.MaxUpgrade, smallStyle);
            for (int i = 0; i < GameRules.CarCount; i++)
            {
                int car = i;
                bool owned = (progress.ownedCars & (1 << car)) != 0;
                string label = GameRules.CarNames[car] + (progress.selectedCar == car ? "\nSELECTED" : owned ? "\nSELECT" : "\n" + GameRules.CarPrices[car] + " CR");
                if (GUI.Button(new Rect(225 + i * 175, 307, 160, 62), label, buttonStyle) && progress.SelectOrBuyCar(car))
                {
                    SaveProgress();
                    BuildWorld();
                    PositionPreview();
                }
            }
            string upgrade = progress.upgrade == GameRules.MaxUpgrade ? "ENGINE MAXED" : "UPGRADE ENGINE  " + GameRules.UpgradeCost(progress.upgrade) + " CR";
            if (GUI.Button(new Rect(225, 385, 250, 54), upgrade, buttonStyle) && progress.BuyUpgrade()) SaveProgress();
            if (GUI.Button(new Rect(490, 385, 245, 54), "RACE  >", buttonStyle)) StartRace();
            GUI.Label(new Rect(220, 451, 520, 45), "AUTO-ACCELERATE  |  STEER: A/D OR ARROWS  |  BOOST: SPACE\nON MOBILE: HOLD THE ON-SCREEN CONTROLS", smallStyle);
        }

        private int CurrentRank()
        {
            int rank = 1;
            for (int i = 0; i < rivals.Length; i++) if (rivalDistance[i] > distance) rank++;
            return rank;
        }

        private void DrawRace()
        {
            Panel(new Rect(18, 18, 270, 90));
            GUI.Label(new Rect(25, 24, 250, 32), GameRules.TrackNames[track], textStyle);
            GUI.Label(new Rect(25, 58, 250, 37), "POS " + CurrentRank() + "/4    " + Mathf.Min(100, Mathf.FloorToInt(distance / Length * 100)) + "%", textStyle);
            Panel(new Rect(356, 18, 250, 65));
            GUI.Label(new Rect(366, 22, 230, 29), Mathf.RoundToInt(speed * 3) + " KM/H", textStyle);
            GUI.Label(new Rect(366, 51, 230, 23), "NITRO  " + Mathf.RoundToInt(nitro * 100) + "%", smallStyle);
            if (GUI.Button(new Rect(829, 18, 110, 52), "PAUSE", buttonStyle)) Pause();
            GUI.Box(leftButton, "<", buttonStyle);
            GUI.Box(rightButton, ">", buttonStyle);
            GUI.Box(boostButton, "BOOST", buttonStyle);
        }

        private void DrawPause()
        {
            Panel(new Rect(260, 135, 440, 270));
            GUI.Label(new Rect(280, 155, 400, 62), "PAUSED", titleStyle);
            if (GUI.Button(new Rect(330, 240, 300, 55), "RESUME", buttonStyle)) Resume();
            if (GUI.Button(new Rect(330, 310, 300, 55), "QUIT RACE", buttonStyle)) ReturnToMenu();
        }

        private void DrawResults()
        {
            Panel(new Rect(240, 95, 480, 350));
            GUI.Label(new Rect(260, 115, 440, 70), raceRank == 1 ? "VICTORY!" : "RACE COMPLETE", titleStyle);
            GUI.Label(new Rect(280, 198, 400, 38), "POSITION  " + raceRank + " / 4", textStyle);
            GUI.Label(new Rect(280, 240, 400, 38), "TIME  " + elapsed.ToString("0.0") + "s", textStyle);
            GUI.Label(new Rect(280, 282, 400, 38), "+" + raceReward + " CREDITS", textStyle);
            if (GUI.Button(new Rect(330, 350, 300, 55), "BACK TO GARAGE", buttonStyle)) ReturnToMenu();
        }
    }

}
