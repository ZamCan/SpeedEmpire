# SpeedEmpire

SpeedEmpire is a Unity 3D arcade racing prototype. Its included scene builds
three distinct closed circuits: Neon Harbor, Sunset Ridge and Pine Valley.
Traffic includes cars, motorcycles on the latter two circuits, and
oncoming vehicles on Pine Valley. Movable roadwork barrels add obstacles.
Cars, scenery, trackside spectator figures, roads and menus are made from
procedural meshes and Unity primitives at runtime. The cars are fictional,
and the spectator figures are stylized rather than photorealistic.
Neon Harbor opens onto a north quay with a moving passenger ferry. Its distant
skyline reuses the [original environment artwork from the foundation branch](https://github.com/ZamCan/SpeedEmpire/blob/33651432d8bf594c480c8ce9a5e43f4f3435e3eb/Assets/Resources/Environments/NeonCity.png).
The fictional sports cars use a tapered procedural body mesh rather than
a rectangular chassis and their wheels rotate with movement; vehicle physics
remains arcade-style.
The asphalt uses the ambientCG Asphalt 001 color map (CC0 1.0); see
[ambientCG](https://ambientcg.com/view?id=Asphalt001) and its
[license](https://ambientcg.com/license).

## Run

1. Open this folder with Unity **2022.3 LTS** or newer.
2. Open `Assets/Scenes/SpeedEmpire.unity` and press **Play**.
3. Choose a circuit using the arrows. **Start Race** starts a timed race with
   manual throttle. **Free Drive** opens the circuit with automatic throttle,
   a steady camera field of view and an empty road. Steer, hold the brake to
   slow down, and release it to accelerate again. Free Drive has no time
   limit or race rewards. Use **Pause → Back to Menu** to leave either mode.
   Drive with **WASD** or the arrow keys, hold **Space** for nitro and use
   **Esc** to pause. Touch controls support simultaneous steering and pedals.
   Amber chevrons mark the next checkpoint. Press **R** or **Reset** to
   recover just beyond the last accepted checkpoint, or to the grid before
   the first one. Recovery keeps earned laps and the current boost charge.
4. In a timed race, three rivals share the same ordered checkpoints and finish
   gantry. The HUD shows your position at the last split. After three laps,
   your place determines the payout. First place earns a win. Cars reaching
   the same split on the same physics step share the player's displayed place.
   Use **Race Again** for an immediate rematch. Earnings and the unlocked car
   collection save locally.

   Offline earnings are 100 coins per minute, capped at eight hours per absence.
   They are claimed once when the game starts or resumes, using the device's UTC
   clock. Existing profiles with legacy local timestamps start a fresh interval;
   offline earnings are local and cannot be trusted for competitive rankings.
   While running, the game checkpoints the timestamp once a minute to limit
   overcounting after an unexpected shutdown.
   The race HUD shows the next checkpoint, time remaining, and nitro charge.

The scene is selected as the build's starting scene in
`ProjectSettings/EditorBuildSettings.asset`. The UGUI dependency is declared
in `Packages/manifest.json`.

This repository contains procedural prototype visuals, not licensed production
vehicle models, soundtracks, or a configured online leaderboard. Firebase cloud
sync and ad delivery are deliberately disabled until production credentials,
SDK packages, and platform-specific ad units are supplied; progression remains
available offline.
The Unity build, device performance, accessibility, platform compliance and
store-release requirements still need validation before launch.

With the .NET 8 SDK, `dotnet run --project Tests/CircuitLayoutChecks` checks
circuit geometry and `dotnet run --project Tests/GameplayChecks` checks driving,
touch input, offline earnings, profile recovery, garage transactions, HUD safe
areas, and race flow against lightweight Unity stubs. These do not replace
Unity or device tests.

The game pauses when it loses focus or is backgrounded; use **Resume Race** to
continue. If a local player profile is unreadable, its original contents are
retained under the `PlayerDataCorruptJSON` PlayerPrefs key before a new profile
is created.

The [engineering master prompt](docs/MASTER_ENGINEERING_PROMPT.md) documents the
two Unity branches, the proposed Harbor Shift event, and the playtests and
phone measurements for the next milestones.
