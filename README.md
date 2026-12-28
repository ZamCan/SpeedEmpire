# SpeedEmpire

An offline Unity arcade racer set around a working Indian Ocean ferry port. Harbor Shift is a 1.03 km circuit. Take the freight-yard cut under the crane, run the wide sea wall, or line up with the service ramp on the approach home. A two-lap race starts with four physical cars. Free Drive opens the same road with automatic throttle and a steady camera.

![Blender driving-view render of the Harbor Shift assets](docs/previews/harbor-grid.jpg)

## Open and drive

Open the repository root in Unity **2022.3.62f1**, then open **Assets/Scenes/SpeedEmpire.unity**. Choose **Speed Empire → Open harbor in Scene view** to frame the starter coupe. Press **Play → Race** for Harbor Shift or **Free drive** to explore. The course selector also opens Neon Harbor, Sunset Ridge and Pine Valley. Pine Valley has oncoming traffic.

| Action | Keyboard | Touch |
| --- | --- | --- |
| Steer | A/D or left/right arrows | Left/right pads |
| Accelerate | W or up arrow | Gas, or enable automatic throttle in Settings |
| Brake / start a drift | S or down arrow while steering | Brake while steering |
| Finish the drift | Ease steering toward center | Release the steering pad |
| Boost | Hold Space | Hold Boost |
| Return to the road | R | Recover |
| Pause / resume | Escape | Pause / Resume |
| Park in Free Drive and look around | P, then drag or press Q/E | Park, then drag the open view |

Race earnings and local engine upgrades use the existing player profile. Garage shows ownership, tuning level, cost and currency. Settings persist the throttle mode, handedness, camera, frame-rate target and two audio levels. Free Drive uses automatic throttle and lets you pull off the road to park at the ferry terminal. Race results report place, time and credits and have a one-tap retry.

## Inspect the assets

Edit the control points, landmarks and branch in `Tools/Art/courses.py`. Run it with Python and NumPy to bake the course JSON and road meshes. The drag-and-drop models and materials live under **Assets/Resources/Coastal**. Harbor Shift has an original terminal frontage, ferry, crane, freight stacks, roll-up loading bays, ticket windows and walking passengers. The other courses use dusk lighting, ridgeline terrain, and forested slopes. The garage shares one touring platform across five trims, with removable roof bars, louvers, splitters and wings on the four upgraded versions. The body, wheels and materials can also be reused independently in another scene.

[Starter coupe](docs/previews/starter-coupe.jpg) · [Freight yard](docs/previews/freight-yard.jpg) · [Passenger ferry](docs/previews/ferry-terminal.jpg) · [Asset credits and licensing](docs/ASSET_CREDITS.md) · [Original engineering brief and audit](docs/MASTER_ENGINEERING_PROMPT.md)

## Verification

Run `python3 Tools/CI/check_assets.py` and the three .NET 8 console projects in `Tests`. The asset check tests the baked collision corridor, hillside clearance and service-ramp trajectories. The driving suite runs both harbor routes with the shared steering and acceleration code on a planar fixture. The pull-request workflow also compiles the game and importer against Unity 2022.3.62f1 assemblies. In an activated editor, **Speed Empire → Drive both harbor lines and capture** runs the live scene with physics opponents, results, retry, Free Drive, pause and recovery. It writes PNGs and a drive log to `CoastalCaptures` and restores the local progression profile afterward. Close Play mode before starting the check. With Android Build Support installed, **Speed Empire → Build Android APK** builds the active game for an arm64 phone.

The images above were rendered from the game meshes in Blender. Actual Unity driving captures have their own output directory. Device frame times, touch feel, Android installation size and first-time player preferences require a measured build and device session.
