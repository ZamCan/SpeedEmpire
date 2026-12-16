# Project structure

- `Assets/Scenes/SpeedEmpire.unity`: bootstrap scene, included in Build Settings.
- `Assets/SpeedEmpire/GameRules.cs`: offline progression, prices, rewards, road curves, hills, banking and terrain heights.
- `Assets/SpeedEmpire/ArcadeVehicle.cs`: dynamic car rigidbodies, tire grip, impact damage, wreck recovery and water-stall behavior.
- `Assets/SpeedEmpire/SpeedEmpireGame.cs`: runtime world generation, solid tarmac/terrain/guardrails, water triggers, AI driving, input, menus, audio and local persistence.
- `Assets/Resources/Environments`: original generated panorama and asphalt textures, loaded from Resources at runtime.
- `Assets/Resources/SpeedEmpireFlat.shader`: bundled textured unlit, fog-compatible shader.
- `Assets/Resources/SpeedEmpireBackdrop.shader`: lightweight panoramic environment shader.
- `Assets/Editor/EnvironmentTextureImporter.cs`: mobile compression and texture import settings.
- `Assets/Editor/PhysicsSimulationRunner.cs`: Unity Play-mode PhysX simulation against the generated track.
- `Assets/Scripts`: disabled legacy scripts, retained for reference; these are not part of the playable game.
- `Packages` and `ProjectSettings`: Unity project configuration.
- `Tests`: standalone progression, road-rule and approximate vehicle-controller simulations.

The runtime creates its visuals procedurally. There are no imported car or environment models, no online services, and no monetization integrations in the playable implementation.
