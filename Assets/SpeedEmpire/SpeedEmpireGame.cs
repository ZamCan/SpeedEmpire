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
        private const string SoundKey = "SpeedEmpire.SoundEnabled";
        private readonly Rect leftButton = new Rect(24, 427, 120, 86);
        private readonly Rect rightButton = new Rect(154, 427, 120, 86);
        private readonly Rect boostButton = new Rect(796, 417, 140, 96);
        private readonly List<Material> materials = new List<Material>();
        private readonly Transform[] rivals = new Transform[3];
        private readonly float[] rivalDistance = new float[3];
        private readonly float[] rivalLane = { -4.5f, 0f, 4.5f };
        private readonly Color[] carColors = { new Color(0.1f, 0.9f, 0.92f), new Color(1f, 0.38f, 0.25f), new Color(0.78f, 0.4f, 1f) };
        private readonly string[] panoramaNames = { "Environments/SunsetCoast", "Environments/CactusCanyon", "Environments/NeonCity" };
        private readonly Color[] skies = { new Color(0.55f, 0.79f, 0.93f), new Color(1f, 0.72f, 0.48f), new Color(0.24f, 0.22f, 0.48f) };
        private Progress progress;
        private ScreenState state;
        private GameObject world;
        private Mesh roadMesh;
        private Transform player;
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
        private float collisionCooldown;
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
            Block("Sculpted lower chassis", new Vector3(0, 0.55f, 0), new Vector3(2.35f, 0.55f, 4.5f), wheels, car);
            Block("Body", new Vector3(0, 0.78f, 0), new Vector3(2.2f, 0.68f, 4.35f), body, car);
            Block("Cabin", new Vector3(0, 1.32f, -0.25f), new Vector3(1.74f, 0.72f, 2.05f), glass, car);
            Block("Front hood", new Vector3(0, 1.03f, 1.26f), new Vector3(1.78f, 0.16f, 1.18f), body, car);
            Block("Rear wing", new Vector3(0, 1.44f, -1.92f), new Vector3(2.55f, 0.14f, 0.3f), body, car);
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
                    Block("Alloy hub", new Vector3(x * 1.16f, 0.44f, z * 1.35f), new Vector3(0.1f, 0.4f, 0.45f), glass, car);
                }
                Block("Headlight", new Vector3(x * 0.8f, 0.76f, 2.22f), new Vector3(0.45f, 0.18f, 0.05f), lights, car);
                Block("Tail light", new Vector3(x * 0.8f, 0.76f, -2.22f), new Vector3(0.45f, 0.18f, 0.05f), lights, car);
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
            road.mainTexture = asphaltTexture;
            Block("Ground", new Vector3(0, -0.2f, Length / 2), new Vector3(400, 0.3f, Length + 500), ground, root);

            const int segments = 440;
            Vector3[] vertices = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float z = Length * i / segments;
                float center = GameRules.RoadCenter(z, track);
                vertices[i * 2] = new Vector3(center - RoadHalfWidth, 0, z);
                vertices[i * 2 + 1] = new Vector3(center + RoadHalfWidth, 0, z);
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
            {
                rivals[i] = CreateCar("Rival " + (i + 1), carColors[(i + 1) % carColors.Length], root);
                rivals[i].gameObject.SetActive(false);
            }
            SetPanorama();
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
            player.position = new Vector3(0, 0, 4);
            player.rotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < rivals.Length; i++)
            {
                rivals[i].position = new Vector3((i - 1) * 4, 0, 18);
                rivals[i].rotation = Quaternion.Euler(0, 180, 0);
                rivals[i].gameObject.SetActive(false);
            }
            gameCamera.transform.position = new Vector3(-19, 7, -2);
            gameCamera.transform.LookAt(new Vector3(-9, 1.3f, 16));
            skyDome.position = gameCamera.transform.position;
            skyDome.rotation = gameCamera.transform.rotation * Quaternion.Euler(0, 180, 0);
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
            for (int i = 0; i < rivals.Length; i++) rivals[i].gameObject.SetActive(true);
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
            float steer = 0;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || Touching(leftButton)) steer -= 1;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || Touching(rightButton)) steer += 1;
            boostHeld = Input.GetKey(KeyCode.Space) || Touching(boostButton);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            elapsed += dt;
            collisionCooldown = Mathf.Max(0, collisionCooldown - dt);
            bool boosting = boostHeld && nitro > 0.01f;
            if (boosting && !wasBoosting) effects.PlayOneShot(nitroClip);
            wasBoosting = boosting;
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
                    effects.PlayOneShot(collisionClip);
                }
            }
            Vector3 target = player.position + new Vector3(-Mathf.Sin(heading * Mathf.Deg2Rad) * 11, 6, -Mathf.Cos(heading * Mathf.Deg2Rad) * 11);
            gameCamera.transform.position = Vector3.Lerp(gameCamera.transform.position, target, 1 - Mathf.Exp(-5 * dt));
            gameCamera.transform.LookAt(player.position + new Vector3(0, 1.2f, 13));
            skyDome.position = gameCamera.transform.position;
            skyDome.rotation = gameCamera.transform.rotation * Quaternion.Euler(0, 180, 0);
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
            music.volume = 0.42f;
            engine.Stop();
        }

        private void Pause()
        {
            state = ScreenState.Paused;
            music.volume = 0.42f;
            engine.Pause();
            music.Pause();
        }

        private void Resume()
        {
            state = ScreenState.Racing;
            music.volume = 0.24f;
            engine.UnPause();
            music.UnPause();
        }

        private void ReturnToMenu()
        {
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
            if (engineClip != null) Destroy(engineClip);
            if (musicClip != null) Destroy(musicClip);
            if (nitroClip != null) Destroy(nitroClip);
            if (collisionClip != null) Destroy(collisionClip);
            if (roadMesh != null) Destroy(roadMesh);
            if (backdropMaterial != null) Destroy(backdropMaterial);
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
