# SpeedEmpire project structure

| Path | Responsibility |
| --- | --- |
| Assets/Scenes/SpeedEmpire.unity | Normal Editor and player entry, with the race game and editable stage |
| Assets/Scripts/Coastal | Course sampling, driving, opponents, presentation, input layout, sound and race flow |
| Assets/Resources/Coastal/Courses | Four measured routes, elevation, branches, sectors and prop placement |
| Assets/Resources/Coastal/Models | Reusable model assets, car and wheel LODs, collision road meshes and markings |
| Assets/Resources/Coastal/Materials | Shared bodywork, port, terrain, metal, lens and road materials |
| Assets/Editor | Model importer, grid framing and automated real-physics driving capture |
| Assets/Scripts/Core, Idle, Racing and UI | Profile, offline earnings, shared input controls and earlier racer implementation |
| Tools/Art | Original modeling tools, course authoring, palette and reproducible Blender asset previews |
| Tools/CI, Tests | Asset integrity and corridor checks, Unity API compilation, route and save regression checks |
| docs | Source attribution, audit, engineering brief and rendered previews |
