# SpeedEmpire project layout

## Playable Unity scene

- `Assets/Scenes/SpeedEmpire.unity` is the configured entry scene.
- `Assets/Scripts/Core/SpeedEmpireBootstrap.cs` assembles the three themed
  environments, three procedural circuit layouts, traffic, hazards, lighting,
  camera, HUD, main menu, garage, and results UI when the scene starts.
- `Assets/Scripts/Racing/` contains car movement, keyboard/touch input, rivals,
  two-direction traffic, resettable hazards and checkpoint-based race progress.
- `Assets/Scripts/UI/HoldDriveButton.cs` supplies held touch controls.
- `Assets/Scripts/Core/PlayerManager.cs` saves the local player profile and
  unlocked-car collection, and records race wins and offline earnings.
- `Assets/Scripts/Idle/IdleSystem.cs` claims capped offline income on startup
  and resume, and records when the application is backgrounded.

Open the repository with Unity 2022.3 LTS or later and play
`Assets/Scenes/SpeedEmpire.unity`. The scene and its city assets are generated
at runtime; no external art assets are needed.

## Service boundaries

Cloud saving and advertising are disabled until production service SDKs,
credentials, and ad unit IDs are configured. Local progress and offline play
work without those services. The current build is a playable 3D prototype, not
a shipping game with production vehicle art, audio, multiplayer, or store
integration.
