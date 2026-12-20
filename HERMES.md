# Bainovia — guide for Hermes

Read this first, then read `HANDOFF.md` for the live state and the full changelog. `HANDOFF.md` is the source of truth for what is done, verified, or still open.

## Rule from the user

- Update `HANDOFF.md` after every work step.
- Do not commit or push unless the user asks. `git` is not on PATH in the bash shell; use `git.exe` full path or let the user commit.
- Say what you checked and what you did not check. "Build succeeded" is not a visual check.

## What the project is

Bainovia is a dark-fantasy ARPG prototype. Cold storm-night werebear world (North: Bainovia) against the southern kingdom Spikslia. Unity 6000.5.6f1, Built-in Render Pipeline, Windows x64, legacy Input Manager.

- Repo root: `C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia` (git repo)
- Unity project: `bainovia-unity\` (inside the repo)
- Standalone game: `bainovia-unity\Builds\Windows\Bainovia.exe`
- Player log: `C:\Users\ismai\AppData\LocalLow\DefaultCompany\Bainovia\Player.log`

## Documentation map (repo root)

- `Bainovia_GDD.md` — game design document
- `Worldbuilding.md`, `Character_Design.md`, `Combat_System.md`, `Magic_Runes_System.md`, `Faction_System.md`
- `Enemy_Bestiary.md`, `Enemy_Rework.md`, `ENEMY_CONCEPT_PROMPTS.md`, `Bainovia_Enemy_Codex.md` — enemy design, prompts, live roster
- `3D_PLACEHOLDERS.md` — every placeholder 3D object still in the prototype
- `Project_Structure.md` — folder conventions
- `02_Art_Assets\Characters\` and `02_Art_Assets\Enemies\<enemy>\` — concept art + `hunyuan_input\` with `README_HUNYUAN.md`

## Scene and build rules

- The scene `bainovia-unity\Assets\Scenes\BainoviaPrototype.unity` is generated. Do not hand-edit it. Change `Assets\Editor\BainoviaSceneBuilder.cs` and rebuild with `BainoviaSceneBuilder.FullBuild`.
- Build from repo root:
  `powershell -ExecutionPolicy Bypass -File run-prototype.ps1`
  or Unity batchmode:
  `Unity.exe -batchmode -quit -nographics -projectPath <repo>\bainovia-unity -executeMethod BainoviaSceneBuilder.FullBuild -logFile <repo>\build.log`
- Check `build.log` for `Build result: Succeeded` and `Total errors: 0` (`BAINOVIA BUILD SUCCEEDED`).
- After the build, run `Bainovia.exe` and read `Player.log`: zero warnings, errors and exceptions expected.
- Never leave temporary probe or diagnostic scripts in `Assets`. Delete them (and their `.meta`) before the final build.

## Code and asset pipeline

- Runtime scripts: `bainovia-unity\Assets\Scripts\` (`BainoviaCharacterController.cs`, `EnemyAI.cs`, `BossAI.cs`, `RuneMagicSystem.cs`, `SpiritCompanionSystem.cs`, `GameUI.cs`, `GameMenuUI.cs`, `EnemyHealthBar.cs`, `CameraController.cs`, `PrototypeNavMeshBaker.cs`, `BainoviaPostFX.cs`).
- Builders (import settings, materials, animators, spawns): `BainoviaSceneBuilder.cs` — look for `Configure*Imports`, `Wire*Materials`, `Wire*Anim`, `CreateEnemies`.
- Real enemy models: `bainovia-unity\Assets\Models\enemies\*.fbx` + maps. Animator controllers: `bainovia-unity\Assets\Animators\`.
- Hunyuan GLB sources: `02_Art_Assets\Enemies\<enemy>\hunyuan_input\` (front.png = primary input, side.png = extra view, storm png = combined reference). Some GLBs are untextured (Hunyuan texture stage was broken).
- 3D tools: portable Blender at `%TEMP%\blender_port\blender-4.5.9-windows-x64\blender.exe` (may be cleaned by Windows; re-download from blender.org if missing). Retopo / bake / rig scripts live in `%TEMP%\*_work\` and can be lost — copy anything worth keeping into the repo.
- Mixamo animation sources: `02_Art_Assets\mixamo_animations\` (GLB animations).

## Open work

See the last "Still open / not verified" section in `HANDOFF.md`. As of 2026-12-20 the main threads are: real models for the remaining enemies (13 still need Hunyuan GLBs), animation wiring for the newer enemies, and the open menu / studio-name items.
