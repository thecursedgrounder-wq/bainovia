# Bainovia — guide for Hermes

Read this first, then `AGENTS.md` for production roles and workflow, then `HANDOFF.md` for the live state and full changelog. `HANDOFF.md` is the source of truth for what is done, verified, or still open.

## Rule from the user

- Update `HANDOFF.md` after every work step.
- Do not commit or push unless the user asks. `git` is not on PATH in the bash shell; use `git.exe` full path or let the user commit.
- Say what you checked and what you did not check. "Build succeeded" is not a visual check.

## What the project is

Bainovia is a dark-fantasy ARPG prototype. Cold storm-night werebear world (North: Bainovia) against the southern kingdom Spikslia. Unity 6000.5.6f1, Built-in Render Pipeline, Windows x64, legacy Input Manager.

Branch `pivot/moba-v1` starts the 3v3 action MOBA pivot ("Bainovia: Shattered Border"). The scene and runtime gameplay are still the single-player ARPG until the pivot code is wired in.

- Repo root: `C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia` (git repo)
- Unity project: `bainovia-unity\` (inside the repo)
- Standalone game: `bainovia-unity\Builds\Windows\Bainovia.exe`
- Player log: `C:\Users\ismai\AppData\LocalLow\DefaultCompany\Bainovia\Player.log`

## Documentation map

- `01_Design_Documents/` — MOBA pivot design docs (3v3 action MOBA):
  - `Bainovia_GDD.md` — game design document
  - `Combat_System.md` — 60Hz tick, damage math, CC diminishing returns, tower aggro
  - `Hero_Roster.md` — 6 launch heroes (3 North, 3 South)
  - `Magic_Runes_System.md` — Rune Forge items and ability mutations
  - `Map_Design_Borderlands.md` — "The Shattered Border" 3v3 map
- `01_Design_Documents/Archive_RPG/` — archived single-player RPG docs: `Enemy_Bestiary.md`, `Enemy_Rework.md`, `Bainovia_Enemy_Codex.md`
- Repo root: `Bainovia_GDD.md`, `Combat_System.md`, `Magic_Runes_System.md` are the old ARPG versions, kept for reference. Also `Worldbuilding.md`, `Character_Design.md`, `Faction_System.md`, `ENEMY_CONCEPT_PROMPTS.md`
- `3D_PLACEHOLDERS.md` — every placeholder 3D object still in the prototype
- `Project_Structure.md` — folder conventions
- `02_Art_Assets\Characters\` and `02_Art_Assets\Enemies\<enemy>\` — concept art + `hunyuan_input\` with `README_HUNYUAN.md`

## Hermes production setup

- Project: `bainovia` (primary folder is this repository).
- Kanban board: `bainovia-production`, bound to the project and set as the active board.
- Role briefs: `.hermes\agents\` (producer, game design, gameplay engineering, character art, animation, QA review).
- Project instructions: `AGENTS.md`.
- Roles are task briefs. Only the `default` Hermes profile is currently installed, so Kanban execution must use an available profile. A role brief does not create a separate authenticated agent seat. Add specialist profiles only after configuring each profile's provider/auth and confirming it appears in `hermes kanban assignees`.
- To create work, use the Bainovia Production board and write concrete outcomes and acceptance checks. For multiple tasks, use `hermes kanban swarm` with worker, verifier, and synthesizer profiles that actually exist. Do not start a dispatcher/gateway unless the user asks for background execution.
- Local Hermes currently reports a failing Google provider plugin (`ProviderProfile.__init__ ... forwards_max_tokens`), an in-progress/out-of-sync update, and missing/outdated Node/npm. Avoid provider, plugin, package, or update changes as part of project work; resolve those separately before relying on automated dispatch.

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

- Runtime scripts (ARPG prototype): `bainovia-unity\Assets\Scripts\` (`BainoviaCharacterController.cs`, `EnemyAI.cs`, `BossAI.cs`, `RuneMagicSystem.cs`, `SpiritCompanionSystem.cs`, `GameUI.cs`, `GameMenuUI.cs`, `EnemyHealthBar.cs`, `CameraController.cs`, `PrototypeNavMeshBaker.cs`, `BainoviaPostFX.cs`).
- MOBA pivot code (new `_*` folders): `bainovia-unity\Assets\_Core\` (Combat, Netcode, Data), `_Heroes\` (Movement, Definitions, Prefabs), `_Abilities\` (Core, Projectiles), `_Runes\` (Definitions, Runtime), `_Map\` (Structures, Jungle), `_AI\` (Minions, Bots), `_UI\HUD\`. Fish-Networking is not in `bainovia-unity\Packages\manifest.json`. The FishNet scripts do not compile yet, so Unity will not build until the package is installed.
- Builders (import settings, materials, animators, spawns): `BainoviaSceneBuilder.cs` — look for `Configure*Imports`, `Wire*Materials`, `Wire*Anim`, `CreateEnemies`.
- Real enemy models: `bainovia-unity\Assets\Models\enemies\*.fbx` + maps. Animator controllers: `bainovia-unity\Assets\Animators\`.
- Hunyuan GLB sources: `02_Art_Assets\Enemies\<enemy>\hunyuan_input\` (front.png = primary input, side.png = extra view, storm png = combined reference). Some GLBs are untextured (Hunyuan texture stage was broken).
- 3D tools: portable Blender at `%TEMP%\blender_port\blender-4.5.9-windows-x64\blender.exe` (may be cleaned by Windows; re-download from blender.org if missing). Retopo / bake / rig scripts live in `%TEMP%\*_work\` and can be lost — copy anything worth keeping into the repo.
- Mixamo animation sources: `02_Art_Assets\mixamo_animations\` (GLB animations).

## Open work

See the last "Still open / not verified" section in `HANDOFF.md`. As of 2026-12-20 the main threads are: real models for the remaining enemies (13 still need Hunyuan GLBs), animation wiring for the newer enemies, and the open menu / studio-name items.
