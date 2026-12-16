using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedEmpire
{
    public sealed class SpeedEmpireGame : MonoBehaviour
    {
        private enum ScreenState { Menu, Racing, Paused, Results }
        private enum SurfaceKind { Shoulder, Water, Terrain }
        private const float Length = 2200f;
        private const float RoadHalfWidth = GameRules.RoadHalfWidth;
        private const string SaveKey = "SpeedEmpire.Progress.v1";
        private const string SoundKey = "SpeedEmpire.SoundEnabled";
        private readonly Rect leftButton = new Rect(24, 427, 120, 86);
        private readonly Rect rightButton = new Rect(154, 427, 120, 86);
        private readonly Rect boostButton = new Rect(796, 417, 140, 96);
        private readonly List<Material> materials = new List<Material>();
        private readonly List<PhysicsMaterial> physicsMaterials = new List<PhysicsMaterial>();
        private readonly List<Mesh> generatedMeshes = new List<Mesh>();
        private readonly Transform[] rivals = new Transform[3];
        private readonly ArcadeVehicle[] rivalCars = new ArcadeVehicle[3];
        private readonly float[] rivalDistance = new float[3];
        private readonly float[] rivalLane = { -4.7f, 0f, 4.7f };
        private readonly Color[] carColors = { new Color(0.1f, 0.9f, 0.92f), new Color(1f, 0.38f, 0.25f), new Color(0.78f, 0.4f, 1f) };
        private readonly string[] panoramaNames = { "Environments/SunsetCoast", "Environments/CactusCanyon", "Environments/NeonCity" };
        private readonly Color[] skies = { new Color(0.55f, 0.79f, 0.93f), new Color(1f, 0.72f, 0.48f), new Color(0.24f, 0.22f, 0.48f) };
        private Progress progress;
        private ScreenState state;
        private GameObject world;
        private Mesh roadMesh;
        private Mesh backdropMesh;
        private Transform player;
        private ArcadeVehicle playerCar;
        private Transform skyDome;
        private Camera gameCamera;
        private AudioSource engine;
        private AudioSource music;
        private AudioSource effects;
        private AudioClip engineClip;
        private AudioClip musicClip;
        private AudioClip nitroClip;
        private AudioClip collisionClip;
        private Texture2D asphaltTexture;
        private Shader flatShader;
        private Shader backdropShader;
        private Material backdropMaterial;
        private int track;
        private int raceRank;
        private int raceReward;
        private float distance;
        private float lane;
        private float speed;
        private float nitro;
        private float elapsed;
        private bool boostHeld;
        private bool wasBoosting;
        private bool soundEnabled = true;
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
            Time.timeScale = 1f;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            soundEnabled = PlayerPrefs.GetInt(SoundKey, 1) != 0;
            AudioListener.volume = soundEnabled ? 1f : 0f;
            flatShader = Resources.Load<Shader>("SpeedEmpireFlat");
            if (flatShader == null)
                throw new InvalidOperationException("The bundled SpeedEmpireFlat shader is missing.");
            backdropShader = Resources.Load<Shader>("SpeedEmpireBackdrop");
            if (backdropShader == null)
                throw new InvalidOperationException("The bundled SpeedEmpireBackdrop shader is missing.");
            asphaltTexture = Resources.Load<Texture2D>("Environments/Asphalt");
            if (asphaltTexture == null)
                throw new InvalidOperationException("The bundled asphalt texture is missing.");
            LoadProgress();
            CreateCamera();
            CreateAudio();
            CreateBackdrop();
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
            engine.volume = 0.11f;
            engine.spatialBlend = 0;
            engine.playOnAwake = false;
            effects = gameObject.AddComponent<AudioSource>();
            effects.spatialBlend = 0;
            effects.playOnAwake = false;
            int sampleRate = 22050;
            float[] samples = new float[sampleRate];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                float phase = t * Mathf.PI * 2;
                samples[i] = Mathf.Sin(phase * 55) * 0.52f
                    + Mathf.Sin(phase * 110) * 0.23f
                    + Mathf.Sin(phase * 165) * 0.12f
                    + Mathf.Sin(phase * 220) * 0.06f;
            }
            engineClip = AudioClip.Create("Engine", samples.Length, 1, sampleRate, false);
            engineClip.SetData(samples, 0);
            engine.clip = engineClip;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = 0.42f;
            music.spatialBlend = 0;
            music.playOnAwake = false;
            musicClip = CreateMusicClip(sampleRate);
            music.clip = musicClip;
            music.Play();
            nitroClip = CreateSweepClip("Nitro whoosh", sampleRate, 0.42f, 170, 45, 0.42f);
            collisionClip = CreateSweepClip("Race impact", sampleRate, 0.18f, 95, 34, 0.32f);
        }

        private AudioClip CreateMusicClip(int sampleRate)
        {
            const float beatDuration = 0.6f;
            const float barDuration = beatDuration * 4;
            const int bars = 4;
            int sampleCount = Mathf.CeilToInt(sampleRate * barDuration * bars);
            float[] samples = new float[sampleCount];
            float[] roots = { 130.81f, 98f, 110f, 87.31f };
            int[][] chordNotes =
            {
                new[] { 0, 4, 7, 12 },
                new[] { 0, 4, 7, 12 },
                new[] { 0, 3, 7, 12 },
                new[] { 0, 4, 7, 12 }
            };
            int[][] melody =
            {
                new[] { 12, 16, 19, 23, 19, 16, 14, 16 },
                new[] { 19, 16, 14, 16, 12, 16, 19, 16 },
                new[] { 12, 15, 19, 22, 19, 15, 14, 15 },
                new[] { 17, 16, 14, 12, 14, 16, 19, 16 }
            };
            float[][] chordFrequencies = new float[bars][];
            float[][] melodyFrequencies = new float[bars][];
            for (int bar = 0; bar < bars; bar++)
            {
                chordFrequencies[bar] = new float[chordNotes[bar].Length];
                for (int note = 0; note < chordNotes[bar].Length; note++)
                    chordFrequencies[bar][note] = roots[bar] * Mathf.Pow(2, chordNotes[bar][note] / 12f);
                melodyFrequencies[bar] = new float[melody[bar].Length];
                for (int note = 0; note < melody[bar].Length; note++)
                    melodyFrequencies[bar][note] = roots[bar] * Mathf.Pow(2, melody[bar][note] / 12f);
            }
            uint noise = 0xC0FFEEu;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                int bar = Mathf.Min(bars - 1, (int)(time / barDuration));
                float barTime = time - bar * barDuration;
                float beatTime = barTime % beatDuration;
                int beat = Mathf.Min(3, (int)(barTime / beatDuration));
                float eighthTime = barTime % (beatDuration * 0.5f);
                int eighth = Mathf.Min(7, (int)(barTime / (beatDuration * 0.5f)));
                float value = 0;

                for (int note = 0; note < chordFrequencies[bar].Length; note++)
                {
                    float frequency = chordFrequencies[bar][note];
                    float tone = Mathf.Sin(time * frequency * (2 * Mathf.PI))
                        + Mathf.Sin(time * frequency * 1.003f * (2 * Mathf.PI)) * 0.25f;
                    value += tone * 0.024f;
                }

                float bassFrequency = roots[bar] * 0.5f;
                float bassEnvelope = Mathf.Exp(-beatTime * 2.5f);
                value += Mathf.Sin(beatTime * bassFrequency * (2 * Mathf.PI)) * bassEnvelope * 0.13f;
                value += Mathf.Sin(beatTime * bassFrequency * 2 * (2 * Mathf.PI)) * bassEnvelope * 0.035f;

                float melodyFrequency = melodyFrequencies[bar][eighth];
                float melodyEnvelope = Mathf.Exp(-eighthTime * 7f);
                value += Mathf.Sin(eighthTime * melodyFrequency * (2 * Mathf.PI)) * melodyEnvelope * 0.10f;
                value += Mathf.Sin(eighthTime * melodyFrequency * 2 * (2 * Mathf.PI)) * melodyEnvelope * 0.035f;

                if (beat == 0 && beatTime < 0.22f)
                {
                    float kickEnvelope = Mathf.Exp(-beatTime * 21f);
                    float kickFrequency = 76f - beatTime * 120f;
                    value += Mathf.Sin(beatTime * kickFrequency * (2 * Mathf.PI)) * kickEnvelope * 0.22f;
                }
                if ((beat == 1 || beat == 3) && beatTime < 0.16f)
                {
                    noise = noise * 1664525u + 1013904223u;
                    float staticNoise = ((noise >> 8) / 8388608f) - 1f;
                    value += staticNoise * Mathf.Exp(-beatTime * 27f) * 0.095f;
                }
                if (eighth == 2 || eighth == 6)
                {
                    noise = noise * 1664525u + 1013904223u;
                    float staticNoise = ((noise >> 8) / 8388608f) - 1f;
                    value += staticNoise * Mathf.Exp(-eighthTime * 38f) * 0.018f;
                }
                float fadeIn = Mathf.Clamp01(i / (sampleRate * 0.02f));
                float fadeOut = Mathf.Clamp01((sampleCount - 1 - i) / (sampleRate * 0.02f));
                samples[i] = Mathf.Clamp(value * fadeIn * fadeOut, -0.8f, 0.8f);
            }

            AudioClip clip = AudioClip.Create("Speed Empire arcade synth", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateSweepClip(string clipName, int sampleRate, float duration, float startFrequency, float endFrequency, float volume)
        {
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[count];
            uint noise = (uint)clipName.GetHashCode() | 1u;
            float phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float frequency = Mathf.Lerp(startFrequency, endFrequency, t);
                phase += Mathf.PI * 2 * frequency / sampleRate;
                noise = noise * 1664525u + 1013904223u;
                float staticNoise = ((noise >> 8) / 8388608f) - 1f;
                float envelope = Mathf.Sin(Mathf.PI * t) * (1f - t * 0.45f);
                float tone = clipName == "Race impact" ? Mathf.Sin(phase) : Mathf.Sin(phase) * 0.7f;
                samples[i] = (tone + staticNoise * (clipName == "Race impact" ? 0.3f : 0.12f)) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void CreateBackdrop()
        {
            Texture2D panorama = Resources.Load<Texture2D>(panoramaNames[track]);
            if (panorama == null)
                throw new InvalidOperationException("A panorama texture is missing for " + GameRules.TrackNames[track] + ".");
            backdropMaterial = new Material(backdropShader);
            backdropMaterial.mainTexture = panorama;

            const int longitudeSegments = 48;
            const int latitudeSegments = 24;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            for (int latitude = 0; latitude <= latitudeSegments; latitude++)
            {
                float v = latitude / (float)latitudeSegments;
                float elevation = (0.5f - v) * Mathf.PI;
                float radius = Mathf.Cos(elevation);
                float y = Mathf.Sin(elevation);
                for (int longitude = 0; longitude <= longitudeSegments; longitude++)
                {
                    float u = longitude / (float)longitudeSegments;
                    float angle = u * Mathf.PI * 2;
                    vertices.Add(new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius) * 300);
                    uvs.Add(new Vector2(u, 1 - v));
                    if (latitude == latitudeSegments || longitude == longitudeSegments) continue;
                    int current = latitude * (longitudeSegments + 1) + longitude;
                    triangles.Add(current);
                    triangles.Add(current + longitudeSegments + 1);
                    triangles.Add(current + 1);
                    triangles.Add(current + 1);
                    triangles.Add(current + longitudeSegments + 1);
                    triangles.Add(current + longitudeSegments + 2);
                }
            }
            Mesh mesh = new Mesh { name = "Low-poly panoramic sky" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            backdropMesh = mesh;
            GameObject dome = new GameObject("Panoramic environment");
            skyDome = dome.transform;
            skyDome.SetParent(gameCamera.transform, false);
            MeshFilter filter = dome.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = dome.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = backdropMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private Material MakeMaterial(Color color)
        {
            Material material = new Material(flatShader);
            material.color = color;
            materials.Add(material);
            return material;
        }

        private PhysicsMaterial MakePhysicsMaterial(string name, float friction, float bounce)
        {
            PhysicsMaterial material = new PhysicsMaterial(name)
            {
                staticFriction = friction,
                dynamicFriction = friction * 0.82f,
                bounciness = bounce,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            physicsMaterials.Add(material);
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

        private GameObject CreateCarShell(string name, float[][] sections, Material material, Transform parent)
        {
            Vector3[] vertices = new Vector3[sections.Length * 4];
            List<int> triangles = new List<int>((sections.Length - 1) * 24 + 12);
            for (int i = 0; i < sections.Length; i++)
            {
                float z = sections[i][0];
                float halfWidth = sections[i][1];
                float lower = sections[i][2];
                float upper = sections[i][3];
                float roofWidth = halfWidth * 0.82f;
                int v = i * 4;
                vertices[v] = new Vector3(-halfWidth, lower, z);
                vertices[v + 1] = new Vector3(halfWidth, lower, z);
                vertices[v + 2] = new Vector3(roofWidth, upper, z);
                vertices[v + 3] = new Vector3(-roofWidth, upper, z);
                if (i == sections.Length - 1) continue;

                int next = v + 4;
                for (int edge = 0; edge < 4; edge++)
                {
                    int a = v + edge;
                    int b = v + (edge + 1) % 4;
                    int c = next + (edge + 1) % 4;
                    int d = next + edge;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(a); triangles.Add(c); triangles.Add(d);
                }
            }
            triangles.Add(0); triangles.Add(2); triangles.Add(1);
            triangles.Add(0); triangles.Add(3); triangles.Add(2);
            int last = (sections.Length - 1) * 4;
            triangles.Add(last); triangles.Add(last + 1); triangles.Add(last + 2);
            triangles.Add(last); triangles.Add(last + 2); triangles.Add(last + 3);

            Mesh mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            GameObject shell = new GameObject(name);
            shell.transform.SetParent(parent, false);
            shell.AddComponent<MeshFilter>().sharedMesh = mesh;
            shell.AddComponent<MeshRenderer>().sharedMaterial = material;
            generatedMeshes.Add(mesh);
            return shell;
        }

        private Transform CreateCar(string name, Color color, Transform parent)
        {
            Transform car = new GameObject(name).transform;
            car.SetParent(parent, false);
            Rigidbody body = car.gameObject.AddComponent<Rigidbody>();
            body.mass = 1250f;
            body.centerOfMass = new Vector3(0, 0.52f, 0);
            BoxCollider chassis = car.gameObject.AddComponent<BoxCollider>();
            chassis.center = new Vector3(0, 0.78f, 0);
            chassis.size = new Vector3(2.05f, 1.35f, 4.25f);
            chassis.sharedMaterial = MakePhysicsMaterial("Car tire contact", 0.62f, 0.02f);
            ArcadeVehicle vehicle = car.gameObject.AddComponent<ArcadeVehicle>();
            vehicle.Configure(53f + progress.selectedCar * 5f + progress.upgrade * 1.8f,
                9f + progress.selectedCar * 0.65f + progress.upgrade * 0.4f,
                progress.selectedCar == 2 ? 1.12f : 1f, name.StartsWith("Rival", StringComparison.Ordinal));
            Material bodyPaint = MakeMaterial(color);
            Material glass = MakeMaterial(new Color(0.12f, 0.22f, 0.32f));
            Material wheels = MakeMaterial(new Color(0.08f, 0.09f, 0.12f));
            Material lights = MakeMaterial(new Color(1f, 0.86f, 0.5f));
            Material trim = MakeMaterial(new Color(0.14f, 0.18f, 0.2f));
            Block("Sculpted lower chassis", new Vector3(0, 0.55f, 0), new Vector3(2.35f, 0.55f, 4.5f), wheels, car);
            CreateCarShell("Sculpted aerodynamic body",
                new[]
                {
                    new[] { -2.18f, 0.72f, 0.42f, 0.78f },
                    new[] { -1.7f, 0.96f, 0.37f, 0.98f },
                    new[] { -0.75f, 1.02f, 0.34f, 1.02f },
                    new[] { 0.45f, 0.98f, 0.34f, 0.96f },
                    new[] { 1.45f, 0.88f, 0.38f, 0.83f },
                    new[] { 2.18f, 0.72f, 0.43f, 0.67f }
                }, bodyPaint, car);
            CreateCarShell("Tinted swept cabin",
                new[]
                {
                    new[] { -1.28f, 0.7f, 0.98f, 1.12f },
                    new[] { -0.82f, 0.76f, 1.08f, 1.68f },
                    new[] { -0.42f, 0.75f, 1.12f, 1.78f },
                    new[] { 0.43f, 0.69f, 1.08f, 1.72f },
                    new[] { 1.0f, 0.62f, 0.98f, 1.15f }
                }, glass, car);
            Block("Front grille", new Vector3(0, 0.58f, 2.19f), new Vector3(0.82f, 0.24f, 0.08f), trim, car);
            Block("Front hood intake", new Vector3(0, 0.83f, 1.5f), new Vector3(0.5f, 0.05f, 0.5f), trim, car);
            Block("Rear wing", new Vector3(0, 1.44f, -1.92f), new Vector3(2.55f, 0.14f, 0.3f), bodyPaint, car);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Low-poly tire";
                    wheel.transform.SetParent(car, false);
                    wheel.transform.localPosition = new Vector3(x * 1.12f, 0.44f, z * 1.35f);
                    wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    wheel.transform.localScale = new Vector3(0.82f, 0.34f, 0.82f);
                    wheel.GetComponent<Renderer>().sharedMaterial = wheels;
                    Destroy(wheel.GetComponent<Collider>());
                    vehicle.AddWheelVisual(wheel.transform);
                    Block("Alloy hub", new Vector3(x * 1.16f, 0.44f, z * 1.35f), new Vector3(0.1f, 0.4f, 0.45f), glass, car);
                }
                Block("Headlight", new Vector3(x * 0.8f, 0.76f, 2.22f), new Vector3(0.45f, 0.18f, 0.05f), lights, car);
                Block("Tail light", new Vector3(x * 0.8f, 0.76f, -2.22f), new Vector3(0.45f, 0.18f, 0.05f), lights, car);
            }
            return car;
        }

        private void AddQuad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
            triangles.Add(c); triangles.Add(b); triangles.Add(a);
            triangles.Add(d); triangles.Add(c); triangles.Add(a);
        }

        private Mesh BuildSideSurfaceMesh(float innerOffset, float outerOffset, SurfaceKind kind)
        {
            const int samples = 220;
            int bands = kind == SurfaceKind.Terrain ? 6 : 1;
            int rowSize = (bands + 1) * 2;
            Vector3[] vertices = new Vector3[(samples + 1) * rowSize];
            int[] triangles = new int[samples * bands * 12];
            for (int i = 0; i <= samples; i++)
            {
                float z = Length * i / samples;
                float center = GameRules.RoadCenter(z, track);
                int v = i * rowSize;
                for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                {
                    int side = sideIndex == 0 ? -1 : 1;
                    for (int band = 0; band <= bands; band++)
                    {
                        float offset = Mathf.Lerp(innerOffset, outerOffset, band / (float)bands) * side;
                        float height = kind == SurfaceKind.Water ? GameRules.CoastalWaterLevel
                            : kind == SurfaceKind.Shoulder ? GameRules.RoadSurfaceHeight(z, offset, track) - 0.025f
                            : GameRules.TerrainHeight(z, offset, track);
                        vertices[v + sideIndex * (bands + 1) + band] = new Vector3(center + offset, height, z);
                    }
                }
                if (i == samples) continue;

                for (int band = 0; band < bands; band++)
                {
                    int t = (i * bands + band) * 12;
                    int left = v + band;
                    int right = v + bands + 1 + band;
                    triangles[t] = left; triangles[t + 1] = left + 1; triangles[t + 2] = left + rowSize + 1;
                    triangles[t + 3] = left; triangles[t + 4] = left + rowSize + 1; triangles[t + 5] = left + rowSize;
                    triangles[t + 6] = right; triangles[t + 7] = right + rowSize; triangles[t + 8] = right + rowSize + 1;
                    triangles[t + 9] = right; triangles[t + 10] = right + rowSize + 1; triangles[t + 11] = right + 1;
                }
            }
            Mesh mesh = new Mesh { name = "Generated roadside surface" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            return mesh;
        }

        private void CreateSideSurface(string name, float innerOffset, float outerOffset, SurfaceKind kind, Material material, Transform parent, bool hasCollider)
        {
            GameObject surface = new GameObject(name);
            surface.transform.SetParent(parent, false);
            Mesh mesh = BuildSideSurfaceMesh(innerOffset, outerOffset, kind);
            generatedMeshes.Add(mesh);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (hasCollider)
            {
                MeshCollider collider = surface.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.sharedMaterial = MakePhysicsMaterial(kind == SurfaceKind.Shoulder ? "Paved shoulder" : "Roadside dirt",
                    kind == SurfaceKind.Shoulder ? 0.78f : 0.58f, 0.01f);
            }
        }

        private void CreateGuardrail(int side, Material material, Transform parent)
        {
            const int samples = 220;
            const int verticesPerSample = 4;
            Vector3[] vertices = new Vector3[(samples + 1) * verticesPerSample];
            List<int> triangles = new List<int>(samples * 72);
            for (int i = 0; i <= samples; i++)
            {
                float z = Length * i / samples;
                float center = GameRules.RoadCenter(z, track);
                float before = GameRules.RoadCenter(Mathf.Max(0, z - 1), track);
                float after = GameRules.RoadCenter(Mathf.Min(Length, z + 1), track);
                Vector3 tangent = new Vector3(after - before, 0, 2).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                float railOffset = side * (RoadHalfWidth + 1.25f);
                Vector3 railCenter = new Vector3(center, GameRules.RoadSurfaceHeight(z, railOffset, track), z);
                Vector3 inner = right * -side * 0.13f;
                Vector3 outer = right * side * 0.13f;
                int v = i * verticesPerSample;
                vertices[v] = railCenter + inner + Vector3.up * 0.12f;
                vertices[v + 1] = railCenter + outer + Vector3.up * 0.12f;
                vertices[v + 2] = railCenter + inner + Vector3.up * 0.92f;
                vertices[v + 3] = railCenter + outer + Vector3.up * 0.92f;

                if (i == samples) continue;
                if (track == 0 && IsCoastalBarrierOpening(z)) continue;
                int next = v + verticesPerSample;
                AddQuad(triangles, v, next, next + 2, v + 2);
                AddQuad(triangles, v + 1, v + 3, next + 3, next + 1);
                AddQuad(triangles, v + 2, next + 2, next + 3, v + 3);
                AddQuad(triangles, v, v + 1, next + 1, next);
            }

            Mesh mesh = new Mesh { name = "Curved solid guardrail" };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            generatedMeshes.Add(mesh);
            GameObject rail = new GameObject(side < 0 ? "Left guardrail" : "Right guardrail");
            rail.transform.SetParent(parent, false);
            rail.AddComponent<MeshFilter>().sharedMesh = mesh;
            rail.AddComponent<MeshRenderer>().sharedMaterial = material;
            MeshCollider collider = rail.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.sharedMaterial = MakePhysicsMaterial("Solid guardrail", 0.38f, 0.03f);
        }

        private void CreateRoadEdgeLines(Material material, Transform parent)
        {
            const int samples = 220;
            Vector3[] vertices = new Vector3[(samples + 1) * 4];
            int[] triangles = new int[samples * 12];
            for (int i = 0; i <= samples; i++)
            {
                float z = Length * i / samples;
                float center = GameRules.RoadCenter(z, track);
                int v = i * 4;
                float leftNear = -RoadHalfWidth + 0.75f;
                float leftFar = -RoadHalfWidth + 0.55f;
                float rightNear = RoadHalfWidth - 0.75f;
                float rightFar = RoadHalfWidth - 0.55f;
                vertices[v] = new Vector3(center + leftNear, GameRules.RoadSurfaceHeight(z, leftNear, track) + 0.018f, z);
                vertices[v + 1] = new Vector3(center + leftFar, GameRules.RoadSurfaceHeight(z, leftFar, track) + 0.018f, z);
                vertices[v + 2] = new Vector3(center + rightNear, GameRules.RoadSurfaceHeight(z, rightNear, track) + 0.018f, z);
                vertices[v + 3] = new Vector3(center + rightFar, GameRules.RoadSurfaceHeight(z, rightFar, track) + 0.018f, z);
                if (i == samples) continue;

                int t = i * 12;
                int next = v + 4;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = next + 1;
                triangles[t + 3] = v; triangles[t + 4] = next + 1; triangles[t + 5] = next;
                triangles[t + 6] = v + 2; triangles[t + 7] = next + 2; triangles[t + 8] = next + 3;
                triangles[t + 9] = v + 2; triangles[t + 10] = next + 3; triangles[t + 11] = v + 3;
            }
            Mesh mesh = new Mesh { name = "Continuous road edge lines", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            generatedMeshes.Add(mesh);
            GameObject lines = new GameObject("Road edge markings");
            lines.transform.SetParent(parent, false);
            lines.AddComponent<MeshFilter>().sharedMesh = mesh;
            lines.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private bool IsCoastalBarrierOpening(float z)
        {
            return Mathf.Abs(z - 520f) < 15f || Mathf.Abs(z - 1120f) < 15f || Mathf.Abs(z - 1740f) < 15f;
        }

        private void CreateWaterTriggers(Transform parent)
        {
            const float spacing = 50f;
            for (float z = spacing * 0.5f; z < Length; z += spacing)
            {
                float center = GameRules.RoadCenter(z, track);
                float angle = Mathf.Atan2(GameRules.RoadCenter(z + 1, track) - GameRules.RoadCenter(z - 1, track), 2) * Mathf.Rad2Deg;
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject volume = new GameObject("Coastal water trigger");
                    volume.transform.SetParent(parent, false);
                    volume.transform.position = new Vector3(center + side * 27.5f, GameRules.CoastalWaterLevel - 0.25f, z);
                    volume.transform.rotation = Quaternion.Euler(0, angle, 0);
                    BoxCollider collider = volume.AddComponent<BoxCollider>();
                    collider.isTrigger = true;
                    collider.size = new Vector3(27f, 2f, spacing + 2f);
                    volume.AddComponent<WaterVolume>();
                }
            }
        }

        private GameObject CreatePrimitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent, bool keepCollider)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider) Destroy(shape.GetComponent<Collider>());
            return shape;
        }

        private void CreateTree(float x, float z, float groundHeight, float height, Material foliage, Material bark, Transform parent)
        {
            GameObject tree = new GameObject("Roadside tree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = new Vector3(x, groundHeight, z);
            CreatePrimitive(PrimitiveType.Cylinder, "Solid tree trunk", new Vector3(0, height * 0.5f, 0),
                new Vector3(0.55f, height * 0.5f, 0.55f), bark, tree.transform, true);
            for (int i = 0; i < 3; i++)
            {
                float size = height * (0.43f - i * 0.06f);
                Vector3 offset = new Vector3((i - 1) * size * 0.58f, height + (i % 2) * size * 0.15f, (i % 2 == 0 ? 1 : -1) * size * 0.32f);
                CreatePrimitive(PrimitiveType.Sphere, "Tree canopy", offset, new Vector3(size, size * 0.72f, size), foliage, tree.transform, false);
            }
        }

        private void BuildWorld()
        {
            DestroyWorld();
            foreach (Material material in materials) Destroy(material);
            foreach (PhysicsMaterial material in physicsMaterials) Destroy(material);
            materials.Clear();
            physicsMaterials.Clear();
            world = new GameObject("Generated " + GameRules.TrackNames[track]);
            Transform root = world.transform;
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
            Material shoulder = MakeMaterial(new Color(0.48f, 0.48f, 0.43f));
            Material guardrail = MakeMaterial(track == 2 ? new Color(0.18f, 0.83f, 0.91f) : new Color(0.77f, 0.78f, 0.72f));
            Material water = MakeMaterial(new Color(0.08f, 0.43f, 0.62f));
            road.mainTexture = asphaltTexture;
            CreateSideSurface("Paved shoulders", RoadHalfWidth, 11.7f, SurfaceKind.Shoulder, shoulder, root, true);
            CreateGuardrail(-1, guardrail, root);
            CreateGuardrail(1, guardrail, root);
            if (track == 0)
            {
                CreateSideSurface("Coastal water", 12f, 43f, SurfaceKind.Water, water, root, false);
                CreateSideSurface("Distant coastal land", 46f, 180f, SurfaceKind.Terrain, ground, root, true);
                CreateWaterTriggers(root);
            }
            else
            {
                CreateSideSurface("Roadside terrain", 11.7f, 180f, SurfaceKind.Terrain, ground, root, true);
            }

            const int segments = 440;
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float z = Length * i / segments;
                float center = GameRules.RoadCenter(z, track);
                vertices[i * 2] = new Vector3(center - RoadHalfWidth,
                    GameRules.RoadSurfaceHeight(z, -RoadHalfWidth, track), z);
                vertices[i * 2 + 1] = new Vector3(center + RoadHalfWidth,
                    GameRules.RoadSurfaceHeight(z, RoadHalfWidth, track), z);
                uvs[i * 2] = new Vector2(0, z / 18f);
                uvs[i * 2 + 1] = new Vector2(1, z / 18f);
                if (i == segments) continue;
                int v = i * 2;
                int t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            GameObject roadObject = new GameObject("Road");
            roadObject.transform.SetParent(root, false);
            roadMesh = new Mesh { name = "Generated road", vertices = vertices, triangles = triangles };
            roadMesh.uv = uvs;
            roadMesh.RecalculateNormals();
            generatedMeshes.Add(roadMesh);
            roadObject.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            roadObject.AddComponent<MeshRenderer>().sharedMaterial = road;
            MeshCollider roadCollider = roadObject.AddComponent<MeshCollider>();
            roadCollider.sharedMesh = roadMesh;
            roadCollider.sharedMaterial = MakePhysicsMaterial("Tarmac", 0.92f, 0.01f);
            CreateRoadEdgeLines(markings, root);

            for (int i = 0; i < 110; i++)
            {
                float z = i * 20f + 10;
                float center = GameRules.RoadCenter(z, track);
                float nextCenter = GameRules.RoadCenter(z + 5, track);
                float angle = Mathf.Atan2(nextCenter - center, 5) * Mathf.Rad2Deg;
                float roadHeight = GameRules.RoadSurfaceHeight(z, 0, track);
                float roadPitch = -Mathf.Atan2(GameRules.RoadSurfaceHeight(z + 5, 0, track) - roadHeight, 5) * Mathf.Rad2Deg;
                GameObject dash = Block("Lane marking", new Vector3(center, roadHeight + 0.025f, z), new Vector3(0.22f, 0.03f, 7), markings, root);
                dash.transform.rotation = Quaternion.Euler(roadPitch, angle, 0);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (i % 2 == 0)
                    {
                        float markerOffset = side * (RoadHalfWidth + GameRules.ShoulderWidth + 0.8f);
                        Block("Roadside marker", new Vector3(center + markerOffset,
                            GameRules.RoadSurfaceHeight(z, markerOffset, track) + 0.5f, z),
                            new Vector3(0.35f, 1, 0.35f), accent, root);
                        float height = track == 2 ? 5 + (i % 7) * 1.8f : 2 + (i % 4);
                        float x = center + side * (track == 0 ? 53 + i % 3 * 6 : 18 + i % 3 * 5);
                        float terrainHeight = GameRules.TerrainHeight(z, x - center, track);
                        if (track == 0)
                        {
                            CreateTree(x, z, terrainHeight, height + 2.5f, prop, trunk, root);
                        }
                        else if (track == 1)
                        {
                            CreatePrimitive(PrimitiveType.Cylinder, "Solid cactus trunk", new Vector3(x, terrainHeight + height / 2, z),
                                new Vector3(0.65f, height / 2, 0.65f), prop, root, true);
                            Block("Cactus arms", new Vector3(x, terrainHeight + height * 0.65f, z), new Vector3(3.2f, 0.7f, 0.8f), prop, root);
                        }
                        else
                        {
                            CreatePrimitive(PrimitiveType.Cube, "Solid roadside building", new Vector3(x, terrainHeight + height / 2, z),
                                new Vector3(7, height, 7), prop, root, true);
                            Block("Neon sign", new Vector3(x - side * 3.55f, terrainHeight + height * 0.7f, z), new Vector3(0.12f, 0.7f, 4), accent, root);
                        }
                    }
                }
            }
            GameObject finish = Block("Finish line", new Vector3(GameRules.RoadCenter(Length - 5, track),
                GameRules.RoadSurfaceHeight(Length - 5, 0, track) + 0.04f, Length - 5), new Vector3(18, 0.06f, 2), markings, root);
            finish.transform.rotation = RoadRotation(Length - 5, 0);
            StaticBatchingUtility.Combine(world);
            player = CreateCar("Player", carColors[progress.selectedCar], root);
            playerCar = player.GetComponent<ArcadeVehicle>();
            playerCar.Impacted += OnPlayerImpact;
            for (int i = 0; i < rivals.Length; i++)
            {
                rivals[i] = CreateCar("Rival " + (i + 1), carColors[(i + 1) % carColors.Length], root);
                rivalCars[i] = rivals[i].GetComponent<ArcadeVehicle>();
                rivals[i].gameObject.SetActive(false);
            }
            SetPanorama();
        }

        private void DestroyWorld()
        {
            if (world == null) return;
            foreach (Mesh mesh in generatedMeshes) if (mesh != null) Destroy(mesh);
            generatedMeshes.Clear();
            Destroy(world);
            world = null;
            roadMesh = null;
        }

        private void SetPanorama()
        {
            if (backdropMaterial == null) return;
            Texture2D panorama = Resources.Load<Texture2D>(panoramaNames[track]);
            if (panorama == null)
                throw new InvalidOperationException("A panorama texture is missing for " + GameRules.TrackNames[track] + ".");
            backdropMaterial.mainTexture = panorama;
            gameCamera.backgroundColor = skies[track];
            RenderSettings.fogColor = skies[track];
        }

        private void PositionPreview()
        {
            player.position = RoadSpawn(4, 0);
            player.rotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < rivals.Length; i++)
            {
                rivals[i].position = RoadSpawn(18, (i - 1) * 4);
                rivals[i].rotation = Quaternion.Euler(0, 180, 0);
                rivals[i].gameObject.SetActive(false);
            }
            gameCamera.transform.position = new Vector3(-19, 7, -2);
            gameCamera.transform.LookAt(new Vector3(-9, 1.3f, 16));
            skyDome.position = gameCamera.transform.position;
            skyDome.rotation = gameCamera.transform.rotation * Quaternion.Euler(0, 180, 0);
        }

        private Quaternion RoadRotation(float z, float laneOffset = 0)
        {
            Vector3 tangent = new Vector3(GameRules.RoadCenter(z + 5, track) - GameRules.RoadCenter(z, track),
                GameRules.RoadSurfaceHeight(z + 5, laneOffset, track)
                    - GameRules.RoadSurfaceHeight(z, laneOffset, track), 5);
            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            Vector3 normal = Vector3.Cross(tangent, right).normalized;
            return Quaternion.LookRotation(tangent, normal);
        }

        private Vector3 RoadSpawn(float z, float laneOffset)
        {
            return new Vector3(GameRules.RoadCenter(z, track) + laneOffset,
                GameRules.RoadSurfaceHeight(z, laneOffset, track) + 0.18f, z);
        }

        private void PlaceVehicle(ArcadeVehicle car, float z, float laneOffset)
        {
            Quaternion rotation = RoadRotation(z, laneOffset);
            car.StartRaceAt(RoadSpawn(z, laneOffset), rotation);
        }

        private void OnPlayerImpact(float impactSpeed)
        {
            effects.PlayOneShot(collisionClip, Mathf.Clamp(impactSpeed / 30f, 0.25f, 1f));
        }

        private void StartRace()
        {
            distance = 0;
            lane = 0;
            speed = 25;
            nitro = 1;
            elapsed = 0;
            Time.timeScale = 1f;
            PlaceVehicle(playerCar, 0, 0);
            for (int i = 0; i < rivals.Length; i++)
            {
                rivalDistance[i] = 22 + i * 20;
                PlaceVehicle(rivalCars[i], rivalDistance[i], rivalLane[i]);
                rivals[i].gameObject.SetActive(true);
            }
            wasBoosting = false;
            state = ScreenState.Racing;
            music.volume = 0.24f;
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
            if (Input.GetKeyDown(KeyCode.R) && playerCar.CanRecover)
                RecoverPlayer();
            float steer = 0;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || Touching(leftButton)) steer -= 1;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || Touching(rightButton)) steer += 1;
            boostHeld = Input.GetKey(KeyCode.Space) || Touching(boostButton);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            elapsed += dt;
            bool boosting = boostHeld && nitro > 0.01f;
            if (boosting && !wasBoosting) effects.PlayOneShot(nitroClip);
            wasBoosting = boosting;
            nitro = Mathf.Clamp01(nitro + (boosting ? -0.23f : 0.045f) * dt);
            distance = Mathf.Clamp(player.position.z, 0, Length);
            lane = player.position.x - GameRules.RoadCenter(player.position.z, track);
            float roadGrip = Mathf.Abs(lane) <= RoadHalfWidth + 0.5f ? 1f
                : Mathf.Abs(lane) <= 11.7f ? 0.72f : GameRules.OffRoadGrip;
            playerCar.SetSurface(roadGrip, roadGrip < 0.5f ? 0.003f : roadGrip < 1f ? 0.001f : 0f);
            playerCar.SetControls(1f, steer, boosting, Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S));
            float playerRoadHeight = GameRules.RoadSurfaceHeight(player.position.z, lane, track);
            if (playerCar.Condition == VehicleCondition.Driving && Mathf.Abs(lane) < RoadHalfWidth - 1f
                && player.position.y > playerRoadHeight - 0.4f && player.position.y < playerRoadHeight + 0.8f)
                playerCar.RememberSafePose(RoadSpawn(Mathf.Max(0, player.position.z), lane),
                    RoadRotation(Mathf.Max(0, player.position.z), lane));
            if (playerCar.Condition == VehicleCondition.Driving && !engine.isPlaying) engine.Play();
            else if (playerCar.Condition != VehicleCondition.Driving && engine.isPlaying) engine.Stop();

            for (int i = 0; i < rivals.Length; i++)
            {
                float rivalZ = rivals[i].position.z;
                rivalDistance[i] = Mathf.Clamp(rivalZ, 0, Length);
                float aiLane = rivals[i].position.x - GameRules.RoadCenter(rivalZ, track);
                float aiGrip = Mathf.Abs(aiLane) <= RoadHalfWidth + 0.5f ? 1f : GameRules.OffRoadGrip;
                float heading = Mathf.Atan2(rivals[i].forward.x, rivals[i].forward.z);
                float aiSteer = GameRules.RivalSteering(rivalZ, rivals[i].position.x, heading,
                    rivalCars[i].SpeedKph / 3.6f, aiGrip, track, rivalLane[i]);
                rivalCars[i].SetSurface(aiGrip, aiGrip < 0.5f ? 0.003f : 0f);
                rivalCars[i].SetControls(rivalCars[i].Condition == VehicleCondition.Driving ? 1f : 0f,
                    aiSteer, false, false);
                float aiRoadHeight = GameRules.RoadSurfaceHeight(rivalZ, aiLane, track);
                if (rivalCars[i].Condition == VehicleCondition.Driving && Mathf.Abs(aiLane) < RoadHalfWidth - 1f
                    && rivals[i].position.y > aiRoadHeight - 0.4f && rivals[i].position.y < aiRoadHeight + 0.8f)
                    rivalCars[i].RememberSafePose(RoadSpawn(Mathf.Max(0, rivalZ), aiLane),
                        RoadRotation(Mathf.Max(0, rivalZ), aiLane));
            }
            speed = playerCar.SpeedKph / 3.6f;
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            Vector3 cameraTarget = player.position - forward * 11f + Vector3.up * 6f;
            gameCamera.transform.position = Vector3.Lerp(gameCamera.transform.position, cameraTarget, 1 - Mathf.Exp(-5 * dt));
            gameCamera.transform.LookAt(player.position + Vector3.up * 1.2f + forward * 13f);
            skyDome.position = gameCamera.transform.position;
            skyDome.rotation = gameCamera.transform.rotation * Quaternion.Euler(0, 180, 0);
            gameCamera.fieldOfView = Mathf.Lerp(gameCamera.fieldOfView, boosting ? 72 : 62, dt * 3);
            if (engine.isPlaying) engine.pitch = Mathf.Clamp(0.7f + speed / 100, 0.7f, 1.7f);
            if (playerCar.Condition == VehicleCondition.Driving && distance >= Length) FinishRace();
        }

        private void RecoverPlayer()
        {
            float z = Mathf.Clamp(distance, 0, Length - 20);
            playerCar.Recover(RoadSpawn(z, -3f), RoadRotation(z, -3f));
            speed = 0;
            engine.Play();
        }

        private void FinishRace()
        {
            raceRank = 1;
            for (int i = 0; i < rivals.Length; i++)
                if (rivalDistance[i] >= Length) raceRank++;
            raceReward = progress.FinishRace(raceRank, track);
            SaveProgress();
            Time.timeScale = 0f;
            state = ScreenState.Results;
            music.volume = 0.42f;
            engine.Stop();
        }

        private void Pause()
        {
            state = ScreenState.Paused;
            Time.timeScale = 0f;
            music.volume = 0.42f;
            engine.Pause();
            music.Pause();
        }

        private void Resume()
        {
            Time.timeScale = 1f;
            state = ScreenState.Racing;
            music.volume = 0.24f;
            engine.UnPause();
            music.UnPause();
        }

        private void ReturnToMenu()
        {
            Time.timeScale = 1f;
            engine.Stop();
            state = ScreenState.Menu;
            music.volume = 0.42f;
            music.UnPause();
            BuildWorld();
            PositionPreview();
        }

        private void ToggleSound()
        {
            soundEnabled = !soundEnabled;
            AudioListener.volume = soundEnabled ? 1f : 0f;
            PlayerPrefs.SetInt(SoundKey, soundEnabled ? 1 : 0);
            PlayerPrefs.Save();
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
            Time.timeScale = 1f;
            DestroyWorld();
            if (engineClip != null) Destroy(engineClip);
            if (musicClip != null) Destroy(musicClip);
            if (nitroClip != null) Destroy(nitroClip);
            if (collisionClip != null) Destroy(collisionClip);
            if (backdropMesh != null) Destroy(backdropMesh);
            if (backdropMaterial != null) Destroy(backdropMaterial);
            foreach (Material material in materials) if (material != null) Destroy(material);
            foreach (PhysicsMaterial material in physicsMaterials) if (material != null) Destroy(material);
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
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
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
            GUI.color = new Color(0.035f, 0.07f, 0.12f, 0.98f);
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
            Panel(new Rect(18, 18, 442, 504));
            GUI.Label(new Rect(30, 29, 418, 50), "SPEED EMPIRE", titleStyle);
            GUI.Label(new Rect(40, 78, 398, 26), "THE ROAD IS YOURS.", smallStyle);
            GUI.Label(new Rect(40, 112, 260, 30), "CR " + progress.credits + "     WINS " + progress.wins, textStyle);
            if (GUI.Button(new Rect(315, 110, 125, 34), soundEnabled ? "SOUND ON" : "SOUND OFF", buttonStyle))
                ToggleSound();
            GUI.Label(new Rect(40, 157, 398, 26), "CHOOSE YOUR NEXT DESTINATION", smallStyle);
            if (GUI.Button(new Rect(42, 190, 64, 42), "<", buttonStyle))
            {
                track = (track + progress.unlockedTrack) % (progress.unlockedTrack + 1);
                BuildWorld();
                PositionPreview();
            }
            GUI.Label(new Rect(108, 190, 250, 42), GameRules.TrackNames[track] + "  " + (track + 1) + "/3", textStyle);
            if (GUI.Button(new Rect(360, 190, 64, 42), ">", buttonStyle))
            {
                track = (track + 1) % (progress.unlockedTrack + 1);
                BuildWorld();
                PositionPreview();
            }
            GUI.Label(new Rect(40, 233, 398, 24), "WIN A RACE TO UNLOCK NEW DESTINATIONS", smallStyle);
            GUI.Label(new Rect(40, 273, 398, 26), "GARAGE  |  ENGINE " + progress.upgrade + "/" + GameRules.MaxUpgrade, smallStyle);
            for (int i = 0; i < GameRules.CarCount; i++)
            {
                int car = i;
                bool owned = (progress.ownedCars & (1 << car)) != 0;
                string label = GameRules.CarNames[car] + (progress.selectedCar == car ? "\nSELECTED" : owned ? "\nSELECT" : "\n" + GameRules.CarPrices[car] + " CR");
                if (GUI.Button(new Rect(42 + i * 128, 305, 122, 62), label, buttonStyle) && progress.SelectOrBuyCar(car))
                {
                    SaveProgress();
                    BuildWorld();
                    PositionPreview();
                }
            }
            string upgrade = progress.upgrade == GameRules.MaxUpgrade ? "ENGINE MAXED" : "UPGRADE ENGINE  " + GameRules.UpgradeCost(progress.upgrade) + " CR";
            if (GUI.Button(new Rect(42, 382, 184, 55), upgrade, buttonStyle) && progress.BuyUpgrade()) SaveProgress();
            if (GUI.Button(new Rect(240, 382, 184, 55), "START RACE  >", buttonStyle)) StartRace();
            GUI.Label(new Rect(35, 449, 408, 59), "AUTO-ACCELERATE  |  STEER: A/D OR ARROWS\nBOOST: SPACE  |  MOBILE: HOLD THE ON-SCREEN CONTROLS", smallStyle);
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
            GUI.Label(new Rect(366, 51, 230, 23), "NITRO " + Mathf.RoundToInt(nitro * 100) + "%   DAMAGE " + Mathf.RoundToInt(playerCar.Damage) + "%", smallStyle);
            if (GUI.Button(new Rect(829, 18, 110, 52), "PAUSE", buttonStyle)) Pause();
            GUI.Box(leftButton, "<", buttonStyle);
            GUI.Box(rightButton, ">", buttonStyle);
            GUI.Box(boostButton, "BOOST", buttonStyle);
            if (playerCar.Condition == VehicleCondition.Wrecked)
            {
                Panel(new Rect(290, 170, 380, 190));
                GUI.Label(new Rect(310, 185, 340, 62), "WRECKED", titleStyle);
                if (playerCar.CanRecover)
                {
                    if (GUI.Button(new Rect(335, 275, 290, 58), "RECOVER CAR  [R]", buttonStyle))
                        RecoverPlayer();
                }
                else GUI.Label(new Rect(310, 270, 340, 50), "CAR DISABLED - RECOVERY IN PROGRESS", smallStyle);
            }
            else if (playerCar.Condition == VehicleCondition.Drowning)
            {
                Panel(new Rect(290, 185, 380, 132));
                GUI.Label(new Rect(310, 197, 340, 53), "SINKING", titleStyle);
                GUI.Label(new Rect(310, 252, 340, 44), "ENGINE OFF - RETURNING TO TRACK", smallStyle);
            }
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
