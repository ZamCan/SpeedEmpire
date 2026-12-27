using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SpeedEmpireBootstrap : MonoBehaviour
{
    private static readonly Color Night = new Color(0.018f, 0.035f, 0.075f);
    private static readonly Color Cyan = new Color(0.10f, 0.91f, 1f);
    private static readonly Color HarborHaze = new Color(0.12f, 0.18f, 0.29f);
    private static readonly Vector2 PrimaryPedalPosition = new Vector2(-145f, 118f);
    private static readonly Vector2 SecondaryPedalPosition = new Vector2(-325f, 118f);
    private static readonly string[] CarNames =
    {
        "THUNDER", "NIGHTFALL", "VORTEX", "AFTERBURN", "PHANTOM"
    };
    private static readonly string[] LevelNames =
    {
        "NEON HARBOR  /  CITY CIRCUIT",
        "SUNSET RIDGE  /  DESERT RUN",
        "PINE VALLEY  /  TWO-WAY TRAFFIC"
    };

    private readonly Color[] carColors =
    {
        new Color(0.04f, 0.78f, 0.98f), new Color(0.78f, 0.12f, 0.28f),
        new Color(0.58f, 0.28f, 0.96f), new Color(1f, 0.42f, 0.08f),
        new Color(0.22f, 0.88f, 0.52f)
    };

    private PlayerManager player;
    private IdleSystem idleSystem;
    private GameStateManager gameState;
    private TrackManager track;
    private RaceManager race;
    private CarController playerCar;
    private InputHandler driverInput;
    private CameraController chaseCamera;
    private GameObject carBody;
    private GameObject nitroFlame;
    private GameObject menuPanel;
    private GameObject garagePanel;
    private GameObject resultPanel;
    private GameObject drivingHud;
    private GameObject throttleButton;
    private RectTransform brakeControl;
    private Text speedText;
    private Text raceText;
    private Text nitroText;
    private Text offlineText;
    private Text moneyText;
    private Text garageTitle;
    private Text garageStats;
    private Button garageAction;
    private Text levelText;
    private Text resultHeading;
    private Text resultDetails;
    private Text startLabel;
    private Text freeDriveLabel;
    private Text menuHint;
    private Button previousLevelButton;
    private Button nextLevelButton;
    private Button garageButton;
    private GameObject[] scenery = new GameObject[3];
    private GameObject[] traffic = new GameObject[3];
    private readonly GameObject[] roads = new GameObject[3];
    private readonly Transform[] gates = new Transform[TrackManager.CheckpointCount + 1];
    private Transform checkpointBeacons;
    private readonly RivalDriver[] rivals = new RivalDriver[3];
    private Material groundMaterial;
    private Material parkMaterial;
    private Material harborWaterMaterial;
    private Material harborBackdropMaterial;
    private Mesh carBodyMesh;
    private Light sun;
    private Transform finishGantry;
    private Transform harborFerry;
    private float ferryPhase = 0.7f;
    private int selectedLevel;
    private int garageSelection;
    private bool resultShown;

    private void Start()
    {
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        CreateSystems();
        CreateEnvironment();
        CreateRaceCars();
        SelectLevel(0);
        CreateInterface();
        gameState.ChangeState(GameStateManager.GameState.MainMenu);
        Time.timeScale = 0f;
    }

    private void Update()
    {
        if (speedText == null || raceText == null || playerCar == null) return;

        if (menuPanel.activeSelf)
            offlineText.text = idleSystem.LastEarnings > 0
                ? "WHILE YOU WERE AWAY  + ¢ " + idleSystem.LastEarnings.ToString("N0") : "";

        if (race.IsRaceActive() && !gameState.IsPaused())
        {
            if (selectedLevel == 0)
            {
                ferryPhase = Mathf.Repeat(ferryPhase + Time.deltaTime * (Mathf.PI * 2f / 72f), Mathf.PI * 2f);
                PositionFerry();
            }
            int next = race.GetNextCheckpoint();
            string gate = next < TrackManager.CheckpointCount
                ? "CHECKPOINT " + (next + 1) + " / " + TrackManager.CheckpointCount : "FINISH LINE";
            speedText.text = Mathf.RoundToInt(playerCar.GetCurrentSpeed()).ToString("000");
            if (race.IsFreeDrive) raceText.text = "FREE DRIVE\nAUTO THROTTLE\n" + gate;
            else
            {
                string position = race.SplitPlace == 0 ? race.FieldSize + " RACERS"
                    : "SPLIT " + race.SplitPlace + "/" + race.FieldSize;
                raceText.text = "LAP " + Mathf.Min(race.GetCurrentLap() + 1, 3) + "/3     " + position
                    + "\n" + gate + "\nTIME LEFT  " + FormatTime(race.GetRemainingTime());
            }
            nitroText.text = "NITRO " + Mathf.RoundToInt(playerCar.GetNitroAmount() * 100f) + "%";
            nitroFlame.SetActive(playerCar.IsNitroActive());
            ShowCheckpointBeacons(next);
            if (Input.GetKeyDown(KeyCode.R)) RecoverPlayer();
            if (Input.GetKeyDown(KeyCode.Escape)) PauseRace();
        }

        if (race.IsRaceFinished() && !resultShown)
        {
            resultShown = true;
            HoldDriveButton.ResetAll();
            drivingHud.SetActive(false);
            checkpointBeacons.gameObject.SetActive(false);
            nitroFlame.SetActive(false);
            resultHeading.text = race.FinishPlace > 0 ? "PLACE  " + race.FinishPlace + " / " + race.FieldSize : "TIME EXPIRED";
            resultDetails.text = race.FinishPlace > 0
                ? "TIME  " + FormatTime(race.GetRaceTimer()) + "     REWARD  ¢ " + race.GetLastReward().ToString("N0")
                : "Complete all three laps before the timer runs out.";
            resultPanel.SetActive(true);
            gameState.ChangeState(GameStateManager.GameState.Results);
        }
    }

    private void CreateSystems()
    {
        var services = new GameObject("SpeedEmpire Services");
        player = services.AddComponent<PlayerManager>();
        gameState = services.AddComponent<GameStateManager>();
        services.AddComponent<AudioManager>();
        services.AddComponent<AdManager>();
        services.AddComponent<GameManager>().InitializeGame();
        idleSystem = services.AddComponent<IdleSystem>();
        idleSystem.Initialize(player);
    }

    private void CreateEnvironment()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.58f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.12f, 0.18f, 0.29f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0025f;

        sun = new GameObject("Sunset key light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.77f, 0.57f);
        sun.intensity = 1.35f;
        sun.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

        Material asphalt = MakeRoadMaterial();
        Material darkGround = MakeMaterial(new Color(0.055f, 0.095f, 0.12f));
        Material grass = MakeMaterial(new Color(0.055f, 0.21f, 0.17f));
        groundMaterial = darkGround;
        parkMaterial = grass;
        Material white = MakeMaterial(new Color(0.76f, 0.85f, 0.91f));
        Material red = MakeMaterial(new Color(0.7f, 0.06f, 0.055f));
        Material lane = MakeMaterial(new Color(0.78f, 0.78f, 0.72f));
        Material cyanGlow = MakeEmissive(Cyan, 1.4f);
        Material warmGlow = MakeEmissive(new Color(1f, 0.54f, 0.18f), 1.2f);

        CreatePrimitive("City ground", PrimitiveType.Cube, new Vector3(0f, -1.4f, 0f),
            new Vector3(520f, 2f, 520f), Quaternion.identity, darkGround, null);
        CreatePrimitive("Infield park", PrimitiveType.Cylinder, new Vector3(0f, -0.55f, 0f),
            new Vector3(88f, 0.5f, 55f), Quaternion.identity, grass, null);

        track = new GameObject("Track Manager").AddComponent<TrackManager>();
        Transform start = new GameObject("Grid position").transform;
        Transform finish = new GameObject("Finish line marker").transform;
        track.Configure(LevelNames[0], Vector3.zero, start, finish);
        for (int i = 0; i < roads.Length; i++)
        {
            track.SelectLayout(i, LevelNames[i]);
            roads[i] = CreateRoad(asphalt, red, white, lane);
        }
        track.SelectLayout(0, LevelNames[0]);
        for (int i = 0; i < scenery.Length; i++)
            scenery[i] = new GameObject(LevelNames[i] + " scenery");
        CreateStadiumDetails(cyanGlow, warmGlow, white, scenery[0].transform);
        CreateCity(cyanGlow, warmGlow, scenery[0].transform);
        CreateWaterfront(white, darkGround, warmGlow, scenery[0].transform);
        CreateTrees(MakeMaterial(new Color(0.06f, 0.30f, 0.21f)),
            MakeMaterial(new Color(0.18f, 0.12f, 0.08f)), scenery[0].transform);
        CreateRuralScenery(scenery[1].transform, true);
        CreateRuralScenery(scenery[2].transform, false);
        for (int i = 0; i < scenery.Length; i++)
        {
            track.SelectLayout(i, LevelNames[i]);
            CreateSpectatorStands(scenery[i].transform);
        }
        track.SelectLayout(0, LevelNames[0]);
        CreateFinishGate(cyanGlow, white);
        CreateCheckpointBeacons(warmGlow, white);
        CreateCamera();
    }

    private GameObject CreateRoad(Material asphalt, Material red, Material white, Material lane)
    {
        var root = new GameObject(track.GetTrackName() + " road");
        Mesh roadMesh = BuildRoadMesh(256, 6f);
        var road = new GameObject("Asphalt surface");
        road.transform.SetParent(root.transform, false);
        road.transform.position = new Vector3(0f, 0.03f, 0f);
        road.AddComponent<MeshFilter>().sharedMesh = roadMesh;
        road.AddComponent<MeshRenderer>().sharedMaterial = asphalt;
        road.AddComponent<MeshCollider>().sharedMesh = roadMesh;
        const int markers = 64;
        float curbLength = track.GetCircuitLength() / markers + 0.1f;
        for (int i = 0; i < markers; i++)
        {
            float progress = (i + 0.5f) / markers;
            Vector3 tangent = track.GetForwardAt(progress);
            Vector3 right = Vector3.Cross(Vector3.up, tangent);
            Vector3 center = track.GetWorldPointAt(progress, 0.075f);
            Quaternion rotation = Quaternion.LookRotation(tangent);
            CreatePrimitive("Outer rumble strip", PrimitiveType.Cube, center + right * 6f,
                new Vector3(1.0f, 0.08f, curbLength), rotation, i % 2 == 0 ? red : white, root.transform);
            CreatePrimitive("Inner rumble strip", PrimitiveType.Cube, center - right * 6f,
                new Vector3(1.0f, 0.08f, curbLength), rotation, i % 2 == 0 ? white : red, root.transform);
            CreatePrimitive("Circuit dash", PrimitiveType.Cube, track.GetWorldPointAt(progress, 0.095f),
                new Vector3(0.22f, 0.025f, curbLength * 0.5f), rotation, lane, root.transform);
        }
        return root;
    }

    private void CreateStadiumDetails(Material cyan, Material amber, Material white, Transform root)
    {
        for (int i = 0; i < 30; i++)
        {
            float angle = i * Mathf.PI * 2f / 30f;
            Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            Vector3 position = new Vector3(Mathf.Cos(angle) * 66f, 0f, Mathf.Sin(angle) * 50f);
            Quaternion facing = Quaternion.LookRotation(tangent);
            CreatePrimitive("Trackside lamp post", PrimitiveType.Cylinder,
                position + Vector3.up * 4f, new Vector3(0.16f, 4f, 0.16f),
                facing, white, root);
            CreatePrimitive("Neon lamp", PrimitiveType.Sphere,
                position + Vector3.up * 8f + tangent * 0.8f,
                new Vector3(0.55f, 0.18f, 0.18f), facing, i % 3 == 0 ? amber : cyan, root);
        }
    }

    private void CreateSpectatorStands(Transform root)
    {
        Material concrete = MakeMaterial(new Color(0.35f, 0.38f, 0.4f));
        Material railing = MakeMaterial(new Color(0.58f, 0.62f, 0.64f));
        Material skin = MakeMaterial(new Color(0.68f, 0.46f, 0.34f));
        Material darkSkin = MakeMaterial(new Color(0.31f, 0.19f, 0.13f));
        Material trousers = MakeMaterial(new Color(0.08f, 0.1f, 0.15f));
        Material[] shirts =
        {
            MakeMaterial(new Color(0.67f, 0.14f, 0.12f)),
            MakeMaterial(new Color(0.14f, 0.29f, 0.48f)),
            MakeMaterial(new Color(0.72f, 0.68f, 0.55f)),
            MakeMaterial(new Color(0.16f, 0.37f, 0.24f))
        };
        for (int stand = 0; stand < 2; stand++)
        {
            float progress = SpectatorStandPlacement.Progress(stand);
            Vector3 center = track.GetWorldPointAt(progress);
            Vector3 forward = track.GetForwardAt(progress);
            SpectatorStandPlacement.GetOutward(center.x, center.z, forward.x, forward.z,
                out float outwardX, out float outwardZ);
            Vector3 outward = new Vector3(outwardX, 0f, outwardZ);
            Vector3 position = center + outward * SpectatorStandPlacement.Offset;
            Quaternion rotation = Quaternion.LookRotation(forward);
            CreatePrimitive("Spectator stand base", PrimitiveType.Cube,
                position + Vector3.up * 0.6f,
                new Vector3(SpectatorStandPlacement.Width, 1.2f, SpectatorStandPlacement.Length),
                rotation, concrete, root);
            CreatePrimitive("Stand safety rail", PrimitiveType.Cube,
                position - outward * 2.8f + Vector3.up * 2.1f,
                new Vector3(0.12f, 0.12f, 12f), rotation, railing, root);

            for (int row = 0; row < 2; row++)
            {
                for (int seat = 0; seat < 6; seat++)
                {
                    Vector3 feet = position + outward * (-1.35f + row * 2.3f)
                        + forward * (-4.5f + seat * 1.8f) + Vector3.up * 1.2f;
                    CreateSpectator(root, feet, Quaternion.LookRotation(-outward),
                        shirts[(seat + row + stand) % shirts.Length],
                        (seat + row) % 3 == 0 ? darkSkin : skin, trousers);
                }
            }
        }
    }

    private void CreateSpectator(Transform root, Vector3 feet, Quaternion rotation,
        Material shirt, Material skin, Material trousers)
    {
        Vector3 right = rotation * Vector3.right;
        CreatePrimitive("Spectator torso", PrimitiveType.Cube,
            feet + Vector3.up * 1.15f, new Vector3(0.48f, 0.65f, 0.26f),
            rotation, shirt, root);
        CreatePrimitive("Spectator head", PrimitiveType.Sphere,
            feet + Vector3.up * 1.68f, new Vector3(0.32f, 0.37f, 0.32f),
            rotation, skin, root);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive("Spectator arm", PrimitiveType.Cube,
                feet + right * (side * 0.31f) + Vector3.up * 1.12f,
                new Vector3(0.14f, 0.6f, 0.16f), rotation, shirt, root);
            CreatePrimitive("Spectator leg", PrimitiveType.Cube,
                feet + right * (side * 0.13f) + Vector3.up * 0.42f,
                new Vector3(0.18f, 0.84f, 0.2f), rotation, trousers, root);
        }
    }

    private void CreateCity(Material cyan, Material amber, Transform root)
    {
        Random.InitState(2408);
        for (int i = 0; i < 56; i++)
        {
            float angle = i * Mathf.PI * 2f / 56f;
            float radius = 81f + Random.Range(0f, 54f);
            float height = Random.Range(14f, i % 4 == 0 ? 70f : 38f);
            float width = Random.Range(7f, 15f);
            float depth = Random.Range(8f, 17f);
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            if (outward.z > 0.94f) continue; // Leave the north quay and ferry visible from the circuit.
            Vector3 position = outward * radius;
            position.y = height * 0.5f - 0.35f;
            Color[] palettes =
            {
                new Color(0.075f, 0.12f, 0.2f), new Color(0.11f, 0.15f, 0.24f),
                new Color(0.16f, 0.13f, 0.19f), new Color(0.08f, 0.19f, 0.23f)
            };
            Material facade = MakeMaterial(palettes[i % palettes.Length]);
            GameObject building = CreatePrimitive("Harbor tower " + (i + 1),
                PrimitiveType.Cube, position, new Vector3(width, height, depth),
                Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f), facade, root);
            AddWindows(building.transform, width, height, depth, i % 2 == 0 ? cyan : amber);
            CreatePrimitive("Tower crown", PrimitiveType.Cube,
                position + Vector3.up * (height * 0.52f), new Vector3(width + 0.8f, 0.7f, depth + 0.8f),
                building.transform.rotation, i % 3 == 0 ? amber : cyan, root);
        }
    }

    private void CreateWaterfront(Material paint, Material glass, Material lamp, Transform root)
    {
        harborWaterMaterial = MakeMaterial(new Color(0.028f, 0.20f, 0.29f));
        CreatePrimitive("Harbor basin", PrimitiveType.Cube, new Vector3(0f, -0.31f, 136f),
            new Vector3(130f, 0.16f, 158f), Quaternion.identity, harborWaterMaterial, root);
        CreatePrimitive("North quay", PrimitiveType.Cube, new Vector3(0f, 0.08f, 56.8f),
            new Vector3(130f, 0.76f, 1.4f), Quaternion.identity, glass, root);

        harborFerry = new GameObject("Harbor passenger ferry").transform;
        harborFerry.SetParent(root, false);
        for (int side = -1; side <= 1; side += 2)
            CreatePrimitive("Catamaran hull", PrimitiveType.Sphere, new Vector3(side * 1.8f, 0.2f, 0f),
                new Vector3(1.8f, 1.6f, 13f), Quaternion.identity, paint, harborFerry);
        CreatePrimitive("Passenger deck", PrimitiveType.Cube, new Vector3(0f, 1.0f, -0.3f),
            new Vector3(5.4f, 0.8f, 9.8f), Quaternion.identity, paint, harborFerry);
        CreatePrimitive("Cabin glazing", PrimitiveType.Cube, new Vector3(0f, 2.05f, -0.5f),
            new Vector3(4.5f, 1.45f, 6.8f), Quaternion.identity, glass, harborFerry);
        CreatePrimitive("Canopy", PrimitiveType.Cube, new Vector3(0f, 2.9f, -0.5f),
            new Vector3(5.4f, 0.28f, 7.8f), Quaternion.identity, paint, harborFerry);
        CreatePrimitive("Bridge light", PrimitiveType.Sphere, new Vector3(0f, 3.35f, 1.7f),
            new Vector3(0.36f, 0.6f, 0.36f), Quaternion.identity, lamp, harborFerry);
        PositionFerry();

        Shader shader = Resources.Load<Shader>("HarborHorizon");
        Texture2D skyline = Resources.Load<Texture2D>("HarborSkyline");
        if (shader == null || skyline == null) return;
        harborBackdropMaterial = new Material(shader) { mainTexture = skyline };
        harborBackdropMaterial.SetColor("_EdgeColor", HarborHaze);
        // The 3:2 image covers a single distant view. Its horizon sits near sea level.
        GameObject horizon = CreatePrimitive("Northern skyline", PrimitiveType.Quad,
            new Vector3(0f, 33.6f, 475f), new Vector3(840f, 560f, 1f), Quaternion.identity, harborBackdropMaterial, root);
        Renderer renderer = horizon.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void PositionFerry()
    {
        float sine = Mathf.Sin(ferryPhase);
        float cosine = Mathf.Cos(ferryPhase);
        harborFerry.SetPositionAndRotation(new Vector3(40f * sine, 0f, 91f + 9f * cosine),
            Quaternion.LookRotation(new Vector3(40f * cosine, 0f, -9f * sine)));
    }

    private void OnDestroy()
    {
        if (harborBackdropMaterial != null) Destroy(harborBackdropMaterial);
        if (harborWaterMaterial != null) Destroy(harborWaterMaterial);
    }

    private void AddWindows(Transform building, float width, float height, float depth, Material glow)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        int rows = Mathf.Clamp(Mathf.FloorToInt(height / 4f), 3, 12);
        int columns = Mathf.Clamp(Mathf.FloorToInt(width / 1.7f), 3, 8);
        float bottom = -height * 0.43f;
        float front = -depth * 0.502f;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                if ((row + column * 3) % 7 == 0) continue;
                float x = (-width * 0.42f + column * (width * 0.84f / columns)) / width;
                float y = (bottom + row * (height * 0.84f / rows)) / height;
                float z = front / depth;
                AddQuad(vertices, triangles, new Vector3(x, y, z),
                    new Vector3(x, y + 0.035f, z),
                    new Vector3(x + 0.055f, y + 0.035f, z),
                    new Vector3(x + 0.055f, y, z));
            }
        }

        var mesh = new Mesh { name = "Glowing window grid" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        var windows = new GameObject("Window lights");
        windows.transform.SetParent(building, false);
        windows.AddComponent<MeshFilter>().sharedMesh = mesh;
        windows.AddComponent<MeshRenderer>().sharedMaterial = glow;
    }

    private void CreateTrees(Material foliage, Material trunk, Transform root)
    {
        for (int i = 0; i < 34; i++)
        {
            float angle = i * Mathf.PI * 2f / 34f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * 23f, 0f, Mathf.Sin(angle) * 15f);
            CreatePrimitive("Park tree trunk", PrimitiveType.Cylinder, position + Vector3.up * 2f,
                new Vector3(0.42f, 2f, 0.42f), Quaternion.identity, trunk, root);
            CreatePrimitive("Park tree canopy", PrimitiveType.Sphere, position + Vector3.up * 4.5f,
                new Vector3(3.2f, 4.5f, 3.2f), Quaternion.identity, foliage, root);
        }
    }

    private void CreateRuralScenery(Transform root, bool desert)
    {
        Material terrain = MakeMaterial(desert
            ? new Color(0.52f, 0.30f, 0.17f) : new Color(0.14f, 0.27f, 0.24f));
        Material trees = MakeMaterial(desert
            ? new Color(0.20f, 0.34f, 0.17f) : new Color(0.035f, 0.23f, 0.13f));
        Material wood = MakeMaterial(new Color(0.24f, 0.14f, 0.08f));
        Random.State savedState = Random.state;
        Random.InitState(desert ? 1850 : 936);
        for (int i = 0; i < 48; i++)
        {
            float angle = i * Mathf.PI * 2f / 48f;
            float distance = Random.Range(78f, 150f);
            Vector3 position = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
            float height = Random.Range(8f, 28f);
            CreatePrimitive(desert ? "Sandstone mesa" : "Mountain",
                PrimitiveType.Sphere, position + Vector3.up * (height * 0.28f),
                new Vector3(Random.Range(15f, 30f), height, Random.Range(16f, 28f)),
                Quaternion.identity, terrain, root);
        }
        for (int i = 0; i < 38; i++)
        {
            float angle = i * Mathf.PI * 2f / 38f;
            float radiusX = i % 2 == 0 ? 89f : 22f;
            float radiusZ = i % 2 == 0 ? 68f : 10f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radiusX, 0f, Mathf.Sin(angle) * radiusZ);
            CreatePrimitive(desert ? "Cactus trunk" : "Pine trunk", PrimitiveType.Cylinder,
                position + Vector3.up * 2.4f, new Vector3(0.42f, 2.4f, 0.42f),
                Quaternion.identity, desert ? trees : wood, root);
            CreatePrimitive(desert ? "Cactus arm" : "Pine canopy", desert ? PrimitiveType.Cube : PrimitiveType.Sphere,
                position + Vector3.up * 4.5f, desert ? new Vector3(2f, 0.5f, 0.5f) : new Vector3(4f, 6f, 4f),
                Quaternion.identity, trees, root);
        }
        Random.state = savedState;
    }

    private void CreateFinishGate(Material glow, Material white)
    {
        finishGantry = new GameObject("Finish gantry").transform;
        CreatePrimitive("Finish gantry left", PrimitiveType.Cube, new Vector3(-6.8f, 4.2f, 0f),
            new Vector3(0.6f, 8f, 0.6f), Quaternion.identity, white, finishGantry);
        CreatePrimitive("Finish gantry right", PrimitiveType.Cube, new Vector3(6.8f, 4.2f, 0f),
            new Vector3(0.6f, 8f, 0.6f), Quaternion.identity, white, finishGantry);
        CreatePrimitive("Neon finish gantry", PrimitiveType.Cube, new Vector3(0f, 8.1f, 0f),
            new Vector3(14.2f, 0.65f, 0.8f), Quaternion.identity, glow, finishGantry);
    }

    private void CreateCamera()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 700f;
        camera.backgroundColor = Night;
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.AddComponent<AudioListener>();
        chaseCamera = cameraObject.AddComponent<CameraController>();
    }

    private void CreateCheckpointBeacons(Material light, Material post)
    {
        checkpointBeacons = new GameObject("Next checkpoint").transform;
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive("Post", PrimitiveType.Cube, new Vector3(side * 7.55f, 0.25f, 0f),
                new Vector3(0.25f, 2.5f, 0.32f), Quaternion.identity, post, checkpointBeacons);
            for (int arm = -1; arm <= 1; arm += 2)
            {
                CreatePrimitive("Amber chevron", PrimitiveType.Cube,
                    new Vector3(side * 7.2f, 1.5f + arm * 0.22f, 0f),
                    new Vector3(1.05f, 0.19f, 0.32f), Quaternion.Euler(0f, 0f, side * arm * 26f),
                    light, checkpointBeacons);
            }
        }
        checkpointBeacons.gameObject.SetActive(false);
    }

    private void ShowCheckpointBeacons(int next)
    {
        bool show = next < TrackManager.CheckpointCount;
        if (show && checkpointBeacons.parent != gates[next + 1])
            checkpointBeacons.SetParent(gates[next + 1], false);
        if (checkpointBeacons.gameObject.activeSelf != show)
            checkpointBeacons.gameObject.SetActive(show);
    }

    private void CreateRaceCars()
    {
        GameObject car = BuildCar("Player car", carColors[0]);
        car.transform.position = track.GetStartPosition();
        car.transform.rotation = track.GetStartRotation();
        var body = car.GetComponent<Rigidbody>();
        body.mass = 1250f;
        body.drag = 0.15f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.constraints = RigidbodyConstraints.FreezePositionY
            | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        playerCar = car.AddComponent<CarController>();
        driverInput = car.AddComponent<InputHandler>();
        carBody = car;
        nitroFlame = CreatePrimitive("Nitro exhaust flame", PrimitiveType.Sphere,
            car.transform.TransformPoint(new Vector3(0f, 0.1f, -2.8f)),
            new Vector3(0.7f, 0.45f, 1.7f), car.transform.rotation,
            MakeEmissive(Cyan, 2f), car.transform);
        nitroFlame.SetActive(false);

        race = new GameObject("Race Manager").AddComponent<RaceManager>();
        race.Configure(track, playerCar, 3, false);
        CreateRaceGate(-1, 0f);
        for (int i = 0; i < TrackManager.CheckpointCount; i++)
            CreateRaceGate(i, TrackManager.GateProgress(i + 1));

        for (int i = 0; i < 3; i++)
        {
            GameObject rival = BuildCar("Rival " + (i + 1), carColors[i + 1]);
            rivals[i] = rival.AddComponent<RivalDriver>();
            float grid = i == 0 ? 0.046f : 0.07f;
            float lane = i == 1 ? 2.25f : -2.25f;
            rivals[i].Initialize(track, grid, 86f + i * 11f, lane);
            race.RegisterRival(rivals[i]);
        }

        chaseCamera.SetTargetCar(car.transform);
        ApplySelectedCar();
        CreateTraffic();
    }

    private void CreateRaceGate(int index, float progress)
    {
        var gate = new GameObject(index < 0 ? "Finish line trigger" : "Checkpoint " + (index + 1));
        gates[index + 1] = gate.transform;
        gate.transform.SetPositionAndRotation(track.GetWorldPointAt(progress, 1.1f),
            Quaternion.LookRotation(track.GetForwardAt(progress)));
        var gateCollider = gate.AddComponent<BoxCollider>();
        gateCollider.isTrigger = true;
        gateCollider.size = new Vector3(17f, 3f, 2f);
        gate.AddComponent<RuntimeRaceGate>().Initialize(race, playerCar, index);
    }

    private void CreateTraffic()
    {
        for (int level = 0; level < traffic.Length; level++)
        {
            track.SelectLayout(level, LevelNames[level]);
            traffic[level] = new GameObject(LevelNames[level] + " traffic");
            int count = level == 0 ? 4 : level == 1 ? 6 : 8;
            for (int i = 0; i < count; i++)
            {
                bool motorcycle = level > 0 && i % 3 == 1;
                bool oncoming = level == 2 && i % 2 == 1;
                GameObject vehicle = motorcycle
                    ? BuildMotorcycle("Traffic motorcycle " + i, carColors[(i + 2) % carColors.Length])
                    : BuildCar("Traffic car " + i, carColors[(i + 1) % carColors.Length]);
                vehicle.transform.SetParent(traffic[level].transform, false);
                TrafficDriver driver = vehicle.AddComponent<TrafficDriver>();
                driver.Initialize(track, 0.12f + i * (0.8f / count),
                    55f + (i % 3) * 9f, oncoming ? -1 : 1, oncoming ? -2.6f : 2.6f);
            }
            CreateHazards(traffic[level].transform, level);
        }
        track.SelectLayout(0, LevelNames[0]);
    }

    private void CreateHazards(Transform root, int level)
    {
        Material orange = MakeMaterial(new Color(0.95f, 0.29f, 0.05f));
        Material stripe = MakeMaterial(new Color(0.9f, 0.9f, 0.85f));
        for (int i = 0; i < level + 2; i++)
        {
            float progress = 0.18f + i * 0.21f;
            Vector3 forward = track.GetForwardAt(progress);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 position = track.GetWorldPointAt(progress, 0.55f)
                + right * (i % 2 == 0 ? -3.4f : 3.4f);
            GameObject barrel = CreatePrimitive("Movable roadwork barrel", PrimitiveType.Cylinder,
                position, new Vector3(1f, 0.55f, 1f), Quaternion.identity, orange, root, true);
            CreatePrimitive("Reflective barrel stripe", PrimitiveType.Cylinder,
                position + Vector3.up * 0.15f, new Vector3(1.02f, 0.09f, 1.02f),
                Quaternion.identity, stripe, barrel.transform);
            Rigidbody body = barrel.AddComponent<Rigidbody>();
            body.mass = 50f;
            body.useGravity = false;
            body.drag = 2f;
            body.constraints = RigidbodyConstraints.FreezePositionY
                | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            barrel.AddComponent<ResettableHazard>();
        }
    }

    private GameObject BuildMotorcycle(string name, Color paint)
    {
        var root = new GameObject(name);
        Material frame = MakeMaterial(paint);
        Material black = MakeMaterial(new Color(0.025f, 0.03f, 0.035f));
        Material helmet = MakeMaterial(new Color(0.8f, 0.85f, 0.88f));
        for (int axle = -1; axle <= 1; axle += 2)
            CreatePrimitive("Motorcycle wheel", PrimitiveType.Cylinder,
                new Vector3(0f, -0.02f, axle * 1.05f), new Vector3(0.8f, 0.14f, 0.8f),
                Quaternion.Euler(0f, 0f, 90f), black, root.transform);
        CreatePrimitive("Motorcycle frame", PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f),
            new Vector3(0.48f, 0.45f, 1.9f), Quaternion.identity, frame, root.transform);
        CreatePrimitive("Rider body", PrimitiveType.Cube, new Vector3(0f, 0.85f, -0.2f),
            new Vector3(0.62f, 0.9f, 0.6f), Quaternion.Euler(18f, 0f, 0f), black, root.transform);
        CreatePrimitive("Rider helmet", PrimitiveType.Sphere, new Vector3(0f, 1.43f, 0.1f),
            new Vector3(0.5f, 0.5f, 0.5f), Quaternion.identity, helmet, root.transform);
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.35f, 0f);
        box.size = new Vector3(0.8f, 1.5f, 2.5f);
        root.AddComponent<Rigidbody>().useGravity = false;
        return root;
    }

    private GameObject BuildCar(string name, Color paint)
    {
        Material bodyMaterial = MakeMaterial(paint);
        Material glass = MakeMaterial(new Color(0.018f, 0.08f, 0.12f));
        Material tire = MakeMaterial(new Color(0.018f, 0.02f, 0.025f));
        Material metal = MakeMaterial(new Color(0.35f, 0.45f, 0.5f));
        Material light = MakeEmissive(new Color(0.5f, 0.9f, 1f), 1.6f);
        Material tailLight = MakeEmissive(new Color(0.8f, 0.025f, 0.015f), 0.8f);
        GameObject root = new GameObject(name);
        CreateCarBody(root.transform, bodyMaterial);
        CreatePrimitive("Cockpit", PrimitiveType.Cube, new Vector3(0f, 0.82f, -0.05f),
            new Vector3(1.38f, 0.50f, 1.5f), Quaternion.identity, glass, root.transform, false);
        CreatePrimitive("Windshield", PrimitiveType.Cube, new Vector3(0f, 0.7f, 0.82f),
            new Vector3(1.38f, 0.1f, 0.75f), Quaternion.Euler(25f, 0f, 0f), glass, root.transform);
        CreatePrimitive("Rear window", PrimitiveType.Cube, new Vector3(0f, 0.7f, -0.92f),
            new Vector3(1.38f, 0.1f, 0.65f), Quaternion.Euler(-25f, 0f, 0f), glass, root.transform);
        CreatePrimitive("Rear spoiler", PrimitiveType.Cube, new Vector3(0f, 0.82f, -1.8f),
            new Vector3(2.15f, 0.12f, 0.4f), Quaternion.identity, bodyMaterial, root.transform, false);
        CreatePrimitive("Front splitter", PrimitiveType.Cube, new Vector3(0f, -0.02f, 2.05f),
            new Vector3(2.25f, 0.12f, 0.3f), Quaternion.identity, metal, root.transform, false);
        var wheelPivots = new Transform[4];
        int wheelIndex = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var pivot = new GameObject("Wheel pivot").transform;
                pivot.SetParent(root.transform, false);
                pivot.localPosition = new Vector3(side * 1.02f, -0.06f, axle * 1.38f);
                wheelPivots[wheelIndex++] = pivot;
                CreatePrimitive("Performance tire", PrimitiveType.Cylinder,
                    new Vector3(side * 1.02f, -0.06f, axle * 1.38f),
                    new Vector3(0.82f, 0.28f, 0.82f), Quaternion.Euler(0f, 0f, 90f),
                    tire, pivot, false);
                CreatePrimitive("Wheel hub", PrimitiveType.Cylinder,
                    new Vector3(side * 1.18f, -0.06f, axle * 1.38f),
                    new Vector3(0.42f, 0.3f, 0.42f), Quaternion.Euler(0f, 0f, 90f),
                    metal, pivot, false);
            }
            CreatePrimitive("Headlamp", PrimitiveType.Cube, new Vector3(side * 0.64f, 0.17f, 2.04f),
                new Vector3(0.55f, 0.16f, 0.08f), Quaternion.identity, light, root.transform, false);
            CreatePrimitive("Tail lamp", PrimitiveType.Cube, new Vector3(side * 0.64f, 0.2f, -2.16f),
                new Vector3(0.55f, 0.13f, 0.08f), Quaternion.identity, tailLight, root.transform);
            CreatePrimitive("Side mirror", PrimitiveType.Cube, new Vector3(side * 0.92f, 0.65f, 0.53f),
                new Vector3(0.3f, 0.14f, 0.25f), Quaternion.identity, metal, root.transform);
        }

        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.24f, 0f);
        collider.size = new Vector3(2.1f, 0.85f, 4.5f);
        root.AddComponent<Rigidbody>().useGravity = false;
        root.AddComponent<WheelVisuals>().Initialize(wheelPivots, 0.41f);
        return root;
    }

    private void CreateCarBody(Transform parent, Material material)
    {
        if (carBodyMesh == null)
        {
            CarBodyGeometry.Build(out CarBodyGeometry.Point[] points, out int[] triangles);
            Vector3[] vertices = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
                vertices[i] = new Vector3(points[i].X, points[i].Y, points[i].Z);
            carBodyMesh = new Mesh { name = "Sports car body" };
            carBodyMesh.vertices = vertices;
            carBodyMesh.triangles = triangles;
            carBodyMesh.RecalculateNormals();
            carBodyMesh.RecalculateBounds();
        }
        var body = new GameObject("Chassis");
        body.transform.SetParent(parent, false);
        body.AddComponent<MeshFilter>().sharedMesh = carBodyMesh;
        body.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private void CreateInterface()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var eventSystem = new GameObject("Event System");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        GameObject canvasObject = new GameObject("SpeedEmpire HUD");
        canvasObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        var safeArea = new GameObject("Safe Area", typeof(RectTransform), typeof(ScreenSafeArea));
        safeArea.transform.SetParent(canvasObject.transform, false);
        safeArea.GetComponent<ScreenSafeArea>().Refresh();

        drivingHud = new GameObject("Driving HUD", typeof(RectTransform));
        RectTransform hudRect = drivingHud.GetComponent<RectTransform>();
        hudRect.SetParent(safeArea.transform, false);
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.offsetMin = hudRect.offsetMax = Vector2.zero;
        CreateRaceHud(hudRect);
        drivingHud.SetActive(false);
        CreateMenu(safeArea.transform);
        CreateGarage(safeArea.transform);
        CreateResults(safeArea.transform);
    }

    private void CreateRaceHud(Transform parent)
    {
        var topLeft = CreatePanel("Race info", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(440f, 145f), new Vector2(250f, -90f), new Color(0.025f, 0.07f, 0.12f, 0.84f));
        speedText = CreateText(topLeft.transform, "000", 54, Color.white,
            new Vector2(0f, 0.50f), new Vector2(0.32f, 1f), Vector2.zero);
        CreateText(topLeft.transform, "KM/H", 18, Cyan, new Vector2(0f, 0f),
            new Vector2(0.32f, 0.48f), new Vector2(0f, 15f));
        nitroText = CreateText(topLeft.transform, "NITRO 100%", 14, Cyan,
            new Vector2(0f, 0f), new Vector2(0.32f, 0.28f), Vector2.zero);
        raceText = CreateText(topLeft.transform, "LAP 1 / 3", 20, Color.white,
            new Vector2(0.33f, 0f), new Vector2(1f, 1f), new Vector2(10f, 0f));
        raceText.alignment = TextAnchor.MiddleLeft;

        moneyText = CreateText(parent, "¢ 5,000", 23, new Color(1f, 0.79f, 0.25f),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-175f, -50f), new Vector2(290f, 55f));
        moneyText.alignment = TextAnchor.MiddleRight;

        CreateButton(parent, "PAUSE", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(105f, 74f), new Vector2(-78f, -125f), new Color(0.04f, 0.14f, 0.2f, 0.9f),
            () => PauseRace(), 19);
        CreateButton(parent, "RESET", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(105f, 74f), new Vector2(-198f, -125f), new Color(0.04f, 0.14f, 0.2f, 0.9f),
            RecoverPlayer, 19);
        CreateHoldButton(parent, "◀", new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(110f, 105f), new Vector2(91f, 105f), -1f, false, false);
        CreateHoldButton(parent, "▶", new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(110f, 105f), new Vector2(220f, 105f), 1f, false, false);
        throttleButton = CreateHoldButton(parent, "THROTTLE", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(180f, 112f), PrimaryPedalPosition, 0f, true, false);
        brakeControl = CreateHoldButton(parent, "BRAKE", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(130f, 105f), SecondaryPedalPosition, 0f, false, false, true).GetComponent<RectTransform>();
        CreateHoldButton(parent, "NITRO", new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(145f, 82f), new Vector2(-155f, 232f), 0f, false, true);
    }

    private void CreateMenu(Transform parent)
    {
        menuPanel = CreatePanel("Main menu", parent, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, new Color(0.008f, 0.025f, 0.055f, 0.94f));
        CreateText(menuPanel.transform, "SPEED", 40, Color.white, new Vector2(0.5f, 0.84f),
            new Vector2(0.5f, 0.84f), new Vector2(0f, 45f), new Vector2(480f, 70f));
        CreateText(menuPanel.transform, "EMPIRE", 96, Cyan, new Vector2(0.5f, 0.74f),
            new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(800f, 120f));
        levelText = CreateText(menuPanel.transform, LevelNames[selectedLevel], 23,
            new Color(0.64f, 0.78f, 0.87f), new Vector2(0.5f, 0.65f),
            new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(720f, 45f));
        previousLevelButton = CreateButton(menuPanel.transform, "<", new Vector2(0.25f, 0.65f),
            new Vector2(0.25f, 0.65f), new Vector2(70f, 55f), Vector2.zero,
            new Color(0.07f, 0.16f, 0.24f), () => SelectLevel(selectedLevel - 1), 28);
        nextLevelButton = CreateButton(menuPanel.transform, ">", new Vector2(0.75f, 0.65f),
            new Vector2(0.75f, 0.65f), new Vector2(70f, 55f), Vector2.zero,
            new Color(0.07f, 0.16f, 0.24f), () => SelectLevel(selectedLevel + 1), 28);
        menuHint = CreateText(menuPanel.transform, "RACE THREE LAPS OR EXPLORE AT YOUR OWN PACE",
            20, new Color(0.64f, 0.72f, 0.8f), new Vector2(0.5f, 0.59f),
            new Vector2(0.5f, 0.59f), Vector2.zero, new Vector2(760f, 42f));
        Button startButton = CreateButton(menuPanel.transform, "START RACE", new Vector2(0.35f, 0.46f),
            new Vector2(0.35f, 0.46f), new Vector2(320f, 82f), Vector2.zero,
            new Color(0.02f, 0.48f, 0.62f), StartRace, 28);
        startLabel = startButton.GetComponentInChildren<Text>();
        Button freeDrive = CreateButton(menuPanel.transform, "FREE DRIVE", new Vector2(0.65f, 0.46f),
            new Vector2(0.65f, 0.46f), new Vector2(320f, 82f), Vector2.zero,
            new Color(0.07f, 0.24f, 0.30f), SelectFreeDriveOrExit, 28);
        freeDriveLabel = freeDrive.GetComponentInChildren<Text>();
        garageButton = CreateButton(menuPanel.transform, "GARAGE", new Vector2(0.5f, 0.34f),
            new Vector2(0.5f, 0.34f), new Vector2(330f, 68f), Vector2.zero,
            new Color(0.07f, 0.16f, 0.24f), OpenGarage, 23);
        offlineText = CreateText(menuPanel.transform, "", 18, new Color(1f, 0.79f, 0.25f),
            new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(760f, 38f));
        CreateText(menuPanel.transform, "WASD / ARROWS TO DRIVE     SPACE TO BOOST     R TO RESET",
            17, new Color(0.68f, 0.78f, 0.86f), new Vector2(0.5f, 0.16f),
            new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(760f, 38f));
        CreateText(menuPanel.transform, "TOUCH CONTROLS AVAILABLE IN RACE",
            14, new Color(0.38f, 0.57f, 0.67f), new Vector2(0.5f, 0.11f),
            new Vector2(0.5f, 0.11f), Vector2.zero, new Vector2(600f, 32f));
    }

    private void CreateGarage(Transform parent)
    {
        garagePanel = CreatePanel("Garage", parent, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, new Color(0.008f, 0.025f, 0.055f, 0.96f));
        CreateText(garagePanel.transform, "DRIVER GARAGE", 44, Cyan,
            new Vector2(0.5f, 0.81f), new Vector2(0.5f, 0.81f), Vector2.zero, new Vector2(700f, 70f));
        garageTitle = CreateText(garagePanel.transform, "", 38, Color.white,
            new Vector2(0.5f, 0.63f), new Vector2(0.5f, 0.63f), Vector2.zero, new Vector2(500f, 60f));
        garageStats = CreateText(garagePanel.transform, "", 22, new Color(0.7f, 0.82f, 0.88f),
            new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(800f, 55f));
        CreateButton(garagePanel.transform, "‹", new Vector2(0.26f, 0.61f), new Vector2(0.26f, 0.61f),
            new Vector2(90f, 80f), Vector2.zero, new Color(0.08f, 0.19f, 0.27f),
            () => ChangeGarageCar(-1), 42);
        CreateButton(garagePanel.transform, "›", new Vector2(0.74f, 0.61f), new Vector2(0.74f, 0.61f),
            new Vector2(90f, 80f), Vector2.zero, new Color(0.08f, 0.19f, 0.27f),
            () => ChangeGarageCar(1), 42);
        garageAction = CreateButton(garagePanel.transform, "SELECT CAR", new Vector2(0.5f, 0.36f),
            new Vector2(0.5f, 0.36f), new Vector2(360f, 76f), Vector2.zero,
            new Color(0.02f, 0.48f, 0.62f), SelectOrBuyCar, 24);
        CreateButton(garagePanel.transform, "BACK", new Vector2(0.5f, 0.21f),
            new Vector2(0.5f, 0.21f), new Vector2(240f, 60f), Vector2.zero,
            new Color(0.07f, 0.16f, 0.24f), CloseGarage, 20);
        garagePanel.SetActive(false);
    }

    private void CreateResults(Transform parent)
    {
        resultPanel = CreatePanel("Race results", parent, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, new Color(0.008f, 0.025f, 0.055f, 0.96f));
        CreateText(resultPanel.transform, "CHECKERED FLAG", 34, Cyan,
            new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(700f, 60f));
        resultHeading = CreateText(resultPanel.transform, "RACE COMPLETE", 72, Color.white,
            new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(900f, 100f));
        resultDetails = CreateText(resultPanel.transform, "", 24,
            new Color(0.65f, 0.78f, 0.86f), new Vector2(0.5f, 0.44f),
            new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(620f, 48f));
        CreateButton(resultPanel.transform, "RACE AGAIN", new Vector2(0.35f, 0.3f),
            new Vector2(0.35f, 0.3f), new Vector2(320f, 76f), Vector2.zero,
            new Color(0.02f, 0.48f, 0.62f), StartRace, 24);
        CreateButton(resultPanel.transform, "BACK TO MENU", new Vector2(0.65f, 0.3f),
            new Vector2(0.65f, 0.3f), new Vector2(320f, 76f), Vector2.zero,
            new Color(0.07f, 0.16f, 0.24f), ReturnToMenu, 24);
        resultPanel.SetActive(false);
    }

    private void StartRace()
    {
        if (gameState.IsPaused())
        {
            gameState.ResumeGame();
            OpenDrivingHud();
            return;
        }
        BeginDrive(false);
    }

    private void SelectFreeDriveOrExit()
    {
        if (gameState.IsPaused()) ReturnToMenu();
        else BeginDrive(true);
    }

    private void BeginDrive(bool freeDrive)
    {
        resultShown = false;
        gameState.ChangeState(GameStateManager.GameState.InRace);
        if (freeDrive) race.InitializeFreeDrive();
        else race.InitializeRace();
        throttleButton.SetActive(!freeDrive);
        brakeControl.anchoredPosition = freeDrive ? PrimaryPedalPosition : SecondaryPedalPosition;
        moneyText.gameObject.SetActive(!freeDrive);
        chaseCamera.SetSteadyView(freeDrive);
        chaseCamera.SetTargetCar(playerCar.transform);
        traffic[selectedLevel].SetActive(!freeDrive);
        foreach (RivalDriver rival in rivals)
        {
            rival.gameObject.SetActive(!freeDrive);
            if (!freeDrive) rival.ResetDriver();
        }
        if (!freeDrive)
        {
            foreach (TrafficDriver vehicle in traffic[selectedLevel].GetComponentsInChildren<TrafficDriver>())
                vehicle.ResetVehicle();
            foreach (ResettableHazard hazard in traffic[selectedLevel].GetComponentsInChildren<ResettableHazard>())
                hazard.ResetHazard();
        }
        OpenDrivingHud();
    }

    private void OpenDrivingHud()
    {
        HoldDriveButton.ResetAll();
        driverInput.SetAutoThrottle(race.IsFreeDrive);
        if (!race.IsFreeDrive) moneyText.text = "¢ " + player.GetPlayerData().coins.ToString("N0");
        resultPanel.SetActive(false);
        menuPanel.SetActive(false);
        garagePanel.SetActive(false);
        drivingHud.SetActive(true);
        ShowCheckpointBeacons(race.GetNextCheckpoint());
        SetPauseMenu(false);
    }

    private void RecoverPlayer()
    {
        if (!race.IsRaceActive() || gameState.IsPaused()) return;
        race.ResetPlayerToTrack();
        chaseCamera.SetTargetCar(playerCar.transform);
    }

    private void PauseRace()
    {
        if (race != null && race.IsRaceActive()
            && gameState.GetCurrentState() == GameStateManager.GameState.InRace)
        {
            menuPanel.SetActive(true);
            gameState.PauseGame();
            HoldDriveButton.ResetAll();
            drivingHud.SetActive(false);
            SetPauseMenu(true);
        }
    }

    private void SetPauseMenu(bool paused)
    {
        startLabel.text = paused ? (race.IsFreeDrive ? "RESUME DRIVE" : "RESUME RACE") : "START RACE";
        freeDriveLabel.text = paused ? "BACK TO MENU" : "FREE DRIVE";
        menuHint.text = paused ? "PAUSED" : "RACE THREE LAPS OR EXPLORE AT YOUR OWN PACE";
        previousLevelButton.interactable = !paused;
        nextLevelButton.interactable = !paused;
        garageButton.interactable = !paused;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && gameState != null)
            PauseRace();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && gameState != null)
            PauseRace();
    }

    private void OpenGarage()
    {
        if (gameState.IsPaused()) return;
        garageSelection = Mathf.Clamp(player.GetPlayerData().selectedCar, 0, CarNames.Length - 1);
        menuPanel.SetActive(false);
        garagePanel.SetActive(true);
        RefreshGarage();
    }

    private void ChangeGarageCar(int delta)
    {
        garageSelection = (garageSelection + delta + CarNames.Length) % CarNames.Length;
        RefreshGarage();
    }

    private void RefreshGarage()
    {
        bool owned = player.IsCarUnlocked(garageSelection);
        garageTitle.text = CarNames[garageSelection] + (owned ? "" : "  /  LOCKED");
        garageTitle.color = carColors[garageSelection];
        garageStats.text = "TOP SPEED  " + (190 + garageSelection * 11) + " KM/H"
            + "      LAUNCH  " + (95 + garageSelection * 8)
            + "      HANDLING  " + (105 + garageSelection * 5);
        garageAction.GetComponentInChildren<Text>().text = owned
            ? (player.GetPlayerData().selectedCar == garageSelection ? "CURRENT CAR" : "SELECT CAR")
            : "UNLOCK  /  ¢ " + (5000 + garageSelection * 7500).ToString("N0");
    }

    private void SelectOrBuyCar()
    {
        int cost = 5000 + garageSelection * 7500;
        if (!player.TrySelectOrPurchaseCar(garageSelection, cost))
        {
            garageStats.text = "NOT ENOUGH COINS  /  EARN MORE BY FINISHING RACES";
            return;
        }
        ApplySelectedCar();
        RefreshGarage();
    }

    private void ApplySelectedCar()
    {
        int selection = player.GetPlayerData().selectedCar;
        if (selection < 0 || selection >= CarNames.Length || !player.IsCarUnlocked(selection))
            selection = 0;
        playerCar.SetCarData(new CarData
        {
            speed = 190 + selection * 11,
            acceleration = 95 + selection * 8,
            handling = 105 + selection * 5
        });
        SetCarPaint(carBody, carColors[selection]);
    }

    private void SelectLevel(int index)
    {
        if (gameState.IsPaused()) return;
        selectedLevel = (index % LevelNames.Length + LevelNames.Length) % LevelNames.Length;
        track.SelectLayout(selectedLevel, LevelNames[selectedLevel]);
        finishGantry.SetPositionAndRotation(track.GetWorldPointAt(0f),
            Quaternion.LookRotation(track.GetForwardAt(0f)));
        for (int i = 0; i < scenery.Length; i++)
        {
            scenery[i].SetActive(i == selectedLevel);
            traffic[i].SetActive(i == selectedLevel);
            roads[i].SetActive(i == selectedLevel);
        }
        for (int i = 0; i < gates.Length; i++)
        {
            float progress = TrackManager.GateProgress(i);
            gates[i].SetPositionAndRotation(track.GetWorldPointAt(progress, 1.1f),
                Quaternion.LookRotation(track.GetForwardAt(progress)));
        }
        foreach (TrafficDriver vehicle in traffic[selectedLevel].GetComponentsInChildren<TrafficDriver>())
            vehicle.ResetVehicle();
        foreach (RivalDriver rival in rivals)
            rival.ResetDriver();
        playerCar.ResetCar(track.GetStartPosition(), track.GetStartRotation());
        chaseCamera.SetTargetCar(playerCar.transform);
        Color[] groundColors =
        {
            new Color(0.055f, 0.095f, 0.12f), new Color(0.52f, 0.32f, 0.18f),
            new Color(0.10f, 0.19f, 0.16f)
        };
        Color[] skyColors =
        {
            HarborHaze, new Color(0.65f, 0.39f, 0.24f),
            new Color(0.35f, 0.49f, 0.52f)
        };
        groundMaterial.color = groundColors[selectedLevel];
        parkMaterial.color = Color.Lerp(groundColors[selectedLevel], Color.green, 0.15f);
        RenderSettings.fogColor = skyColors[selectedLevel];
        RenderSettings.ambientLight = Color.Lerp(skyColors[selectedLevel], Color.white, 0.35f);
        Camera.main.backgroundColor = skyColors[selectedLevel];
        sun.color = selectedLevel == 1 ? new Color(1f, 0.68f, 0.42f) : Color.white;
        if (levelText != null)
            levelText.text = LevelNames[selectedLevel];
    }

    private void CloseGarage()
    {
        garagePanel.SetActive(false);
        menuPanel.SetActive(true);
    }

    private void ReturnToMenu()
    {
        HoldDriveButton.ResetAll();
        driverInput.SetAutoThrottle(false);
        drivingHud.SetActive(false);
        checkpointBeacons.gameObject.SetActive(false);
        nitroFlame.SetActive(false);
        resultPanel.SetActive(false);
        menuPanel.SetActive(true);
        gameState.ChangeState(GameStateManager.GameState.MainMenu);
        Time.timeScale = 0f;
        race.StopRace();
        resultShown = false;
        SetPauseMenu(false);
    }

    private static void SetCarPaint(GameObject car, Color color)
    {
        foreach (Renderer renderer in car.GetComponentsInChildren<Renderer>())
        {
            if (renderer.gameObject.name == "Chassis" || renderer.gameObject.name == "Front hood"
                || renderer.gameObject.name == "Rear spoiler")
            {
                renderer.material.color = color;
            }
        }
    }

    private Mesh BuildRoadMesh(int segments, float halfWidth)
    {
        var vertices = new Vector3[(segments + 1) * 2];
        var triangles = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float progress = (float)i / segments;
            Vector3 center = track.GetWorldPointAt(progress);
            Vector3 right = Vector3.Cross(Vector3.up, track.GetForwardAt(progress));
            vertices[i * 2] = center - right * halfWidth;
            vertices[i * 2 + 1] = center + right * halfWidth;
        }

        for (int i = 0; i < segments; i++)
        {
            int index = i * 6;
            int vertex = i * 2;
            triangles[index] = vertex;
            triangles[index + 1] = vertex + 2;
            triangles[index + 2] = vertex + 1;
            triangles[index + 3] = vertex + 1;
            triangles[index + 4] = vertex + 2;
            triangles[index + 5] = vertex + 3;
        }

        var mesh = new Mesh { name = track.GetTrackName() + " asphalt mesh" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddQuad(List<Vector3> vertices, List<int> triangles,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int index = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        vertices.Add(d);
        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
        triangles.Add(index);
        triangles.Add(index + 2);
        triangles.Add(index + 3);
    }

    private static GameObject CreatePrimitive(string name, PrimitiveType type,
        Vector3 position, Vector3 scale, Quaternion rotation, Material material,
        Transform parent, bool collider = false)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.SetPositionAndRotation(position, rotation);
        item.transform.localScale = scale;
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        if (!collider)
        {
            Collider primitiveCollider = item.GetComponent<Collider>();
            if (primitiveCollider != null) Destroy(primitiveCollider);
        }
        return item;
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Resources.Load<Shader>("SpeedEmpireLit");
        if (shader == null)
            throw new System.InvalidOperationException("The SpeedEmpireLit shader is missing from Resources.");
        var material = new Material(shader);
        material.color = color;
        material.SetFloat("_Glossiness", 0.35f);
        return material;
    }

    private static Material MakeRoadMaterial()
    {
        Shader shader = Resources.Load<Shader>("SpeedEmpireRoad");
        Texture2D texture = Resources.Load<Texture2D>("Asphalt001_Color");
        if (shader == null || texture == null)
            throw new System.InvalidOperationException("The SpeedEmpire road shader or asphalt texture is missing.");
        var material = new Material(shader);
        material.mainTexture = texture;
        material.color = new Color(0.82f, 0.82f, 0.82f);
        return material;
    }

    private static Material MakeEmissive(Color color, float intensity)
    {
        Material material = MakeMaterial(color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * intensity);
        return material;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 size, Vector2 position, Color color)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static Text CreateText(Transform parent, string value, int size, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2? dimensions = null)
    {
        var textObject = new GameObject("Text - " + value, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions ?? (anchorMin == anchorMax ? new Vector2(280f, 48f) : Vector2.zero);
        rect.anchoredPosition = position;
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.fontStyle = FontStyle.Bold;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(Transform parent, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position,
        Color color, UnityEngine.Events.UnityAction action, int fontSize)
    {
        var buttonObject = new GameObject("Button - " + label, typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = buttonObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        CreateText(buttonObject.transform, label, fontSize, Color.white,
            Vector2.zero, Vector2.one, Vector2.zero);
        return button;
    }

    private static GameObject CreateHoldButton(Transform parent, string label,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 position,
        float steering, bool throttle, bool nitro, bool brake = false)
    {
        Button button = CreateButton(parent, label, anchorMin, anchorMax,
            size, position, new Color(0.02f, 0.11f, 0.17f, 0.86f), () => { },
            throttle ? 18 : 32);
        var hold = button.gameObject.AddComponent<HoldDriveButton>();
        hold.Configure(steering, throttle, nitro, brake);
        return button.gameObject;
    }

    private static string FormatTime(float value)
    {
        int minutes = Mathf.FloorToInt(value / 60f);
        int seconds = Mathf.FloorToInt(value % 60f);
        return minutes.ToString("00") + ":" + seconds.ToString("00");
    }
}
