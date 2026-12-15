# Project structure

- `Assets/Scenes/SpeedEmpire.unity`: bootstrap scene, included in Build Settings.
- `Assets/SpeedEmpire/GameRules.cs`: offline progression, prices, rewards and road curves.
- `Assets/SpeedEmpire/SpeedEmpireGame.cs`: runtime world generation, racing, input, menus, audio and local persistence.
- `Assets/Resources/SpeedEmpireFlat.shader`: bundled unlit, fog-compatible shader.
- `Assets/Scripts`: disabled legacy scripts, retained for reference; these are not part of the playable game.
- `Packages` and `ProjectSettings`: Unity project configuration.
- `Tests`: standalone progression and road-rule checks.

The runtime creates its visuals procedurally. There are no imported car or environment models, no online services, and no monetization integrations in the playable implementation.
