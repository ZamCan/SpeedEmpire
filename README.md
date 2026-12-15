# SpeedEmpire

A lightweight, offline arcade racer for Unity 6. Race three AI rivals through three original scenic environments, earn credits, unlock destinations and cars, and upgrade your engine. Generated panoramic environment art and asphalt textures are compressed automatically for mobile builds. The cars, synth soundtrack, engine, boost, and collision effects are generated locally; there are no third-party art or online-service dependencies.

## Open and play

1. Install Unity 6 (6000.0.7f1) with Windows Build Support and/or Android Build Support (SDK, NDK and OpenJDK).
2. Open this folder as a project in Unity Hub. Open `Assets/Scenes/SpeedEmpire.unity` and press Play. The scene creates the game at runtime.
3. Use **A/D** or **left/right arrows** to steer and **Space** to boost. The car accelerates automatically; **S/down** brakes, **R** recovers a wrecked car, and **Esc** pauses. On a touchscreen, hold the on-screen arrows and boost button; a recovery button appears when the car is wrecked. Use **Sound On/Off** in the garage to mute or enable audio. The game uses landscape orientation.
4. Win to unlock the next environment. Earn credits even when you don't win; spend them on cars and engine upgrades. Progress is saved locally using PlayerPrefs.

The scene is registered in Build Settings. Select **PC, Mac & Linux Standalone** (Windows) or **Android**, switch platform, configure your application identifier and signing as appropriate, then build. Android and Windows players require device testing, performance profiling, and platform-specific release configuration before distribution.

## Project notes

The playable implementation lives in `Assets/SpeedEmpire`, with environment textures and bundled shaders in `Assets/Resources`. It uses low-poly meshes, static batching, an unlit shader, and compressed textures to limit rendering cost. The road and roadside have mesh colliders; each car is a dynamic rigidbody with arcade tire grip, engine/brake forces, and physical car-to-car collisions. Guardrails and tree trunks are solid. High-speed square impacts can wreck a car; lighter hits deflect it. Coastal track sections have open guardrail gaps and water triggers: cars that fall in sink, stall, then recover to their last safe road position. AI cars recover from wrecks automatically; the player can use the recovery control once the wreck timer expires. `Assets/Editor/EnvironmentTextureImporter.cs` applies mobile-friendly compression settings. The earlier, incomplete scripts remain in `Assets/Scripts` as a disabled legacy assembly: they reference Firebase, Google Mobile Ads, TextMesh Pro and post-processing packages that are **not** installed or used by the playable game. Online play, cloud saves, ads and in-app purchases are not implemented.

Progression and road-rule checks can be run with the .NET 11 SDK: `dotnet run --project Tests/SpeedEmpire.Tests.csproj`. A second source-driven approximation runs with `dotnet run --project Tests/PhysicsSimulation/PhysicsSimulation.csproj`; its lightweight test double is not Unity PhysX and cannot validate the generated colliders. For real Unity physics, open the scene, return to the garage, select **Sunset Coast**, then choose **Speed Empire > Run Physics Simulation** from the Unity Editor menu. The runner temporarily takes control of the current Play-mode scene and shows its result in a dialog and in the Console; it tests acceleration, road contact, low- and high-speed guardrail impacts, head-on collisions, and coastal water recovery. It does not replace device testing.
