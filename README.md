# SpeedEmpire

A lightweight, offline arcade racing prototype for Unity 2022.3.21f1. Race three AI rivals through three colorful procedurally generated environments, earn credits, unlock destinations and cars, and upgrade your engine. Cars, scenery, road, shader, and engine sound are generated locally; there are no external art or service dependencies.

## Open and play

1. Install Unity 2022.3.21f1 with Windows Build Support and/or Android Build Support (SDK, NDK and OpenJDK).
2. Open this folder as a project in Unity Hub. Open `Assets/Scenes/SpeedEmpire.unity` and press Play. The scene creates the game at runtime.
3. Use **A/D** or **left/right arrows** to steer and **Space** to boost. The car accelerates automatically; **S/down** brakes and **Esc** pauses. On a touchscreen, hold the on-screen arrows and boost button. The game uses landscape orientation.
4. Win to unlock the next environment. Earn credits even when you don't win; spend them on cars and engine upgrades. Progress is saved locally using PlayerPrefs.

The scene is registered in Build Settings. Select **PC, Mac & Linux Standalone** (Windows) or **Android**, switch platform, configure your application identifier and signing as appropriate, then build. Android and Windows players require device testing, performance profiling, and platform-specific release configuration before distribution.

## Project notes

The playable implementation lives in `Assets/SpeedEmpire`, with a bundled shader in `Assets/Resources`. It uses primitive meshes and an unlit shader for a small rendering workload. The earlier, incomplete scripts remain in `Assets/Scripts` as a disabled legacy assembly: they reference Firebase, Google Mobile Ads, TextMesh Pro and post-processing packages that are **not** installed or used by the playable game. Online play, cloud saves, ads and in-app purchases are not implemented.

Progression and road-rule checks can be run separately with the .NET 11 SDK: `dotnet run --project Tests/SpeedEmpire.Tests.csproj`. They do not replace opening, playing, and building the project in Unity or testing on target hardware.
