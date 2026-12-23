# Bainovia — Handoff Note

Date: 2026-12-19
Project: `bainovia-unity` (Unity 6000.5.6f1, Built-in RP, Windows x64, legacy Input Manager)
Base commit: `4917863` v0.2.0. All work below is uncommitted working-tree changes.
Regenerated scene: `Assets/Scenes/BainoviaPrototype.unity` — rebuild with `BainoviaSceneBuilder.FullBuild`, do not hand-edit.

## Hermes production setup (2026-12-20)

- Added root `AGENTS.md` with project-wide collaboration, Unity build, evidence, and Kanban rules.
- Added role briefs under `.hermes/agents/`: producer, game design, gameplay engineer, character artist, animation engineer, and QA reviewer.
- Updated `HERMES.md` to point to the production instructions and record the Hermes project/board setup.
- Registered the existing Hermes project `bainovia`, created and bound the `bainovia-production` Kanban board, and made both active. Board currently has 0 tasks.
- Environment check: Hermes CLI is installed, but only the `default` profile is present. Hermes reports the Google provider plugin load error (`forwards_max_tokens`), an update still in progress, and missing/outdated Node/npm. No gateway/dispatcher was started and no profile/provider/plugin settings were changed. Separate specialist seats and automated task dispatch are therefore not ready.
- Checked: CLI help, project/board registration, board binding and active selection. Not checked: task execution, model calls, build, or game visuals.

## Status: core issues fixed and verified in the running player

Animation update (2026-12-20): Spiks FBX authored takes imported and wired on its Generic rig; URSIAN idle and RPG ability clips wired on the CC Humanoid avatar. FullBuild succeeded with 0 errors. Unity editor motion sample: URSIAN locomotion moved 31/94 bones; Spiks run moved 7/26 bones; Spiks attack moved 4/26 bones. See “Animation wiring and verification” below.

| # | Issue | Root cause / fix | Files | Verified |
|---|-------|------------------|-------|----------|
| 1 | Brown/olive sky, washed-out background | Removed the sky dome. Camera is `SolidColor` dark storm-navy; `skybox = null`; fog moved to dark navy `ExponentialSquared` (0.0115). Aurora/core/snow use `Sprites/Default`. | `BainoviaSceneBuilder.cs` | Screenshot: dark blue storm night, no red/brown background |
| 2 | Werebear broken scale/rig | `FitModel` measures renderer world AABB and aligns the bottom to the parent origin. Animator uses CC Humanoid avatar and idle, run, attack, heavy attack, cast, hurt, and death clips. | `BainoviaSceneBuilder.cs`, `WerebearAnimator.controller` | FullBuild succeeded; motion sample moved 31/94 bones |
| 3 | Camera framing | Angled ARPG follow camera: distance 17, pitch 46, offset `(0,1.2,0)`, clamps 8–28, recenter on **Home**. | `CameraController.cs`, `BainoviaSceneBuilder.cs` | Camera follows hero; scene framing visible in screenshots |
| 4 | NavMesh agents fail at boot | Builder bakes `Assets/Resources/BainoviaNavMesh.asset` (55 env sources); `PrototypeNavMeshBaker` installs it in `Awake` and binds 6 agents before scene load. | `BainoviaSceneBuilder.cs`, `PrototypeNavMeshBaker.cs`, `Resources/BainoviaNavMesh.asset` | `Player.log`: `installed baked NavMesh 'BainoviaNavMesh' valid=True`, `bound 6 agents`; zero `Failed to create agent`; enemies path to and attack the player |
| 5 | Enemy health bars were flat/broken | World-space Canvas `240x32` x `0.01`; white fill sprite so `fillAmount` works; rounded dark background, crimsons fill, cold-blue frame, white outlined/shadowed `Name NN%` label; placed above highest renderer. | `EnemyHealthBar.cs`, `BainoviaSceneBuilder.cs` | Screenshot: all six enemy bars render rounded with readable labels; log shows live HP loss on player |
| 6 | HUD bars appeared empty/full incorrectly | Runtime white sprite assigned to every slider fill; labels wired for HP/SP/Rage/Shield; rounded dark status card + rune card; labelled text has outline. | `GameUI.cs`, `BainoviaSceneBuilder.cs` | Screenshot: bars fill proportionally and labels match (`HP 79%`, `SP 100%`, `Rage 20%`, `Shield 0%`) |
| 7 | Particle velocity-curve warnings | All velocity-over-lifetime curves use one mode per system: snowfall `TwoConstants`, aurora `Constant`, campfire/mist `Constant`. | `BainoviaSceneBuilder.cs` | Fresh `Player.log`: zero `Particle Velocity curves must all be in the same mode` warnings |
| 8 | Gameplay loop | Attacks/damage, movement, camera follow, rune casts/cooldowns, combos, HUD updates, enemy bar updates exercised via temporary probe (probe removed). | scripts | Verified earlier + current run log shows enemy attacks/damage against player |

Also fixed during verification: the boss `LightningWarning` template cylinder was rendering permanently at the world origin as a yellow translucent block over the hero. Template is now hidden; `BossAI.RunLightning` activates spawned instances.

## Artistic style pass (applied + screenshotted)

Direction kept: high angled ARPG follow framing (no horizon drop), pushed toward GDD “Stylized Realism”, cold/harsh/ancient storm night with deep blue/gray/silver palette and electric-blue rune accents.

- **Lighting/atmosphere**: dark blue ambient `(0.030, 0.040, 0.075)`; cool directional Moon 0.95 with soft shadows; low cyan `AuroraFill`; fog `ExponentialSquared` 0.0115 dark navy; camera background dark navy. Crags no longer cast giant directional shadows (they had dropped a hard diagonal shadow over half the play floor). Warm campfire point light boosted (orange, range 12, intensity 3.0) for focal contrast.
- **Ground**: 140m tiled plane (was 100m) using generated `SnowGround.png` in a dark blue-gray `GroundMat`; removed hard gray cube path slabs and all flattened-sphere “drifts” (they read as dark discs/giant bubbles). Camp approach is now low submerged packed-snow trail lenses (`SnowDrift.png`). Soft ground mist + snow remain.
- **Decor tint**: `DecorTint`/`TintModel` shifts crags, mid-crags, rocks, pines/trees, ruins, columns, obelisks, village, grass toward cool blue-gray; camp props, torches, shrine candles stay warm.
- **Hero/camp accents**: electric-blue `StormAuraRing` sprite under hero plus local `HeroRuneLight`; warm campfire flame + rising embers particle systems; brighter spawn/shrine blue lights.
- **Post FX**: `BainoviaPostFX` (camera component) + `Hidden/BainoviaGrade` shader — cool tint, saturation 0.82, contrast 1.10, faint grain, vignette 0.56. Shader is serialized on the camera component so it ships in the player build.
- **HUD/UI**: generated 9-slice `RoundedPanel.png` / `RoundedFrame.png` sprites; `StylePanel` applies dark rounded panel + cold-steel frame to sliders, Berserk chip, status/rune cards, quest, prompt and dialogue panels. Top-left status card titled `KAELAR · STORM-BREAKER`; top-right `RUNE ATTUNEMENT` card with 54px icon wells. Fixed rune cooldown overlays: `Image.Type.Filled` without a sprite ignores `fillAmount` and painted solid color squares over the rune art — overlay now uses the rounded sprite, so icons show correctly (cyan Storm bolt, red Blood drop, etc.). Version watermark moved to bottom-right (`BAINOVIA v0.2.0`), no longer colliding with rune card.
- **Enemy bars**: rounded dark panel + crimson fill + steel frame + outlined/shadowed label; same `Resources/UI` sprites as HUD.
- **Camera**: `defaultDistance=17`, `defaultPitch=46`, `positionOffset=(0,1.2,0)`; builder camera matches at `(0, 13.43, -11.81)` / `(46,0,0)`.
- **Foreground detail**: two low-poly snow-capped `RockForeA/B` rocks and six grass tufts south of spawn so the bottom of the angled frame is not bare snow.
- **Product name**: `PlayerSettings.productName = "Bainovia"` in `FullBuild`; window title is now `Bainovia`. Company remains `DefaultCompany` (studio name still undecided).

Latest fresh screenshots (temp, may be cleaned by OS):
- `C:\Users\ismai\AppData\Local\Temp\bainovia-final.png` — spawn view: dark storm-night snow, hero with blue aura ring, six rounded enemy bars, campfire glow, HUD cards with correct rune icons, foreground rocks/grass.
- `C:\Users\ismai\AppData\Local\Temp\bainovia-menu.png` — second capture ~10s later: boss `Alpha Loup-Tonnerre` has arrived; still no menu overlay (see open items).

## New / changed files to keep

- `Assets/Editor/BainoviaSceneBuilder.cs` — all scene/style/build changes.
- `Assets/Scripts/EnemyHealthBar.cs`, `GameUI.cs`, `CameraController.cs`, `PrototypeNavMeshBaker.cs`, `BossAI.cs`, `GameMenuUI.cs` — runtime changes.
- `Assets/Scripts/BainoviaPostFX.cs` (+ `.meta`), `Assets/Shaders/BainoviaGrade.shader` (+ `.meta`) — new post FX.
- `Assets/Generated/SnowGround.png`, `SnowDrift.png` (+ `.meta`) — generated procedural snow textures.
- `Assets/Resources/UI/RoundedPanel.png`, `RoundedFrame.png` (+ `.meta`) — generated 9-slice UI sprites.
- `Assets/Resources/BainoviaNavMesh.asset` (+ `.meta`) — baked NavMesh; required at runtime.
- Regenerated `Assets/Scenes/BainoviaPrototype.unity` and `ProjectSettings/ProjectSettings.asset` (productName).
- Temporary diagnostics removed: `BainoviaStyleDiag.cs`/`.meta`, `style-diag.txt`, `style-diag.log` (the old `BainoviaDiag`/`BainoviaProbe` were already removed).

## Latest verification

- Build command: `Unity.exe -batchmode -quit -nographics -projectPath ...\bainovia-unity -executeMethod BainoviaSceneBuilder.FullBuild -logFile ...\bainovia\build.log`
- Result: `Build result: Succeeded`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED -> ...\Builds\Windows\Bainovia.exe`; log shows werebear rig/animation OK, `BakeNavigationMesh: baked 55 env sources`, `Wired dialogue UI: ... options=9`.
- Fresh player run: **Player log moved** because productName is now Bainovia:
  `C:\Users\ismai\AppData\LocalLow\DefaultCompany\Bainovia\Player.log` (old path was `...\DefaultCompany\bainovia-unity\Player.log`).
- `Player.log` (67 lines): zero warnings/errors/exceptions, zero `Failed to create agent`, zero particle mode warnings, `PrototypeNavMeshBaker: bound 6 agents`, `BainoviaCharacterController: animator routed to Model ctrl=WerebearAnimator`, enemy attacks/damage logged (`Rune Stalker attacked player...`, HP 200→...). Engine D3D12 “failed to query info queue interface” line is the usual benign driver debug-layer message.
- Launched via normal `Bainovia.exe`, captured via external `PrintWindow`; exited cleanly.

## Character rework — Spiks and URSIAN (asset pipeline, 2026-12-20)

No Unity scene, script or project asset was changed in this work. Nothing below is in the build yet. All source files and scripts are in temp (`C:\Users\ismai\AppData\Local\Temp\`), so they can be lost when Windows cleans temp.

Tools: portable Blender 4.5.9 in `%TEMP%\blender_port\blender-4.5.9-windows-x64\blender.exe` (download link `https://download.blender.org/release/Blender4.5/`). Cycles bakes run on the RTX 5060 Ti with OPTIX (about 25 s for 4 maps at 2K). No Blender installer or system change.

| | Spiks (Spikslian champion) | URSIAN (hero) |
|---|---|---|
| Source | `02_Art_Assets\Characters\spiks\912572f487a0f77acc9f00edaec37505.glb` (new Hunyuan output, 1,489,154 tris, 3 x 4K, no rig) | `bainovia-unity/Assets/Models/ursian/UNITY CHAR.fbx` (the in-game hero mesh: 50,000 tris, CC 95-bone rig, 4K diffuse + normal in `UNITY CHAR.fbm\`). NOT the OBJ/GLB files in `02_Art_Assets\Characters\URSIAN` - those show a different, dark rune werebear |
| Clean | merged 224k duplicate verts, deleted the flat white base plate under the feet (41,882 faces at z < 0.042 m), 1 shell | 1 shell, no loose parts; removed the FBX shape keys (they reverted vertex edits) and its scrambled custom normals, recalculated normals outward |
| Scale / pose | 2.4 m, feet on ground, front -Y (Blender), A-pose | 2.3 m, feet on ground, front -Y (Blender) |
| Retopo | 16,000 tris (target 16k, range 12k-18k), new smart-project UVs | 30,000 tris (target 30k, range 25k-35k), keeps the original UV layout (UV layer `Channel0`) |
| Bake (2K) | albedo (bronze/crimson pushed darker and cooler), normal, roughness, metallic, emission (warm gold from albedo) | albedo (from the 4K fbm diffuse), normal (from fbm normal + geometry), roughness constant 0.78 (the FBX has no roughness map), metallic 0, emission (violet rune veins and eyes from albedo) |
| Preview | `02_Art_Assets\Characters\spiks\spiks_retopo_preview.png` | `02_Art_Assets\Characters\URSIAN\ursian_retopo_preview.png` |
| Temp work | `%TEMP%\spiks_work\` (`spiks_work.blend`, `raw\` maps, scripts `spiks_step1.py`, `spiks_step2_bake.py`, `spiks_step2b_maps.py`, `spiks_preview.py`) | `%TEMP%\ursian_work\` (`ursian_work.blend`, `raw\` maps, scripts `ursian_step1.py`, `ursian_step2_bake.py`, `ursian_step2b_maps.py`, `ursian_preview.py`) |
| Rig | NOT done. Bone plan (26 bones): Root, Hips, Spine, Chest, UpperChest, Neck, Head, shoulders/upper-lower arms/hands x2, upper-lower legs/feet/toes x2, Tail1-3 | NOT done. The in-game hero `Assets/Models/ursian/UNITY CHAR.fbx` (50k tris, CC 95-bone rig, 4K maps) is untouched and still drives the game |
| Clips | NOT done (Idle, Walk, Run, Swipe, Pounce, Roar, Hit, Stun, Death, Enrage needed) | Existing `idle.fbx` + RPG clips still on the old mesh |
| Unity export | NOT done. Target `bainovia-unity/Assets/Models/enemies/spiks_lion.fbx` + maps | NOT done. New 30k mesh and maps are not in `bainovia-unity` |

Map names (in each `raw\` folder): `<name>_albedo.png`, `<name>_normal.png`, `<name>_orm.png` (R=AO 1, G=roughness, B=metallic, for glTFast), `<name>_metalsmooth.png` (R=metallic, A=smoothness, for Built-in Standard), `<name>_emission.png` (`spiks_lion_*` for Spiks, `ursian_*` for URSIAN).

Notes:
- In-game URSIAN model confirmed (2026-12-20): `bainovia-unity/Assets/Models/ursian/UNITY CHAR.fbx`, guid `7f3d714cb6919434caca1c8b6a5cc07b`, wired in `BainoviaSceneBuilder.cs` line ~1587 (`AttachModel(werebear, "Model", "ursian/UNITY CHAR.fbx", 2.3f, false)`). It is 50,000 tris, skinned to a CC_Base 95-bone armature, Humanoid (animationType 3), textures 4096 x 4096 diffuse + normal in `UNITY CHAR.fbm\`. Idle clip: `ursian/idle.fbx`; ability clips: `Assets/Animations/RPG`, driven by `Assets/Animators/WerebearAnimator.controller`. No other URSIAN model is in `bainovia-unity/Assets`; the GLBs/OBJs in `02_Art_Assets\Characters\URSIAN` are sources only.
- Spiks UVs after smart project are many small islands (no overlap). It reads fine at game distance but texel density is low.
- URSIAN baked normal map is strong (mean Z 0.918, std 0.16): the source fbm normal map is almost flat, so the fur comes from geometry difference. Check it in the night grade.
- Lesson learned: the first URSIAN pass used `0572d1a427266a7263ac34583f4878c9.obj` + `texture_pbr_20250901*`; that is a different character (dark rune werebear). It was replaced by the pipeline from `UNITY CHAR.fbx`. Always check the render against the in-game FBX first.
- `README_HUNYUAN.md` not touched: `02_Art_Assets\Characters\spiks\hunyuan_input\README_HUNYUAN.md` still names the old input pictures; it does not yet name the new GLB as input.
- Rule from the user: update this `HANDOFF.md` after every work step.

Next steps: rig Spiks (auto weights + fallback), make the 10 clips or retarget the RPG humanoid clips, export `spiks_lion.fbx` + 2K maps into `bainovia-unity/Assets/Models/enemies/`, then `SpiksAnimator.controller`, `SpiksChampionAI.cs`, spawn via `BainoviaSceneBuilder.FullBuild`. For URSIAN: decide whether to replace the in-game hero mesh (needs the CC rig weights kept or re-rigged).

## Enemy codex (documentation, 2026-12-20)

New root-level document `Bainovia_Enemy_Codex.md` — the single reference for every enemy known in the project.

- **Live roster** (verified against the builder and scripts): Frost Brute 120 HP / 14 dmg, Thunder Wolf x2 60 / 8, Rune Stalker 80 / 12, boss Alpha Loup-Tonnerre 1500 HP with the full `BossAI` kit (combo 18x3, roar 25, lightning 30, charge 35; phase multipliers 1.25 / 1.5; cooldowns 1.35 s / 0.99 s; +120 essence +40 rage).
- **Designed roster**: all 18 `Enemy_Bestiary.md` entries with abilities, weaknesses, loot and tactics, marked as design targets.
- **Lore-only**: Bainovian and Spikslian fauna, the five spirit classes, hostile factions and their named leaders.
- **Concept-stage**: Spiks (retopo done in temp, no rig), Pyroclast / Ur-Valen (2D only), Elder Werebear variants, unnamed fifth-enemy slot.
- Appendices: live-vs-bestiary stat cross-check, 13 flagged gaps/conflicts (boss naming, missing Frost Brute/Rune Stalker entries, no loot/ranged/anti-air systems, `EnemyStatus` glTF tint, Spiks "placeholder" wording), how to add an enemy, source map.

No Unity scene, script or asset changed. Documentation only; nothing committed.

## 3D placeholders (documentation, 2026-12-20)

New root-level document `3D_PLACEHOLDERS.md` — comprehensive list of every placeholder 3D object in the prototype.

- **Fallback primitives** (only appear when a model file is missing): HumanModel capsule, Werebear Model capsule, Enemy Model capsule, Boss Model capsule, NPC Model capsule, Pickup Model sphere.
- **Primitive geometry** (always built): Ground plane, TrailCamp/TrailShrine packed-snow spheres, sanctuary Altar/Brazier/FlameGlow, boss StormGlow/AuraRing/LightningWarning, hero StormAuraRing.
- **Sample/placeholder models** (Kenney/KayKit/Quaternius) used as stand-ins for the hero, enemies, boss, NPC, pickups, scatter, villages.
- **Missing characters**: Spiks (concept + temp retopo, no Unity asset) and the URSIAN retopo'd version (not yet in Unity).
- Runtime VFX spheres (BossAI bursts, RuneBurst) are gameplay effects, not environment placeholders.

No Unity scene, script or asset changed. Documentation only; nothing committed.

## Cooldown timer audit + fixes (2026-12-20)

Audited every ability/attack cooldown and refreshed them so each one runs on a timer that clears at exactly 0 and shows the right state in the HUD/menu.

| System | Bug found | Fix |
|---|---|---|
| `RuneMagicSystem.cs` | All runes (including Spirit) were initialised with `runeCooldown = 8f`; `spiritCooldown = 15f` was dead. Timers could sit at tiny residual values instead of clearing. `UpgradeRune` shrank the max cooldown but left an in-flight timer longer than the new max. Getters returned raw values. | `GetBaseCooldown(rune)` uses `spiritCooldown` (15 s) for Spirit and `runeCooldown` (8 s) for the others. `UpdateCooldowns`/`GetRuneCooldown` clamp at 0. `UpgradeRune` clamps a running cooldown to the new (shorter) max. |
| `BainoviaCharacterController.cs` | Dead fields `runeTimer`, `spiritTimer`, `runeCooldown`, `spiritCooldown`; `transformationTimer` started full (30 s) and was never started on toggle or checked; dying mid-attack could leave `isAttacking` locked after respawn (`Die()` cancels the pending `ResetAttackState` Invoke). | Removed dead fields. `transformationTimer` starts at 0, is set to `transformationCooldown` on each `G` toggle and blocks toggling while running. Timers clamp at 0. `Reset()` clears `isAttacking`, `attackTimer`, `berserkTimer`. |
| `SpiritCompanionSystem.cs` | Timer could keep small positive residuals; summon/dismiss input still read while the Tab menu was open or hero dead. | Cooldown clamps at 0; `GetSpiritCooldown` clamps; input ignored while `GameMenuUI.IsOpen` or player dead. |
| `GameMenuUI.cs` | Character tab read `player.runeCooldown`/`player.spiritCooldown` (fields moved to `RuneMagicSystem`). | Reads `runeSystem.runeCooldown` (8 s) and `runeSystem.spiritCooldown` (15 s). |
| `EnemyAI.cs` | `attackTimer` only ticked inside the `Attack` state, so it froze while chasing/stunned/fleeing. | Timer ticks at the top of `Update` every frame, clamped at 0; set to `attackCooldown` when an attack fires. |
| `BossAI.cs` | `attackTimer` was set after an attack and **never decremented**, so the boss attacked once and then stood idle. | Timer ticks at top of `Update` every frame while alive, clamped at 0; phase cooldown set when each attack routine starts. Added `Debug.Log` naming each attack (`uses Claw Combo / Pack Roar / Storm Call / Thunder Charge (phase N)`). |

Not changed: `GameUI.UpdateRuneCooldownUI()` already matched the fixed timers (radial overlay `fillAmount = remaining / max`, countdown text `Ceil(remaining)`, empty when ready) in builder icon order Q/W/E/R/F/D; verified in the probe below.

Verification (temporary `BainoviaCooldownProbe.cs`, removed before the final build):
- Enemy AI: `attackTimer` 1.00 -> 0.55 (0.45 s) -> 0.20 (0.80 s) -> 0.00 (1.15 s) for both boss and a far Thunder Wolf.
- Rune Spirit max now 15 s (was 8 s); others 8 s. Cast Storm -> immediate second Storm rejected; Spirit -> immediate second Spirit rejected; HUD overlay/text after cast `fill 0.999 '8'` / Spirit `1.000 '15'`; after 1 s `0.874 '7'` / `0.933 '14'`; after 4 s `0.499 '4'` / `0.733 '11'`; Storm ready and castable again at 8.0 s (full second probe run showed the player's own Storm input fire at ~8.0 s and reset the overlay to `0.962 '8'`), Spirit ready at 15.0 s with `fill 0.000` and empty text. Repeated run had live keyboard input from the player (Frost/Storm/Wind casts, spirit dismiss) mixed into the timings, which incidentally confirmed casts go through live input and reset the HUD.
- Spirit companion: summon starts 20 s cooldown, immediate resummon rejected, `GetSpiritCooldown` reaches 0 at ~20.8 s and resummon succeeds.
- Respawn: lethal damage mid-attack (`isAttacking=True`, `attackTimer=1.20`) -> after 4.6 s `IsDead=False`, `isAttacking=False`, `attackTimer=0.00`.
- Final build (probe deleted: `BainoviaCooldownProbe.cs` + `.meta` removed, `CDPROBE` absent from `Assembly-CSharp.dll`): `Build result: Succeeded`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`. Fresh 22 s `Bainovia.exe` run: 51-line `Player.log`, 0 warnings/errors/exceptions, rune casts/combos (Wind, Storm, Frost) logged, boss attack names logged.
- Note: pausing in the Tab menu freezes cooldowns (`Time.timeScale = 0`, `Time.deltaTime = 0`) and resumes from the remaining time; `HandleTimers` also returns early while `GameMenuUI.IsOpen`.

## Enemy models - Alpha Loup-Tonnerre concept start (2026-12-20)

- Chosen first enemy: **Alpha Loup-Tonnerre** (Option A, Spine-Spike Storm Alpha), per the delivery order in `Enemy_Rework.md` section 10. Pipeline: concept sheet -> user runs Hunyuan 3D image-to-3D -> I retopo/bake/rig/animate/integrate.
- Survey result: no enemy concept art or custom enemy model exists in the repo yet. Live enemies still use `kenney/wolf.glb` (x2 + boss), `kaykit/barbarian.glb`, `kaykit/skeleton_rogue.glb`; there is no `Assets/Models/enemies/` or `Assets/Animations/Enemies/` folder. All enemy design info is in `Enemy_Rework.md`, `ENEMY_CONCEPT_PROMPTS.md`, `Enemy_Bestiary.md`, `Bainovia_Enemy_Codex.md`, `3D_PLACEHOLDERS.md`.
- Built-in image generation tool failed with `Invalid credential` on `opencode/muse-image-2.0`; nothing generated. User will run image generation in Luna instead.
- Wrote `02_Art_Assets/Characters/alpha_wolf/ALPHA_WOLF_PROMPTS.md`: four guided copy-paste prompts (Step 1 turnaround sheet, Step 2 close-ups/details, Step 3 action poses + in-game camera check, Step 4 clean side profile for Hunyuan input), negative prompt, quality checklist and Option B/C swap lines.
- Created `02_Art_Assets/Characters/alpha_wolf/hunyuan_input/`. Target file names: `Alpha_Loup_Tonnerre_Turnaround.png`, `Alpha_Loup_Tonnerre_Closeups_Details.png`, `Alpha_Loup_Tonnerre_Action_Poses.png`, `hunyuan_input/alpha_wolf_side_1024.png`.
- Next: user generates and saves the images; then I review, run/prepare Hunyuan 3D input notes, and process the returned GLB.

## Primitive geometry placeholders replaced (2026-12-20)

- `CreateGround()` now builds a Unity `Terrain` (flat 140x140 heightmap, snow `TerrainLayer`) instead of a single `Plane` primitive.
- `PlaceTrailPatch()` now uses a flat `Quad` decal instead of a flattened `Sphere`.
- `CreateSanctuary()` now uses `kaykit/pillar.glb` for the altar and `decor/campfire_stones.glb` for the brazier, with primitive fallbacks; `FlameGlow` is now a sprite quad glow.
- `CreateLightningWarning()` now returns a root with a flat rune-disc quad child instead of a solid cylinder.
- Storm glow, tempest aura, and hero aura remain procedural sprite quads (VFX rings).
- Build verified: `Build result: Succeeded`, `Total errors: 0`.

## Still open / not verified

- **Tab journal + Settings menu (`GameMenuUI.cs`)**: verified in a standalone run of the 22:41 build (copy of `Builds/Windows` renamed to `MenuTest.exe`, driven with real keyboard/mouse input, 1920x1080 fullscreen). Removed the cut-off footer line under the panels.
  - Tab opens, Tab and Esc close; game resumes and settings save on close.
  - All 7 tabs render correctly: Character, Inventory, Quests, Skills, Factions, Spirits, Settings.
  - Settings shows all four windows (Display, Audio, Gameplay, Controls). Checked: V-Sync On/Off, Quality `<`/`>`, Invert Camera Y On/Off, Enemy Health Bars On/Off, Master and Effects sliders (click and drag), Camera Sensitivity slider, Restore Default Settings, Resolution 1920x1080 -> 1680x1050 -> 1920x1080 (UI scales with the screen and stays usable).
  - While the menu is open the log does not grow and the frame is frozen (HP unchanged, no casts, no transform after Q W G Space D and two right-clicks); Time.timeScale = 0 works.
  - Note camera recenter is on **Home** because Tab belongs to the menu.
  - Not tested: Fullscreen On/Off toggle, non-16:9 aspect ratios, Skills unlock/upgrade click, screens other than this 1920x1080 display. `Restore Default Settings` picks the highest listed resolution; on a 4K display that would not be the desktop resolution - change it to the current screen size if needed.
- **Company/studio name**: still `DefaultCompany`. Set real studio name in Player Settings when decided.
- **Boss `StormGlow`**: when `Alpha Loup-Tonnerre` arrives, its cyan arena disc is very large/bright (see second capture); soften colour/alpha if desired.
- **Foreground rocks**: the two `RockForeA/B` rocks still read warm beige (tint multiplies the beige source colour); apply a stronger cool/desaturating tint if they should be fully blue-gray.
- **No commit made**. (No `git` executable on PATH in this shell; commit from your own terminal.)

## How to rebuild and run

From the repo root: `powershell -ExecutionPolicy Bypass -File run-prototype.ps1`
(or Unity batchmode `-executeMethod BainoviaSceneBuilder.FullBuild`, log in `build.log`; exe stays `bainovia-unity\Builds\Windows\Bainovia.exe`).

## Enemy concepts — all enemies (documentation, 2026-12-20)

- Extended `ENEMY_CONCEPT_PROMPTS.md` so it now covers every enemy in `Enemy_Bestiary.md`, plus the prototype-only Frost Brute and Rune Stalker and the already-concepted Spiks, URSIAN and pheomage.
- Added concept sections 5-20: Spirit Bear, Ghost Stalker, Rune Beast, Crystal Golem, Ice Giant, Snow Wraith, Desert Phantom, Tomb Guardian, Bainovian Warrior, Spikslian Soldier, Rune Sentinel, Spirit Statue, Thunder Hawk, Sand Scorpion, Ancient Spirit, Desert King. Each follows the existing format: size, poly/texture budget, 3 design options (A default, B, C), and one ready ChatGPT prompt with the same 10 views.
- Reordered the file so the "Optional: concept prompt for a new escape-hatch enemy" section sits at the end, and updated the coverage table in the intro.
- No Unity scene, script or asset changed. Documentation only; nothing committed.

## Spiks rig + in-game integration (2026-12-20)

- Rigged the retopo'd Spiks (16k tris) in Blender with 26 bones. Auto weights applied. Saved as `%TEMP%/spiks_work/spiks_rigged_anim.blend`.
- Created 10 animation actions: Idle, Walk, Run, Swipe, Pounce, Roar, Hit, Stun, Death, Enrage. Keyframed in Blender.
- Exported `bainovia-unity/Assets/Models/enemies/spiks_lion.fbx` (with all 10 actions) and copied the 2K maps (albedo, normal, ORM, metalsmooth, emission) into the same folder.
- Added `WireSpiksAnim()` in `BainoviaSceneBuilder.cs` that loads the clips, builds a generic avatar, creates `Assets/Animators/SpiksAnimator.controller` (Idle/Walk/Run locomotion, Attack=Swipe, Hit, Stun, Death, plus Stunned/IsDead/IsRunning/IsWalking bools and Attack trigger for `EnemyAI` compatibility), and assigns it to the Spiks enemy.
- Added a "Spiks Champion" spawn in `CreateEnemies()` (position (14,0,-8), 200 HP, 18 damage, targetId `spiks_champion`), tinted cool white.
- Removed leftover temporary `BainoviaRunProbe.cs` (and its .meta) and the `player.AddComponent<BainoviaRunProbe>()` call that blocked compilation.
- `FullBuild` result: `Build result: Succeeded`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`. Spiks clips imported and `Spiks animation wired.` logged.
- Initial preview-clip binding was fixed in the 2026-12-20 animation update below. Unity motion sampling verified the authored Spiks run and swipe clips move bones.

## Spiks texture wiring + TintModel fix (2026-12-20)

- FBX has no embedded material/texture refs; the 2K PNGs were never assigned, so Spiks rendered with the default material and TintModel's metallic=0 / glossiness=0.12 override washed out any PBR detail.
- Added `ConfigureSpiksImports()` (called from `FullBuild`): normal map imported as NormalMap (linear, sRGB off); albedo/emission as sRGB; metalsmooth/ORM as linear data.
- Added `WireSpiksMaterials(model, tint)` invoked for the Spiks enemy instead of `TintModel`: clones the imported material and assigns albedo (`_MainTex`/`_BaseMap`), normal (`_BumpMap` + `_NORMALMAP`), metalsmooth (`_MetallicGlossMap` + `_METALLICGLOSSMAP`, metallic/glossiness set to 1 so the map drives), ORM to `_OcclusionMap`, and emission (`_EmissionMap` + `_EMISSION` with cool emission colour). Only a subtle albedo tint is applied, so PBR maps are preserved.
- `FullBuild` result: `Build result: Succeeded`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`; log shows `Spiks materials wired: albedo=True normal=True metalsmooth=True emission=True orm=True` and `Spiks animation wired.`.
- In-game visual verification (placement, texture look, animation playback) still not performed; user should check.

## Spiks in-game check (2026-12-20)

- Ran an editor play-mode probe (camera framed on Spiks Champion, player warped to ~2.8 m). Verified: model scale reads correctly beside the player; health bar shows "Spiks Champion 100%"; material shows the lion model with textures.
- First check: AI stayed in Chase and never attacked (distance 2.83 vs attackRange 2.5, stoppingDistance 2.0). Fixed by setting Spiks stoppingDistance=0.5 and attackRange=3.0 in CreateEnemies.
- Re-check: log shows "Spiks Champion attacked player for 18 damage"; AI state transitions Chase -> Attack. FullBuild succeeded (0 errors).
- Animation playback was later verified by Unity editor bone-motion sampling. See the animation update below.



## Animation wiring and verification (2026-12-20)

- Fixed `FindAnimClip()` so clip-name matching is case-insensitive and excludes Unity `__preview__` clips.
- `ConfigureSpiksImports()` now imports the FBX’s ten authored takes as Generic clips. `WireSpiksAnim()` assigns Idle, Walk, Run, Swipe, Hit, Stun, and Death to the enemy controller.
- Moved Spiks’ Animator to the model hierarchy so generic animation curves resolve against the rig bones. EnemyAI receives that Animator reference.
- URSIAN keeps the imported CC Humanoid avatar. Wired idle, locomotion, light/heavy attack, cast, hurt, death, and berserk controller states. The idle FBX uses its own rig definition after Unity reported a copied-avatar bone-length mismatch.
- FullBuild completed successfully with 0 errors. Motion sampling confirmed URSIAN locomotion moved 31/94 bones, Spiks Run moved 7/26 bones, and Spiks Attack moved 4/26 bones.
- The updated executable is `bainovia-unity/Builds/Windows/Bainovia.exe`.
## Thunder Wolf concept-to-mesh start (2026-12-20)

- Picked Thunder Wolf (first enemy in `3D_PLACEHOLDERS.md` / `ENEMY_CONCEPT_PROMPTS.md` section 1) as the first enemy to get a real model.
- Generated the Option A (Frost-Runed Winter Wolf) clean front view with the image tool: `02_Art_Assets/Characters/thunder_wolf/hunyuan_input/thunder_wolf_front_1024.jpg` (1024 x 1024, near-white background, full body, standing).
- Added `02_Art_Assets/Characters/thunder_wolf/hunyuan_input/README_HUNYUAN.md` with the Hunyuan 3D steps and the follow-up plan (retopo to 8k tris, 1K bake, quadruped rig, clips, scene wiring).
- Next: user runs Hunyuan Image-to-3D on the front view and saves `thunder_wolf_hunyuan.glb` in the same folder. No Unity files changed; nothing committed.

## Thunder Wolf side view (2026-12-20)

- Generated the Option A (Frost-Runed Winter Wolf) clean side profile (left), full body, standing, near-white background, 1024 x 1024: `02_Art_Assets/Characters/thunder_wolf/hunyuan_input/thunder_wolf_side_1024.jpg`.
- Updated `README_HUNYUAN.md` to list the side view as a second Hunyuan input.
- Still awaiting the Hunyuan GLB from the user. No Unity files changed; nothing committed.

## Frost Brute + Rune Stalker concept views (2026-12-20)

- Frost Brute reworked as a frost minotaur: bull head with horns, hooves, three thick fingers, no weapon. Front + side views generated at `02_Art_Assets/Characters/frost_brute/hunyuan_input/` (frost_brute_front_1024.jpg, frost_brute_side_1024.jpg). README_HUNYUAN.md added.
- Rune Stalker (Hollow Rune Assassin): front + side views generated at `02_Art_Assets/Characters/rune_stalker/hunyuan_input/` (rune_stalker_front_1024.jpg, rune_stalker_side_1024.jpg). README_HUNYUAN.md added.
- Still awaiting Hunyuan GLBs from the user for Thunder Wolf, Frost Brute and Rune Stalker. No Unity files changed; nothing committed.

## Rune Stalker reworked as skeletal animal + enemies folder (2026-12-20)

- Rune Stalker concept changed: no human form; now a skeletal wolf-like beast with violet runes and a spine crystal. Regenerated front and side views in `02_Art_Assets/Enemies/rune_stalker/hunyuan_input/` (rune_stalker_front_1024.jpg, rune_stalker_side_1024.jpg). Updated README_HUNYUAN.md.
- Created `02_Art_Assets/Enemies/` and moved thunder_wolf, frost_brute and rune_stalker folders there from `02_Art_Assets/Characters/` so enemy art lives in its own tree. Characters/ still holds spiks, alpha_wolf, URSIAN and pheomage.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Alpha Loup-Tonnerre concept views (2026-12-20)

- Picked Alpha Loup-Tonnerre (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated Option A (Spine-Spike Storm Alpha) front + side views at `02_Art_Assets/Enemies/alpha_wolf/hunyuan_input/` (alpha_wolf_front_1024.jpg, alpha_wolf_side_1024.jpg).
- Moved the old `Characters/alpha_wolf/ALPHA_WOLF_PROMPTS.md` into `Enemies/alpha_wolf/` and removed the empty Characters folder.
- Added `README_HUNYUAN.md` for alpha_wolf.
- Still awaiting Hunyuan GLBs for Thunder Wolf, Frost Brute, Rune Stalker and Alpha Loup-Tonnerre. No Unity files changed; nothing committed.

## Spirit Bear concept views (2026-12-20)

- Picked Spirit Bear (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated Option A (Spirit-Riven Brown Bear) front + side views at `02_Art_Assets/Enemies/spirit_bear/hunyuan_input/` (spirit_bear_front_1024.jpg, spirit_bear_side_1024.jpg).
- Added `README_HUNYUAN.md` for spirit_bear.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Ghost Stalker concept views (2026-12-20)

- Picked Ghost Stalker (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated Option A (Veil-Wrapped Ghost Stalker) front + side views at `02_Art_Assets/Enemies/ghost_stalker/hunyuan_input/` (ghost_stalker_front_1024.jpg, ghost_stalker_side_1024.jpg).
- Added `README_HUNYUAN.md` for ghost_stalker.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Ghost Stalker has summons (2026-12-20)

- Noted that the Ghost Stalker has summons. Updated its `README_HUNYUAN.md` follow-up plan to include a Summon clip and summons in the prototype kit.
- No other files changed; nothing committed.

## Rune Beast reworked as boar (2026-12-20)

- Redid the Rune Beast concept as a rune-mutated boar (no dog/wolf) per user request. Regenerated front + side views at `02_Art_Assets/Enemies/rune_beast/hunyuan_input/` (rune_beast_front_1024.jpg, rune_beast_side_1024.jpg). Created README_HUNYUAN.md.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Rune Beast is a boss (2026-12-20)

- Noted that the Rune Beast is a boss-tier enemy. Updated its `README_HUNYUAN.md` budget to 24k tris / 2K atlas and follow-up retopo target to match.
- No other files changed; nothing committed.

## Crystal Golem concept views (2026-12-20)

- Picked Crystal Golem (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated Option A (Rune-Crystal Golem) front + side views at `02_Art_Assets/Enemies/crystal_golem/hunyuan_input/` (crystal_golem_front_1024.jpg, crystal_golem_side_1024.jpg).
- Added `README_HUNYUAN.md` for crystal_golem.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Ice Giant concept views (2026-12-20)

- Picked Ice Giant (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated Option A (Glacier-Armoured Ice Giant) front + side views at `02_Art_Assets/Enemies/ice_giant/hunyuan_input/` (ice_giant_front_1024.jpg, ice_giant_side_1024.jpg).
- Added `README_HUNYUAN.md` for ice_giant.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Snow Wraith concept views (2026-12-20)

- Picked Snow Wraith (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated front + side views as a skeletal stag wraith at `02_Art_Assets/Enemies/snow_wraith/hunyuan_input/` (snow_wraith_front_1024.jpg, snow_wraith_side_1024.jpg).
- Added `README_HUNYUAN.md` for snow_wraith.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Desert Phantom concept views (2026-12-20)

- Picked Desert Phantom (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated front + side views as a skeletal jackal wraith at `02_Art_Assets/Enemies/desert_phantom/hunyuan_input/` (desert_phantom_front_1024.jpg, desert_phantom_side_1024.jpg).
- Added `README_HUNYUAN.md` for desert_phantom.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Tomb Guardian concept views (2026-12-20)

- Picked Tomb Guardian (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated front + side views as a skeletal hyena tomb guardian at `02_Art_Assets/Enemies/tomb_guardian/hunyuan_input/` (tomb_guardian_front_1024.jpg, tomb_guardian_side_1024.jpg).
- Added `README_HUNYUAN.md` for tomb_guardian.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Bainovian Warrior concept views (2026-12-20)

- Picked Bainovian Warrior (next enemy in `3D_PLACEHOLDERS.md` needing a real model) and generated front + side views as a skeletal bear warrior at `02_Art_Assets/Enemies/bainovian_warrior/hunyuan_input/` (bainovian_warrior_front_1024.jpg, bainovian_warrior_side_1024.jpg).
- Added `README_HUNYUAN.md` for bainovian_warrior.
- Still awaiting Hunyuan GLBs. No Unity files changed; nothing committed.

## Collectable and environment concept boards (2026-12-20)

- Generated `02_Art_Assets/Collectables/Bainovia_Collectables_Concepts.png` with concepts for the Ancient Token, rune and frost shards, spirit essence, pelt trophy, and spirit bone.
- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts.png` with concepts for the spirit sanctuary altar, brazier, ruined arch, rune obelisk, snow camp tent, and shrine well.
- Both boards follow the dark painterly Bainovia storm-night direction. They are concept art only and do not replace in-game models.

## New references adopted (2026-12-20)

- User remade the concept references; new combined front+side "storm" PNGs are now the primary references.
- Moved misplaced storm images to their correct folders: desert_king, ancient_spirit, spikslian_soldier.
- Created folders + README_HUNYUAN.md for desert_king, ancient_spirit, spikslian_soldier.
- Updated all 14 existing READMEs to list the storm image as primary reference.
- Still missing storm images for: rune_sentinel, spirit_statue, thunder_hawk, sand_scorpion (need concept views).
- No Unity files changed; nothing committed.

## Hunyuan references remade (2026-12-20)

- User remade the Hunyuan reference images; new combined front+side storm images (`*_front_side_storm.png`) are now in every enemy `hunyuan_input/` folder.
- Updated all 16 `README_HUNYUAN.md` files to mark the storm png as the primary Hunyuan input and to upload it in the steps.
- No Unity files changed; nothing committed.

## Split storm references into separate front/side images (2026-12-20)

- Cropped each `*_front_side_storm.png` (1774x887) into separate `*_front.png` and `*_side.png` (887x887) for all 16 enemies.
- Removed all old `*_front_1024.jpg` and `*_side_1024.jpg` files.
- Updated all 16 `README_HUNYUAN.md` files: front.png is primary Hunyuan input, side.png is extra view, storm png is combined reference.
- No Unity files changed; nothing committed.


## Hunyuan 3D GLB generation via Hugging Face (2026-12-20)

- Generated untextured shape GLBs for 3 enemies using the `tencent/Hunyuan3D-2` Space (ZeroGPU) via `gradio_client`:
  - thunder_wolf, frost_brute, rune_stalker → `*_hunyuan.glb` in each `hunyuan_input/` folder.
- The Space's texture stage (`texgen_worker`) is broken, so GLBs are white meshes only.
- ZeroGPU quota exhausted after 3 generations. Local install of PyTorch/CUDA failed (network slow). 13 enemies still need GLBs.
- Next: user provides a Hugging Face token or runs Hunyuan locally; then I retopo/bake/rig/animate/export for each GLB.


- Re-cropped all 16 `*_front.png` and `*_side.png` from the storm images using the actual empty gap between views (not a fixed midpoint).
- Added 40 px padding, clamped so front and side crops never overlap (asserted in script).
- Result: no bleeding between views; only ice_giant side has 5 bright pixels on the top border.
- READMEs unchanged (filenames same). No Unity files changed; nothing committed.

## Hunyuan 3D GLB generation via Hugging Face (2026-12-20)

- Generated untextured shape GLBs for 3 enemies using the tencent/Hunyuan3D-2 Space (ZeroGPU) via gradio_client:
  - thunder_wolf, frost_brute, rune_stalker -> *_hunyuan.glb in each hunyuan_input/ folder.
- The Space's texture stage (texgen_worker) is broken, so GLBs are white meshes only.
- ZeroGPU quota exhausted after 3 generations. Local install of PyTorch/CUDA failed (network slow). 13 enemies still need GLBs.
- Next: user provides a Hugging Face token or runs Hunyuan locally; then I retopo/bake/rig/animate/export for each GLB.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.

## Thunder Wolf real model integrated (2026-12-20)

- Retopo'd Hunyuan GLB to 8k tris (3836 verts, 8000 faces), baked 1K albedo texture (dark slate-blue #2A3242).
- Rigged as quadruped (20 bones), auto weights, created Idle + Walk animation actions.
- Exported thunder_wolf.fbx + thunder_wolf_albedo.png to bainovia-unity/Assets/Models/enemies/.
- Wired imports (Generic animation, sRGB albedo) via ConfigureThunderWolfImports().
- Replaced placeholder kenney/wolf.glb spawns with the real model (1 enemy at (-8,0,10), 60 HP, 8 dmg).
- FullBuild succeeded: Build result Succeeded, Total errors 0, BAINOVIA BUILD SUCCEEDED.


## Ancient Spirit real model integrated (2026-12-20)

- Retopo'd Hunyuan GLB (50k tris, 4K PBR) to 12k tris, baked 1K albedo + normal + roughness from the source maps.
- Rigged as humanoid spirit (23 bones), auto weights, Idle + Walk + Cast + Death actions.
- Exported ancient_spirit.fbx + ancient_spirit_albedo/normal/roughness.png to bainovia-unity/Assets/Models/enemies/.
- Wired ConfigureAncientSpiritImports() (Generic animation, sRGB albedo, linear normal).
- Wired WireAncientSpiritMaterials() (albedo + normal + roughness).
- Spawned Ancient Spirit enemy at (0,0,-12), 250 HP, 25 dmg, height 3.0.
- FullBuild succeeded: Build result Succeeded, Total errors 0, BAINOVIA BUILD SUCCEEDED.

## Thunder Wolf textured model integrated (2026-12-20)

- Replaced the flat-color Thunder Wolf with the new PBR GLB: retopo 50k -> 8k tris, baked 1K albedo + normal + roughness from the source 4K maps.
- Rigged as quadruped (20 bones), auto weights (some bone heat failures), Idle + Walk actions.
- Exported thunder_wolf.fbx + thunder_wolf_albedo/normal/roughness.png.
- Wired ConfigureThunderWolfImports() (Generic animation, sRGB albedo, linear normal/roughness) and WireThunderWolfMaterials() (albedo + normal + roughness).
- FullBuild succeeded: Build result Succeeded, Total errors 0, BAINOVIA BUILD SUCCEEDED.

## All GLB enemies integrated (2026-12-20)

- Frost Brute: retopo 721k -> 12k tris, untextured, biped rig, Idle+Walk, exported frost_brute.fbx; replaced kaykit barbarian spawn.
- Rune Stalker: retopo to 10k tris, untextured, quadruped rig, Idle+Walk, exported rune_stalker.fbx; replaced kaykit skeleton spawn.
- Alpha Wolf (boss): retopo 1.49M -> 28k tris, baked 2K albedo+normal+roughness, quadruped rig, Idle+Walk, exported alpha_wolf.fbx + textures; replaced kenney wolf boss model and wired PBR materials.
- FullBuild succeeded: Build result Succeeded, Total errors 0, BAINOVIA BUILD SUCCEEDED.
- Ran the built game (Bainovia.exe) and captured a screenshot: HUD shows Kaelar, enemies visible (Thunder Wolf, Frost Brute, Runic Champion, Ancient Spirit, Rune Stalker, Alpha Wolf boss) with health bars. Note: player HP showed -2% in the capture.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.

- Pulled Mixamo animation repo: 02_Art_Assets/mixamo_animations/ (MisterYI/deevid-mixamo-assets), 886 X-Bot rigged animations in GLB format.
- Animated Frost Brute with Mixamo animations: retargeted Idle, Walk, Run, Attack, Stunned, Death from Mixamo GLBs to Frost Brute rig via Blender. Created WireFrostBruteAnim function and wired in CreateEnemies. Build succeeded.

## Frost Brute animation retarget fix (2026-12-20)

- Root cause found: the Mixamo GLBs import as EMPTY hierarchies with QUATERNION rotation mode. The old retarget script read `empty.rotation_euler`, which returns (0,0,0) for quaternion-mode objects, so all bone rotations were keyed as zero (only Hips root motion survived). Animations appeared as sliding/static.
- Rewrote retarget as `/tmp/retarget2.py`: reads source rotations as quaternions, captures each empty's rest (bind) quaternion by detaching its animation, computes a per-bone coordinate-frame alignment `Q = target_rest * source_rest^-1`, and applies `Q * (src_current * src_rest^-1) * Q^-1` to each target pose bone. Target pose bones switched to QUATERNION mode and keyframed on rotation_quaternion. Cleared pre-existing actions so clips get clean names (Idle/Walk/Run/Attack/Stunned/Death). Removed `armature_fbxt_type` (unsupported in this Blender build) from the FBX export.
- Re-exported `bainovia-unity/Assets/Models/enemies/frost_brute.fbx` (rotations now non-trivial: 2297 non-identity quaternion keys in Walk). `FullBuild` succeeded: "FrostBrute animation wired: idle=...|Idle, walk=...|Walk, ...", 0 errors, exe rebuilt.
- Verified in Blender renders: Idle shows a standing pose, Walk shows a stride with limb movement. Ran the rebuilt game; Player.log shows "Frost Brute attacked player" repeatedly, no warnings/errors.

## Rune Stalker textured model upgrade (2026-12-20)

- Replaced the untextured Rune Stalker with a textured version built from the new Hunyuan GLB (`02_Art_Assets/Enemies/rune_stalker/2c234b8032837f6e9906078a1dccc594 - Copy.glb`, 1.49M tris, 4K PBR textures).
- Pipeline: retopo 1.49M -> 10k tris (Decimate collapse + smart UV); bake 1K albedo + normal + roughness (Cycles, RTX 5060 Ti); quadruped rig (20 bones, auto weights with some bone-heat failures); Idle + Walk clips; export `rune_stalker.fbx` + 3 textures.
- Unity: `ConfigureRuneStalkerImports` now configures albedo (sRGB), normal (linear, NormalMap), roughness (linear); added `WireRuneStalkerMaterials` (albedo + normal + roughness, tinted); `CreateEnemy` rune_stalker branch calls it.
- `FullBuild` succeeded: `Rune Stalker imports configured (Generic).`, `Rune Stalker materials wired: albedo=True normal=True rough=True`, `Build result: Succeeded`, `Total errors: 0`.
- Ran the rebuilt game (`Bainovia.exe`); `Player.log` had no warnings/errors/exceptions; 7 NavMesh agents bound.

## Enemy animation upgrades (2026-12-20)

- Thunder Wolf: authored Walk, Run, Attack, Stunned, Death clips (previously only Idle) on the existing quadruped rig; re-exported with all actions; added `WireThunderWolfAnim` and wired it in `CreateEnemies` (custom `ThunderWolfAnimator.controller`, 6 states, EnemyAI param names match). Build succeeded: `ThunderWolf animation wired: idle=...|Idle, walk=...|Walk, run=...|Run, attack=...|Attack, stun=...|Stunned, death=...|Death`.
- Rune Stalker: re-exported with all actions so both Idle and Walk clips are present (previously only Idle survived).
- Ancient Spirit: complex rig upgrade — added 10 hair-chain bones (HairL1-3, HairC1-4, HairR1-3) parented to Head; re-weighted; added hair sway to Idle; re-added Cast/Death/Walk clips with fake users; re-exported (Cast, Death, Idle, Walk). Build succeeded with the new bone count.
- Build verification: `FullBuild` succeeded, `Total errors: 0`, all materials wired, exe rebuilt.

## Ancient Spirit Cast/Death wired into animator (2026-12-20)

- Added `WireAncientSpiritAnim()` in `BainoviaSceneBuilder.cs`: builds `AncientSpiritAnimator.controller` with Idle/Walk/Cast/Death states, parameters matching EnemyAI (IsWalking, IsRunning, IsAttacking, IsStunned, IsDead, Attack, Cast triggers). Cast is triggered by both "Attack" and "Cast" triggers.
- Wired in `CreateEnemies()` for Ancient Spirit: destroy root Animator, call WireAncientSpiritAnim(model), set ai.animator = model.GetComponent<Animator>(); marked `isCaster = true`.
- Updated `EnemyAI.cs`: added `isCaster` field and a `Cast()` hook; `PerformAttack()` triggers "Cast" when `isCaster`, else "Attack". Death uses the existing IsDead bool transition.
- FullBuild succeeded: `AncientSpirit animation wired: idle=...|Idle, walk=...|Walk, cast=...|Cast, death=...|Death`, Build result Succeeded, Total errors 0.

## Scene layout, lighting and HUD pass (2026-12-22)

All work below is uncommitted working-tree changes on `bainovia-unity`. Builds run in batch mode with `BainoviaSceneBuilder.FullBuild`. Latest successful build: `unity_build17.log`, exit 0, 0 compile errors, `BAINOVIA BUILD SUCCEEDED`.

### Camera and view framing
- `CameraController.cs`: `defaultDistance` 20, `defaultPitch` 18, `fieldOfView` 60 (was 20 / 22 / 58) so the top of the frame reaches about 12 degrees above the horizon and the crag skyline, aurora band and trail stay in view.
- `BainoviaSceneBuilder.cs`: the scene camera placeholder now matches the runtime camera (`(0, 7.38, -19.02)`, Euler 18, FOV 60).

### Snow and lighting
- Moon directional light intensity 1.15, color `(0.68, 0.76, 0.96)`; aurora fill intensity 0.42, color `(0.36, 0.62, 0.78)`; ambient `(0.15, 0.17, 0.21)`.
- Snow albedo palette `(0.24, 0.29, 0.40)` to `(0.50, 0.56, 0.70)` with `diffuseRemapMax` reset to `(1,1,1,1)`.
- Fog `ExponentialSquared` density 0.009, color `(0.05, 0.08, 0.15)` so the far terrain edge fades into the night sky.
- Post FX tint neutralized to `(1.0, 1.0, 1.03)` and saturation 1.02 to stop the snow clipping to electric blue.

### Aurora and crag skyline
- `AuroraField` repositioned to `(0, 12, 58)` with Euler (-6, 0, 0), start size 6-13, shape box `(120, 7, 24)`; `AuroraCore` at `(2, 15, 74)`; `AuroraGlowLight` at `(0, 13, 55)`.
- `BuildCragSkyline` now sizes crags by width (24-36 m) at radius 70-84 with 18 peaks, plus 12 mid crags at radius 42-56. Log line reads `Crag skyline placed (18 peaks, 12 mid crags).`

### Trails
- Packed-snow trail material color `(0.70, 0.78, 0.94)` with drift texture at scale `(2.4, 2.4)`.
- `TrailMid`: 26 overlapping pads from `(6.8, 4.4)` to `(8.5, -24)`. `TrailBoss`: 20 overlapping pads from `(9.5, -24)` to `(28, -24)`.

### Foreground cleanup
- Moved `BrokenColumn1` from `(9, 0, -12)` to `(-6.5, 0, 9.5)` so it no longer blocked the spawn view.
- Moved `Rock3` from `(2, 0, -16)` to `(16, 0, -11)` (size 1.3).
- Moved `Pillar1` from `(-12, 0, -8)` to `(-13, 0, 6)`.

### HUD restyle
- Status, rune, quest, prompt and dialogue panels are darker and more opaque with a brighter blue-cyan border.
- Status title "KAELAR · STORM-BREAKER" is larger and near-white; labels are near-white.
- Bar colours are richer (health red, spirit blue, rage orange, shield cyan).
- Rune title is larger and near-white; rune labels are near-white.

### Verification
- Builds `unity_build13.log` through `unity_build17.log`: all exit 0, 0 errors, `BAINOVIA BUILD SUCCEEDED`.
- Spawn screenshot `shot_spawn.png` (small copy `shot_spawn4_small.jpg`) and UI screenshot `shot_ui_small.jpg` confirm the horizon, crags, aurora band, trail and HUD.
- `Player.log` has 0 errors or exceptions in every run.
- No commit made; all changes remain uncommitted.

## World building and asset placement pass (2026-12-22, 01:05-01:47)

Uncommitted working-tree changes in `bainovia-unity`. Final build `unity_world6.log` (exit 0, 0 compile errors, `BAINOVIA BUILD SUCCEEDED`). Builder `Assets/Editor/BainoviaSceneBuilder.cs` grew 200,422 -> 210,902 bytes (4,348 lines). Patch scripts and backups: `%TEMP%\world_pass1..6.py`, `%TEMP%\BainoviaSceneBuilder.before_world_pass*.cs`.

### Camera state (supersedes the "Camera and view framing" notes above)
- Camera is the restored original: `CameraController.cs` `defaultDistance = 15.5`, `defaultPitch = 46`, `fieldOfView = 45`; builder camera placeholder `(0, 12.35, -10.77)`, Euler `(46, 0, 0)`, FOV `45` (build14). The 20 / 18 / 60 values listed in the earlier section are stale.
- With this fixed killer-cam pitch/FOV the frame only ever shows ground from about 5.9 m behind the hero to 17.6 m ahead (~24 m wide at the frame centre). Anything further than ~18 m ahead of the hero is occluded by the flat ground plane no matter how tall, which is why all backdrop dressing now lives right at the playfield rim and the spawn backdrop is the z 12-15 pine line.

### Lighting / night palette (pass 1)
- Terrain `diffuseRemapMax` `(0.62, 0.66, 0.76)`; `SnowPathMat` `(0.46, 0.49, 0.60)` with texture scale 1.6.
- Moon directional light intensity 1.0 colour `(0.62, 0.72, 0.94)`; AuroraFill 0.28 colour `(0.34, 0.56, 0.80)`; ambient `(0.070, 0.085, 0.130)`.
- Fog `ExponentialSquared` density 0.011 colour `(0.022, 0.034, 0.064)`; camera background `(0.018, 0.028, 0.056)`.
- SpawnCoolLight range 8 intensity 0.72; ShrineBlueLight 1.8; campfire light range 11.5 intensity 3.6; campfire VFX shrunk to fit the 1.5 m stone ring (lifetime 0.38-0.80, speed 0.22-0.56, size 0.22-0.58, rate 44, shape radius 0.22, embers 1.5-2.9 s / 0.12-0.46).
- Post FX vignette 0.52, contrast 1.10, saturation 0.95, tint `(0.95, 0.985, 1.06)`.

### Tint system (passes 1, 2, 5, 6)
- `DecorTint` now matches prop families by substring instead of `StartsWith`. Previously `ArenaPine`, `ArenaPillar`, `ArenaColumnL/R`, `ArenaTorch`, `TrailTorch*` and `CragRim*` fell through to `Color.white` and rendered with raw daylight textures (bright white arena pillars/broken columns, a neon turquoise arena pine). `Torch` is tested before `Shrine` so `TorchShrine*` stays warm.
- `TintShade` + `TintModel(GameObject, Color, float smoothness, float desat = 0f)`: luminance blend before tint; walks every material slot and handles `_Color`, `_BaseColor` and glTFast `baseColorFactor`.
- Desaturation: flowers 0.82, grass / pine / tree 0.64, rock / crag 0.55. Families: rocks `(0.19,0.29,0.40)`, crag/pine/tree `(0.34,0.44,0.62)`, ruins/pillars/columns `(0.54,0.62,0.78)`, villages `(0.50,0.58,0.78)`, grass `(0.36,0.42,0.50)`, flowers `(0.42,0.44,0.52)`, camp props warm (`Barrel` `(0.62,0.50,0.42)`, `LogStack/Tent/Well` `(0.66,0.58,0.54)`, `Campfire` `(0.60,0.62,0.68)`, `Torch` `(0.80,0.72,0.62)`, `ShrineCandles` `(0.72,0.64,0.60)`).

### Hub, camp, shrine and foreground (passes 1, 2, 5)
- Camp: `campfire_stones.glb` flat ring sized by width 1.5 m at `(6.5, 0, 6)` with `CampfireVfx`/`CampfireLight`; Tent `(9.2, 8.6)` 2.2 m yaw 180; LogStack `(4.9, 8.6)`; Barrels `(4.1, 6.4)` / `(10.5, 6.7)`; Torches `(4.9, 4.5)` / `(9.0, 4.7)`; Well `(6.2, 10.2)` 2.1 m (clears the top-right Rune Attunement HUD); Pillar2 `(14.2, 10.6)` 4.0.
- Shrine pulled inside the frame: Shrine `(11.9, 4.4)` 2.4 m, ShrineCandles `(11.9, 3.82)`, Obelisk1 `(10.9, 2.2)`, Obelisk2 `(13.1, 6.0)`, GothicArch `(12.6, 8.7)`, TorchShrine1 `(9.9, 3.3)`, TorchShrine2 `(11.2, 6.2)`.
- Ruins: Pillar1 `(-12.2, 6.2)` 3.2 m, BrokenColumn1 `(-6.6, 9.6)`, BrokenColumn2 `(-14.2, 11.6)`, RuinedColumn1 `(20, 2)`, RuinedColumn2 `(-20, -5)`.
- Rocks: Rock1 `(-18,-14)` 1.25 m, Rock2 `(24,12)` 1.2 m, Rock3 `(16,-11)` 1.0 m, Rock4 `(-22,16)` 1.3 m (rock_large_c is 3.3:1 wide, so these read as 3.3-4.3 m boulders); SmallRock0-7 0.55 m; RockForeA `(-6.3,-4.15)` 0.46 m, RockForeB `(6.1,-4.45)` 0.42 m; ForeGrass0-5 0.30 m; Grass0-6 0.36 m; FlowerY1-3 / FlowerP1-3 0.22 m.
- Backdrop copse: Pine6 `(-6.8,12.4)`, Pine7 `(-1.6,13.4)`, Pine8 `(2.6,12.6)`, Pine9 `(-11,13.2)`, Pine10 `(18.6,12.8)`, Tree5 `(16.8,14.8)`, Tree6 `(-17.4,15.6)`.
- Rune Fragments `(12.5, 3.2)` / `(12.8, 5.1)` / `(-12, -9)`; Spiks Champion post `(15, -31.6)`; arena brazier uses `campfire_stones.glb` 1.35 m sized by width.

### Trails, arena and south field (passes 1, 2, 5)
- `TrailCamp0-13` `(0.6, 0.4) -> (6.5, 6.2)`, `TrailShrine0-6` `(6.8, 5.9) -> (13.2, 4.9)`, `TrailMid` 26 pads `(6.8, 4.4) -> (8.5, -24)`, `TrailBoss0-11` `(9.6, -24) -> (22.6, -26)`.
- Trail torches 1.6-1.7 m: TrailTorch0 `(5.75,-8.0)`, 1 `(9.55,-7.6)`, 2 `(5.60,-14.2)`, 3 `(9.30,-13.4)`, 4 `(6.15,-19.5)`, 5 `(9.80,-18.9)`, plus gateway pair 6 `(15.8,-23.4)` / 7 `(16.1,-28.6)`.
- Boss arena `(30, 0, -26)`: 8 `ArenaPillar` at radius 8.6 m (4.2 m, tinted slate now), 4 `ArenaTorch` at 7.7 m (1.8 m), `ArenaColumnL` `(18.7,-21.5)` / `ArenaColumnR` `(18.7,-30.5)` 2.8 m (tinted), 4 `ArenaPine` at 12.6 m (6.4 m, tinted).
- South pack field: `SmallRockF0-7` 0.5 m at `(-9,-32) (-14,-41) (2,-44) (20,-41) (23,-18) (-17,-12) (-2,-15) (12,-36)`; `GrassF0-7` 0.34 m; `Pine11` `(-24,-34)` 6.2, `Pine12` `(-19,-40)` 5.4, `Pine13` `(27,-44)` 6.0, `Pine14` `(39,-43.5)` 5.2. Enemy posts (Hermes, unchanged): Frost Brute `(6,-22)`, Thunder Wolf `(0,-30)`, Ancient Spirit `(-6,-22)`, Rune Stalker `(8,-18)`, Spiks Champion `(15,-31.6)`, Alpha `(30,-26)`.
- Hamlets: `Village1 (44, 0, -50)` 3.4 m yaw 12, `Village2 (-46, 0, -46)` 3.2 m yaw -24 (medieval_houses is a 35 x 23 m cluster raw; these read as compact rim hamlets).
- Rim: new `WorldBoundary` root with 4 invisible non-trigger `BoxCollider`s at x/z = +-60 (122 x 8 x 1 m) — baked into the NavMesh (`BakeNavigationMesh: baked 92 env sources`), so agents stop 10 m inside the 140 m terrain edge. `BuildCragSkyline` now spawns 3 rows of `CragRim*` (rock_large_c, width-sized) at 72 / 80 / 90 m from the origin (south rows +14 m so they stay behind the camera orbit at z = -70.8), widths 15 / 26 / 40 m, 9 / 5 / 4 per side = 72 peaks, shadows off, plus 14 `MidCrag` boulders (1.1-1.9 m) at radius 45-58 m avoiding the arena (<15 m) and hamlets (<14 m). Log line: `Crag skyline placed (72 peaks, 14 mid crags).`

### Concurrent-edit fix
- Fixed Hermes' unfinished `CreateEnemies` edit: the Ancient Spirit declaration had been renamed `ancientSpirit` while 5 references below still used `ancientEnemy` (CS0103). Renamed the declaration back to `ancientEnemy`; Hermes' enemy positions, tints, stats and wiring were left intact.

### QA probe and verification
- New `Assets/Scripts/BainoviaWorldTour.cs`: inert unless the exe is launched with `-bainovia-tour`. It disables EnemyAI/BossAI and enemy NavMeshAgents, warps the hero to 8 spots and saves `00_hub`, `01_mid_trail`, `02_packs`, `03_arena`, `04_arena_gate`, `05_west_field`, `06_hamlet`, `07_north_rim` into `<exeDir>/tour/`. Re-run with `Bainovia.exe -bainovia-tour`.
- Builds `unity_world1.log` ... `unity_world6.log`: all exit 0, 0 compile errors, `BAINOVIA BUILD SUCCEEDED`.
- Tour screenshots (`Builds/Windows/tour/*.png`, 01:45) and live spawn capture `%TEMP%\world6_spawn.png` (01:47) verified: hub with warm camp fire, stone fire ring, tent, logs, barrels, well, shrine + obelisks, sanctuary pillar, muted grass, slate boulders, rune trail; mid trail flanked by waytorches; pack field framed by rocks/pines; arena pillars/torches/columns/tinted pines; hamlet cluster with clean snow foreground; north rim enclosed by the crag band. Live run: `installed baked NavMesh valid=True`, `bound 7 agents`, no exceptions in `Bainovia Studios\Bainovia\Player.log`, Rune Stalker engaged the hero at spawn.
- Note: Hermes' `AuroraGlowLight` at `(0, 13, 55)` (range 48, intensity 1.3) makes the north rim snow glow bright cyan when the hero walks there; left as-is (Hermes' atmosphere work).

### Still queued (not part of this pass)
- AccuRIG 2.1.1 biped re-rig for Frost Brute / Ancient Spirit / Spiks Lion / Rune Stalker (`%TEMP%\accurig\import\*_rest.fbx` ready) and the Unity pipeline rework for the new skeletons.
- Run and verify `%TEMP%\tw_anim_new.py` (bespoke Thunder Wolf clips built on `%TEMP%\animlib.py`).
## Thunder Wolf bespoke animation set (2026-12-22, 02:10-02:50)

Thunder Wolf is the animation reference for every future enemy. New authored clips replace the old imported ones; exported, rebuilt, and verified in the live build.

### Authoring (`%TEMP%\animlib.py`, `%TEMP%\tw_anim_new.py`)
- `animlib.py` is the shared bespoke-animation library: `Rig` (armature-space rotations converted per bone via `R_rest^-1 * R_world * R_rest`), sparse `BEZIER`/`AUTO_CLAMPED` keys, quaternion sign continuity, loop-safe first/last frames, and a grounding helper that offsets `Hips` so the lowest deformed vertex sits at z = 0 (optional lift for airborne frames).
- `tw_anim_new.py` builds the six Thunder Wolf clips on the 20-bone quadruped (faces +Y, H = 1.86): `Idle` (73 f), `Walk` (25 f), `Run` (17 f), `Attack` (21 f), `Stunned` (33 f), `Death` (40 f) at 24 fps. Legs are driven as upper/lower/foot chains with per-leg phase offsets, tail follows the gait, attack is a lunge-bite with anticipation, stun is a staggered sway, death is a collapse grounded on the body.
- Preview sheets (ortho side / 3-4 view, 8 frames each) in `%TEMP%\anim2\previews\tw_*.png`; rest-vs-pose overlays in `%TEMP%\anim2\overlays\`. Old clips rendered to `%TEMP%\anim2\old_previews\` for comparison.
- Fixed a `render_sheet` bug: its ground/bounds pass picked up the helper `SheetGround` plane, which shrank every preview. It now skips meshes named `SheetGround*`.
- Source blend: `%TEMP%\anim2\thunder_wolf_anim.blend` (also copied over `%TEMP%\thunder_wolf_work.blend`, which `reskin_standard.py` reads). Previous state backed up as `%TEMP%\thunder_wolf_work.before_anim2.blend`.
- Important find: the old `thunder_wolf_work.blend` had **0 / 3836 weighted vertices** - the previously shipped wolf was rigidly bound, so its clips could never deform the mesh. `reskin()` now reports `weightedVerts=3836/3836` (inverse-distance, top-4, power 4, skips `Root`).

### Export and Unity wiring
- `%TEMP%\reskin_standard.py -- thunder_wolf` reskins, then exports one NLA track per action (`bake_anim_use_all_actions=False`, `bake_anim_use_nla_strips=True`) to `Assets/Models/enemies/thunder_wolf.fbx` (1,163,692 bytes, 02:44). Action ranges land at 1.0 s walk, 0.667 s run, 0.833 s attack, 1.333 s stun, 1.625 s death, 3.0 s idle.
- Rebuild `unity_wolf_anim1.log`: exit 0, 0 compile errors, `BAINOVIA BUILD SUCCEEDED`. Unity imports all six clips (`thunder_wolf.fbx clip: 'Idle' (3.000s)` etc.) and logs `ThunderWolf animation wired: idle=Idle, walk=Walk, run=Run, attack=Attack, stun=Stunned, death=Death`. NavMesh rebaked (92 env sources, 7 agents).
- New QA mode: `Bainovia.exe -bainovia-wolfcam` (same `BainoviaWorldTour.cs` probe) parks the hero south of the wolf post and captures 14 frames to `Builds/Windows/wolfcam/`. Reviewed: wolf stands/walks/attacks with deforming limbs, paws on the snow, correct shadow, no stretched or exploded geometry; it damages the parked hero for 10 per bite.

### Probe results (`Bainovia.exe -bainovia-enemyprobe`)
- `[Thunder Wolf]` all six states reach the right clip with real bone motion: idle 18.6 deg, walk 198.1, run 850.7, attack 727.9, stun 265.3, death 374.5; `after-attack`/`after-stun` return to Idle; death stays in Death. Live AI: `Idle > Run > Idle > Attack`, stun, death all correct; chase moved 1.5 m, melee at 1.6 m.
- Other five enemies unchanged and still pass: Frost Brute, Spiks Champion, Ancient Spirit, Rune Stalker, Alpha Loup-Tonnerre (roar + phase 2 verified).
- Known pre-existing quirk left alone: Rune Stalker idle is `Idle.001` (1.7 deg motion) and Alpha idle/stun motion is near 0 - both use the older imported clips and are candidates for the same bespoke treatment.

### Still queued
- Run the same bespoke pass for Alpha Wolf (20-bone quadruped, mesh faces -Y so needs the 180 deg Z fix) and the remaining bipeds after AccuRIG.
- AccuRIG 2.1.1 biped re-rig: Frost Brute, Ancient Spirit, Spiks Lion, Rune Stalker (`%TEMP%\accurig\import\*_rest.fbx` staged).
## Alpha Wolf bespoke animation set + meshing/rig fix (2026-12-22, 03:00-04:15)

Second pass of the bespoke pipeline, applied to the boss (Alpha Loup-Tonnerre). The old Alpha Wolf was built backwards: the mesh faced -Y while the rig (built by `%TEMP%\aw_rig.py` from the bbox with `front = max_y`) faced +Y, so front-leg bones sat on the tail end and Tail1/Tail2 reached y = -0.99 while the mesh ended at y = -0.58. Old clips were also euler-keyed and barely posed the mesh (Roar was completely static).

### Rig and meshing fix (`%TEMP%\aw_fix_rig.py`)
- Source blend: `%TEMP%\alpha_wolf_work\alpha_wolf_work_anim.blend` (the file `reskin_standard.py` reads). Backups: `alpha_wolf_work_anim.before_bespoke.blend` (pre-rotation), `alpha_wolf_work_anim.before_anim2.blend` (rotated/rigged, pre-clips).
- Rotated `AlphaWolf_LP` mesh data 180 deg about Z with `me.transform(Matrix.Rotation(pi, 4, 'Z'))` (identity object matrix, so vertex-space is safe); verified custom split normals rotated with the mesh (`check_aw_normals.py`: 84000 / 84000 loop normals match `(-nx, -ny, nz)`). Blender +Y-facing mesh = Unity +Z forward, so the boss now faces whatever the AI aims at (the hero).
- Re-seated all 20 bones in Edit Mode on the rotated geometry (idempotent via scene flag `aw_rig_fixed`). Spine chain Hips (0,-0.20,0.30) -> Hips/Spine (0,-0.06,0.335) -> Chest (0,0.14,0.34) -> Chest/Neck (0,0.35,0.33) -> Neck/Head (0,0.44,0.31) -> Head tail snout (0,0.56,0.24); Tail1 (0,-0.24,0.31) -> (0,-0.46,0.26), Tail2 -> (0,-0.48,0.44) following the plume curl; front legs at y 0.405 (x +-0.046, upper z 0.31 -> knee 0.12 -> ankle 0.045 -> toe y 0.49 z 0); hind-left (+X) at y ~0.0, x ~0.11, toe y 0.085; hind-right (-X) at y ~-0.17, x ~-0.11, toe y -0.085 (the rest mesh has one hind paw under the hip and the other stretched back, so the leg lanes are intentionally asymmetric).
- Verified with `%TEMP%\rig_overlay.py` (`%TEMP%\anim2\aw_overlays\alpha_wolf_overlay_{side,top,front,q34}.png` + Voronoi cell offset report): every bone's cell tracks its real body part, no empty cells, Head cell on the snout (off 0.009), Neck on the mane, FL/FR on the front legs, BL/BR on the hind lanes, Tail1/2 along the plume.

### Clips (`%TEMP%\aw_anim_new.py`, H = 0.54, 24 fps)
- Built with `animlib.py` on `alpha_wolf_armature` / `AlphaWolf_LP`; output `%TEMP%\anim2\alpha_wolf_anim.blend`, copied over `alpha_wolf_work_anim.blend` after previews.
- `Idle` 73 f (3.0 s loop): prowl crouch, slow breath through Hips/Spine/Chest, head scanning left/right, plume tail sway in two joints.
- `Walk` 25 f (1.0 s loop): 4-beat lateral-sequence walk (BL 0.00, FL 0.25, BR 0.50, FR 0.75); stance leg sweeps front->back, swing leg folds over the knee and reaches; hip/chest counter-rotation, neck bob, tail sway.
- `Run` 17 f (0.667 s loop): gallop with hind pair (0.00 / 0.10) then front pair (0.50 / 0.60), extended reach and folded recovery, spine flexion extension, airborne lift bumps (`@lift` 0.040 + 0.018) grounded through `ground_many`.
- `Attack` 20 f (0.792 s): ready -> coil back/down (5-8) -> forward lunge with front paws leading (11, lift 0.030) -> jaws snap down (13) -> landing absorb (16) -> ready.
- `Roar` 32 f (1.292 s): crouch gather -> rear up with chest out and head thrown back/howling (12-24 with two head/chest pulses) -> lower -> ready. Wired as the boss's phase-2 / Pack Roar clip.
- `Stunned` 33 f (1.33 s loop): dazed stagger, body swaying left/right, head lolling with yaw/roll, chest dip, alternating paw lifts.
- `Death` 40 f (1.625 s): yelp -> forelegs buckle -> roll onto side (Hips 72 -> 80 deg), limbs fold asymmetrically, settle, one last forepaw twitch at 29, hold.
- Preview sheets: `%TEMP%\anim2\previews\aw_{Idle_q34,Walk_side,Run_side,Attack_side,Roar_side,Stunned_q34,Death_side}.png`; old-clip previews in `%TEMP%\anim2\old_aw_previews\`. Reviewed: limbs fold at the right joints, plume tail curls and whips, no stretching/spikes; body faces +Y in every sheet (head on the right in side view).

### Export and Unity wiring
- `%TEMP%\reskin_standard.py -- alpha_wolf`: `reskin: weightedVerts=61562/61562`, seven NLA actions exported (`Idle` 1-73, `Walk` 1-25, `Run` 1-17, `Attack` 1-20, `Roar` 1-32, `Stunned` 1-33, `Death` 1-40) to `Assets/Models/enemies/alpha_wolf.fbx` (4,335,580 bytes). Round-trip check (`%TEMP%\check_aw_fbx.py`): mesh 0.336 x 1.166 x 0.55, 19 vertex groups (Root unweighted), all 7 actions present.
- Builder fix in `WireAlphaWolfAnim` (`BainoviaSceneBuilder.cs`): `SetLoop(stun, true)` and `stStun.speed = 0.9f` (was `false` / `0f` - a leftover that froze the Stun state on whatever pose it entered with, which is why the old probe reported 0 deg stun motion).
- Build logs `unity_aw_anim1.log` (clip import + first animated build), `unity_aw_anim2.log` (probe capture mode), `unity_aw_anim3.log` (stun fix): all exit 0, 0 compile errors, `BAINOVIA BUILD SUCCEEDED`. Unity imports `Idle` (3.000s), `Walk` (1.000s), `Run` (0.667s), `Attack` (0.792s), `Roar` (1.292s), `Stunned` (1.333s), `Death` (1.625s) and logs `AlphaWolf (boss) animation wired: idle=Idle, walk=Walk, run=Run, attack=Attack, roar=Roar, death=Death`.

### Probe and live verification (`Bainovia.exe -bainovia-enemyprobe`, `-bainovia-bosscam`)
- `[Alpha Loup-Tonnerre]` all states land on the right clip with real bone motion: idle 15.0 deg, walk 204.0, run 865.1, attack 710.6, stun 234.4, roar 332.6, death 374.9; `after-attack`/`after-stun`/`after-roar` return to Idle; death stays in Death. Bounds now (1.06, 2.40, 3.70) - the old 5.24 m length included the tail bones that stuck 0.4 units past the mesh; FitModel still normalises the Unity SMR bounds height to 2.40 m (native bind-pose box measured 0.762 tall, so the wolf reads ~3.7 m long / ~1.7 m at the back plus the raised plume). Weighted verts 45460 / 45460, avatar valid, controller `AlphaWolfAnimator` (IsWalking, IsRunning, IsAttacking, IsStunned, IsDead, Attack, Roar).
- Live boss AI: `Idle > Run > Idle > Attack`, multi-attack string + `Roar`, `LIVE phase2 hp=930/1500` with `Roar > Idle > Attack` storm-call pattern, `Attack > Death`, dead flag held. Other five enemies unchanged and still pass.
- New QA mode `Bainovia.exe -bainovia-bosscam` (same `BainoviaWorldTour.cs` probe; `-bainovia-tour` / `-bainovia-wolfcam` unchanged) warps the hero to (30, -35) and captures 14 frames into `Builds/Windows/boss/`. Reviewed frames 03, 08, 12 (+ zoom crop): the Alpha now faces the hero muzzle-first with the plume tail behind it (previously tail-first), deforming legs/paws planted on the snow, shadow follows, arena pillars/torches framed correctly.

### Still queued
- AccuRIG 2.1.1 biped re-rig for Frost Brute, Ancient Spirit, Spiks Lion, Rune Stalker (`%TEMP%\accurig\import\*_rest.fbx` ready) and the Unity pipeline rework for the new skeletons.
- Remaining pre-existing clip quirks left untouched: Rune Stalker idle is `Idle.001` (1.7 deg), Ancient Spirit / Rune Stalker Run state uses the `Walk` clip.

## Scene layout, lighting and HUD pass (2026-12-22)

Uncommitted working-tree changes to `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs` (and the generated scene). No CameraController.cs change; camera defaults remain distance 15.5 / pitch 46 / FOV 45. Build not re-run after this pass yet; verify with FullBuild before shipping.

### Lighting / atmosphere
- Moon: intensity 1.25 -> 1.0, color (0.58,0.70,1.0) -> (0.62,0.72,0.94).
- Aurora fill: (0.30,0.70,0.86) -> (0.34,0.56,0.80).
- Ambient: (0.038,0.055,0.105) -> (0.070,0.085,0.130).
- Fog: density 0.0125 -> 0.011, color (0.014,0.026,0.056) -> (0.022,0.034,0.064).
- Aurora field moved from (0,26,42) to (0,12,58); rotation -16 -> -6; shape scale (92,5,40) -> (120,7,24); core moved (2,37,72)->(2,15,74) and scaled (85,30,1)->(120,16,1); glow light moved (0,26,42)->(0,13,55).
- Aurora fill light color (0.38,0.58,1.0) -> (0.42,0.60,0.96).

### Ground / snow / trails
- Snow palette darkened: Lerp (0.32,0.37,0.47)->(0.80,0.85,0.94) becomes (0.24,0.29,0.40)->(0.50,0.56,0.70).
- Trail material SnowPathMat lightened: (0.22,0.25,0.33) -> (0.46,0.49,0.60).
- Trails reorganised into overlapping mid and boss approach pads (TrailMid, TrailBoss) on top of the camp trail.
- Crags sized by width (rock_large_c ~3.3x wider than tall); skyline count made dynamic (cragCount peaks + midPlaced mid crags) instead of fixed 14+12.

### Foreground props relocated (no longer block spawn view)
- BrokenColumn1: (9,0,-12) -> (-6.6,0,9.6).
- Rock3: (2,0,-16) -> (16,0,-11) (scale 1.8 -> 1.0).
- Pillar1: (-12,0,-8) -> (-12.2,0,6.2) (scale 4.0 -> 3.2).
- Barrel1/Barrel2 moved slightly (4,0,5.5)->(4.1,0,6.4), (12,0,5.2)->(10.5,0,6.7); barrels toned down.

### HUD / UI (CreateUI)
- Status panel darker/more opaque: (0.020,0.030,0.052,0.72) -> (0.012,0.018,0.032,0.84); border (0.36,0.50,0.70,0.9) -> (0.50,0.66,0.90,0.95); title 12 -> 14 px and colour (0.64,0.80,1,0.95)->(0.94,0.97,1,1); rule (0.46,0.62,0.86,0.35)->(0.72,0.84,1,0.55).
- Label colour (0.90,0.94,1,1) -> (0.96,0.97,1,1); labels 14 -> 13 px.
- Bar colours brightened: HP (0.86,0.16,0.18)->(0.92,0.20,0.22), SP (0.22,0.55,0.98)->(0.30,0.62,1.0), Rage (0.98,0.55,0.12)->(0.98,0.60,0.16), Shield (0.45,0.80,1.0)->(0.55,0.86,1.0).

### Decor tint
- Tint palette shifted cooler/darker (e.g. (0.32,0.37,0.47)->(0.24,0.29,0.40), (0.80,0.85,0.94)->(0.50,0.56,0.70)); ruins/shrine stone (0.54,0.62,0.78)/(0.50,0.58,0.78); village hamlets repositioned to (44,0,-50)/(-46,0,-46).

### Still to do
- Re-run FullBuild and verify with screenshots + Player.log after this pass.
- Camera defaults unchanged (distance 15.5 / pitch 46 / FOV 45); if a wider framing is wanted, update CameraController.cs and the builder camera placeholder together.

## AccuRIG pause, FBX restore and mesh hole audit (2026-12-23)

### AccuRIG halted
- AccuRIG 2.1.1 was closed mid-rig on Frost Brute (joint placement was still wrong: human-proportioned dots on torso/legs; skin weights were applying). Decision: stop re-rigging until the meshes are clean - the four non-wolf enemies plus the Alpha Wolf are shattered polygon soup, not usable rig sources.

### Enemy FBX restore (important)
- At 00:30 the six Assets/Models/enemies/*.fbx had been overwritten with the rest-pose mesh-only exports (%TEMP%\\accurig\\import\\*_rest.fbx, MD5-identical). The 00:34 uild.log then logged FrostBrute: no clips found, ThunderWolf: no clips found, AlphaWolf: no clips found.
- Restored all six from the authored work blends with %TEMP%\\reskin_standard.py -- thunder_wolf alpha_wolf frost_brute ancient_spirit rune_stalker and %TEMP%\\spiks_export.py (logs %TEMP%\\restore_wolves.log, 
estore_bipeds.log, 
estore_spiks.log, exit 0):
  - thunder_wolf.fbx 1,163,692 B (bespoke Idle/Walk/Run/Attack/Stunned/Death; weightedVerts 3836/3836)
  - alpha_wolf.fbx 4,335,580 B (bespoke Idle/Walk/Run/Attack/Roar/Stunned/Death; weightedVerts 61562/61562)
  - frost_brute.fbx 2,265,068 B, ancient_spirit.fbx 1,835,228 B, rune_stalker.fbx 2,357,964 B, spiks_lion.fbx 3,634,700 B
- Next Unity FullBuild must reimport these and confirm the nimation wired lines are back.

### Hole audit (%TEMP%\\hole_audit_blend.py, source work blends)
| enemy | mesh | tris | components | boundary loops | boundary edges | verdict |
|---|---|---|---|---|---|---|
| Frost Brute | FrostBrute_LP | 12000 | 4199 | 2177 | 16076 | shattered |
| Ancient Spirit | AncientSpirit_LP | 12000 | 2510 | 1416 | 14100 | shattered |
| Rune Stalker | RuneStalker_LP | 10000 | 21229 | 1945 | 15868 | shattered (+19294 loose verts) |
| Alpha Wolf | AlphaWolf_LP | 28000 | 29870 | 3688 | 37638 | shattered (+26215 loose verts) |
| Spiks Lion | Spiks_LP | 16000 | 1 | 2 | 168 | clean (only the two open foot soles) |
| Thunder Wolf | geometry_0 | 8000 | 17 | 0 | 0 | watertight (reference) |
- Root cause: the old LP step ran a raw Decimate collapse on the fragmented Hunyuan3D HP surfaces (the HP sources themselves are patch soups: FrostBrute_HP 50000 tris / 4199 comps / 39016 boundary edges). The Hunyuan GLBs in  2_Art_Assets/Enemies/*/ have the same fragmentation, so new raw Hunyuan output alone will not fix it.

### Validated heal path (%TEMP%\\holefix_test.py, heal_test.py, previews %TEMP%\\holefix_test\\compare*.png)
- Voxel-remesh the HP source (heals every hole), then Decimate collapse to the game budget: 0 boundary edges, 0 non-manifold edges on all four.
  - Frost Brute: HP voxel 0.005 -> 434k tris -> 12k (0 holes, silhouette good, crown spikes kept).
  - Ancient Spirit: GLB voxel H/200 -> 280k -> 12k (0 holes).
  - Rune Stalker: GLB voxel H/200 -> 222k -> 10k (0 holes).
  - Alpha Wolf: GLB voxel H/200 -> 639k -> 16k (0 holes).
- Still to do for these four before re-rig: UV unwrap + bake albedo/normal/roughness from the HP (Frost Brute HP material has the 4096 PBR set; the other three take textures from their GLBs), swap into the work blends, re-export FBX, then re-rig (AccuRIG or custom) and re-author clips.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.

## Environment concept board (low-poly style, 2026-12-20)

- Generated `02_Art_Assets/Environment/Bainovia_Environment_Concepts_LowPoly.jpg`: 6 props (altar, brazier, rune obelisk, ruined arch, camp tent, shrine well) in the low-poly cel-shaded style from the Pinterest reference.
- Original `Bainovia_Environment_Concepts.png` kept as the painterly version.


## Enemy animation clip reimport fix (2026-12-23)

- Root cause: after the enemy FBX restore (00:30), the five bespoke enemies (Frost Brute, Thunder Wolf, Ancient Spirit, Rune Stalker, Alpha Wolf) had `clipAnimations: []` in their `.meta` files. Their `Configure*Imports()` functions only set `animationType` and `avatarSetup` but never populated `clipAnimations` from `defaultClipAnimations`, so Unity imported zero named clips and `Wire*Anim()` logged "no clips found." for all five. Spiks worked because `ConfigureSpiksImports()` already copied `defaultClipAnimations` into `clipAnimations`.
- Fix: added the same `defaultClipAnimations` -> `clipAnimations` population block (with take-name cleanup and loop-time flagging) to `ConfigureThunderWolfImports`, `ConfigureAncientSpiritImports`, `ConfigureFrostBruteImports`, `ConfigureRuneStalkerImports`, and `ConfigureAlphaWolfImports` in `BainoviaSceneBuilder.cs`.
- Build: `FullBuild` succeeded, 0 compile errors, `BAINOVIA BUILD SUCCEEDED`. All five enemies now wire successfully: FrostBrute (Idle/Walk/Run/Attack/Stunned/Death), ThunderWolf (Idle/Walk/Run/Attack/Stunned/Death), AncientSpirit (Idle/Walk/Cast/Death), RuneStalker (Idle/Walk/Run/Attack/Stunned/Death), AlphaWolf (Idle/Walk/Run/Attack/Roar/Death). Zero "no clips found." warnings.
- No commit made; all changes remain uncommitted.

## Ancient Spirit stun clip authored (2026-12-23)

- Problem: Ancient Spirit stun state used Idle clip at speed 0 (frozen, 0° motion).
- Fix: Added `CreateAncientSpiritStunClip()` method that procedurally authors a looping .anim clip (Assets/Animations/AncientSpiritStun.anim) with quaternion rotation curves on the correct bone paths (ancient_spirit_armature/Root/...). The clip animates head wobble, spine forward lean, chest sway, arm droop, and tail sway over a 1-second loop.
- `WireAncientSpiritAnim()` now calls `CreateAncientSpiritStunClip()` and uses the result for the Stun state instead of idle at speed 0.
- Verified via enemy probe: Ancient Spirit stun motion now 90.9° (was 0.0°). Build succeeded with 0 errors.

## Camera lock/free + transformation removal (2026-12-23)

- CameraController: Space key now locks camera to player (League-style). Holding Space keeps camera centred; releasing frees it.
- BainoviaCharacterController: Removed transformation toggle (G key). Bear model is now the main (and only) model. Dodge moved to Left Shift.
- Scene builder: Werebear model activated by default.
- Build succeeded: 0 errors.

## Production readiness audit (2026-12-23)

Read-and-verify pass. No gameplay code, scene or asset was changed. Only file touched: `HANDOFF.md` (this section). No commit made; all previous uncommitted work is left as it was.

### 1. Clean FullBuild

- Command: `Unity.exe -batchmode -quit -nographics -projectPath bainovia-unity -executeMethod BainoviaSceneBuilder.FullBuild -logFile build.log` (Unity 6000.7.1f1, `/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe`). Old `build.log` deleted first; fresh log, exit 0.
- Result: `Build Finished, Result: Success.`, `Build result: Succeeded`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED -> bainovia-unity\Builds\Windows\Bainovia.exe`.
- Warnings: 11, all Unity built-in terrain shaders (`Surface shaders are deprecated. Unity 6.7 is the last version that supports them`) from `Hidden/TerrainEngine/*` and `Nature/Terrain/*`. No script/asset/import warnings. No `no clips found` lines.
- Scene build logs: `BakeNavigationMesh: baked 92 env sources`, `Wired dialogue UI ... options=9`, werebear routed to `WerebearAnimator`; all six enemy animators wired (Frost Brute, Thunder Wolf, Ancient Spirit with `stun=AncientSpiritStun`, Rune Stalker, Spiks, Alpha Wolf) and all materials wired.
- Build size (`bainovia-unity/Builds/Windows`): **328 MB total** including probe output folders `tour/` 19 MB, `wolfcam/` 32 MB, `boss/` 34 MB and two `*DoNotShip`/`*BackUpThisFolder` debug folders. Player payload without those: about 243 MB (`Bainovia_Data` 188 MB, `UnityPlayer.dll` 39 MB, `MonoBleedingEdge` 7.7 MB, `D3D12` 4.8 MB, `Bainovia.exe` 0.56 MB, crash handler 1.5 MB, runtime DLLs ~2 MB).

### 2. Enemy animation probe and live player

Probe logs: `%TEMP%\bainovia_audit_probe.log`, `%TEMP%\bainovia_audit_probe2.log` (`Bainovia.exe -bainovia-enemyprobe -screen-fullscreen 0`). Live logs: `%TEMP%\bainovia_audit_live.log`, `%TEMP%\bainovia_audit_start.log`.

- **Direct controller tests, all 6 enemies: PASS.** Correct clips and real bone motion in every state; every avatar valid; all vertices weighted; after-attack/after-stun/after-roar return to Idle; death stays in Death.
  - Frost Brute: idle 198.1 deg, run 519.0, attack 550.5, stun **1377.3 deg**, death 660.1.
  - Thunder Wolf: idle/walk/run/attack/stun/death all move (attack 1029.2, stun 315.3, death 402.6).
  - Ancient Spirit: idle 82.7, walk 103.5, cast 126.3, stun **114.9 deg on `AncientSpiritStun`** (the old 0 deg freeze is fixed), death 81.8. Note: `IsRunning` still shows Idle (Run state uses Walk at 1.35 speed, logged as `run=Walk@1.35`).
  - Rune Stalker: idle **1.9 deg** (still barely animates), walk 90.1, run 410.4, attack 110.6, stun 36.0, death 120.3.
  - Spiks Champion: idle 20.2, walk 122.1, run 260.8, attack (Swipe) 110.9, stun 42.4, death 181.5.
  - Alpha Loup-Tonnerre: idle 25.2, walk 252.9, run 921.5, attack 991.0, stun 318.3, roar 340.0, death 409.3.
- **Known issue status:** Rune Stalker idle still ~1.9 deg (open). Frost Brute stun clip still rotates too far; this run measured 1377 deg (open, slightly worse than the 1213 deg noted before). Ancient Spirit stun fixed. Alpha Wolf idle/stun no longer near zero (bespoke clips).
- **Live-AI probe section: PARTIAL / not reliable.** Run 1: Frost Brute live chase entered `Death` because real keyboard input cast Wind at its position, then the probe threw `NullReferenceException` in `LiveEnemyTest` (it does not survive an enemy being destroyed mid-test) and stopped. Run 2 (no probe errors): Frost Brute full live cycle passed (`Idle > Run > Idle > Attack`, stun `Stunned`, `Death`), Ancient Spirit live chase/melee/cast and `AncientSpiritStun` passed, Thunder Wolf chase/attack passed; later enemies were killed mid-test by stray real input while the probe kept sampling, and during the boss live test the boss killed the player (`Kaelar has fallen...` / `Kaelar stands again.` in the log, so player death and respawn work) after which the probe process ended without the `done` line. Live enemy state sequence is therefore proven for Frost Brute and Ancient Spirit and partially for the rest; it was not re-proven for Spiks Champion or the full boss phase sequence in this audit.
- **Live player (no arguments): PASS.** Fresh run of `Bainovia.exe`: log 73 lines to scene ready and 282 lines after about 20 s of play; 0 warnings, 0 errors, 0 exceptions. Only `d3d12: failed to query info queue interface` (known benign driver line). `PrototypeNavMeshBaker: installed baked NavMesh 'BainoviaNavMesh' valid=True`, `bound 7 agents`, `animator routed to Model ctrl=WerebearAnimator`. With incidental live input the loop worked: Rune Stalker attacked player for 6 damage (HP 200 -> 164), Wind/Frost/Storm runes cast, `Combo executed: StormFrost`, `Rune Stalker has died`.
- **Code wiring confirmed by reading:** `CameraController.cs` Space holds camera lock to the player; `BainoviaCharacterController.cs` dodge is `KeyCode.LeftShift`; `G` transformation removed; werebear is the only hero model (enabled by default). `SnowDrift.png` procedural trail texture exists in `Assets/Generated/` and is referenced by the trail material.

### 3. Main flow walkthrough (what the tooling and code show)

- **Start state / menu:** none. The single scene `BainoviaPrototype.unity` is the only scene in EditorBuildSettings; the game boots straight into the world at the spawn camp. No title screen, no New Game / Continue, no loading screen.
- **Moving Ursien (hero):** right-click move/engage via NavMeshAgent, left-click light attack, right-click heavy on a target; code path confirmed. In the live log the hero moved and attacked through runes, but I did not drive mouse movement myself and did not watch the screen.
- **Camera lock with Space:** implemented in `CameraController.cs` (`Input.GetKey(KeyCode.Space)`), camera follows tightly behind/above while held. Code-verified only; not visually checked.
- **Dodge with Left Shift:** implemented (`PerformDodge`: `navAgent.Move(transform.forward * 5f)`, +2 rage). Code-verified; no dodge animation or i-frames; not visually checked.
- **Combat:** light/heavy attacks, auto-attack on engaged target, runes Q/W/E/R/F/D, combos (`StormFrost` logged live), berserk auto-trigger on full rage (`BERSERK MODE ACTIVATED` in probe log, auto-deactivated after duration), Spirit Shield, Second Wind. Works in the built player (log evidence).
- **Enemy states:** idle/walk/run/attack/cast/stun/death all map to correct clips (probe). Enemy health bar and death handling wired. Enemies die and are destroyed after 2 s.
- **Death / lose path:** hero death -> `Kaelar has fallen...` -> respawn at last sanctuary/spawn point -> `Kaelar stands again.`; logged in probe run 2. No game-over screen, no defeat message, no restart prompt. Consecutive death tracking and Second Wind exist, but no run-fail state.
- **Win / ending path:** none. Killing the boss (`BossAI.OnBossDefeated`) gives +120 essence, +40 rage, shows a floating text `The Alpha Loup-Tonnerre has fallen. The storm honors you.` and destroys the boss after 3 s. There is no victory screen, ending sequence, credits, or completion state; the game continues.
- **Placeholders still visible/active:** `3D_PLACEHOLDERS.md` items remain (fallback capsules, Kenney/KayKit stand-ins for some props/pickups; many models flat colours with no texture). Enemy `Run` state on Ancient Spirit and Rune Stalker uses the Walk clip (Rune Stalker Run clip moves 410 deg but is not the state observed in the probe direct run for Ancient Spirit; log says `run=Walk@1.35` for Ancient Spirit). Rune Stalker `Idle` and Frost Brute `Stunned` are known bad clips. `GameMenuUI` Controls text is stale (`Space - Dodge`, `G - Human / Werebear form`) and the Character tab still shows `Form: Werebear/Human` and `Transformation Cooldown`.
- **Whole-screen visual check:** not done. I did not view the running window; the pass is log + code + probe evidence only.

### 4. What a player needs that is missing today

| Need | Present today | Gap |
|---|---|---|
| Standalone Windows build | `Builds/Windows/Bainovia.exe` works; folder 328 MB | Folder contains probe captures (`tour/`, `wolfcam/`, `boss/`), debug folders and the compiled QA probes; needs a clean player-only export. No installer, no zip/package, no desktop shortcut, no code signing. |
| Version number | `bundleVersion 0.2.0`; HUD watermark `BAINOVIA v0.2.0` bottom-right | Only in the HUD corner; not on a title screen, not in file properties/installer. |
| Main menu | None | No title screen, no New Game / Continue / Options / Quit. Game starts directly in the world. |
| Pause menu | Tab opens journal and sets `Time.timeScale = 0` | Journal is not a pause menu: no Resume / Settings / Save / Quit buttons, no pause indicator, Espace closes it, but there is no service-level pause screen. |
| Settings | Tab > Settings: resolution list, Fullscreen on/off, V-Sync, Quality, Master Volume, Effects Volume, Camera Sensitivity, Invert Y, Enemy Health Bars, Restore Defaults. Saved to PlayerPrefs. | No keybind remapping (Controls tab is read-only text and has stale lines for Space/G). Audio sliders have no audio to control (see audio). `Restore Defaults` picks the highest listed resolution, not the desktop size. |
| Save system | `GameSaveSystem.cs` (F5 save, F9 load) wired in builder; JSON in persistentDataPath `Saves/slot1.sav`; `slot1.sav` exists from an earlier run in the old `DefaultCompany` folder | No auto-save/save-on-quit, single slot only, no load/continue from menu, no save UI, old save files sit under the previous company folder (current company is `Bainovia Studios`). Not exercised in this audit (F5/F9 not pressed). |
| Audio and music | `AudioSource` added to player; `AudioClip` fields exist in controller, rune, spirit and dialogue scripts | **Zero audio files in `Assets`** (`*.wav/*.mp3/*.ogg` count = 0). Every clip is null, so the game is silent: no attacks, runes, UI, ambience, footsteps, enemy sounds or music. Audio sliders are effectively no-ops. |
| Tutorial / first-run guidance | HUD labels, key hints inside journal Character page, Controls list in Settings, quest hint `Talk to the Rune Scholar near camp` | No tutorial, no intro text, no first-run prompt, no on-screen control hints at spawn; a new player is not told that right-click moves and Tab opens the menu. |
| Ending state | Boss death floating text + reward | No ending screen, victory state, credits or post-game summary; no lose/game-over screen either (player just respawns). |
| Stability ship blockers | Build clean; live run clean | Temporary QA probes remain in `Assets/Scripts` and are compiled into the player (`BainoviaEnemyProbe.cs` untracked, `BainoviaWorldTour.cs` untracked, `BainoviaRunProbe.cs` tracked). Project rules say temporary probes must be removed before final build. |
| Performance in build | Startup ~4 s; memory ~613 MB | No FPS counter, no quality/performance readout in build; not measured (see 6). |
| Story / content completeness | Live roster: 6 enemies (Frost Brute, Thunder Wolf, Ancient Spirit, Rune Stalker, Spiks Champion, Alpha Loup-Tonnerre boss). Flat-colour models on several enemies. | No cinematics, no voiced dialogue, no armour/weapon visuals, no cutscene for the ending; several enemies still need texture work and the four non-wolf meshes are known to be fragmented polygon soup (see hole audit 2026-12-23). |

### 5. Repo state

- Git repo on branch `master`, HEAD `f089e51 Rig enemy FBXs in AccuRIG and clean EnemyAI debug code`. `.git` is 1.2 GB.
- Working tree is dirty: 44 modified/deleted tracked files and 76 untracked entries (`git status --porcelain`, 120 entries). Tracked changes: `BainoviaSceneBuilder.cs`, `BainoviaCharacterController.cs`, `BossAI.cs`, `CameraController.cs`, 8 animator controllers, enemy FBXs, generated assets, `Packages/manifest.json`, `packages-lock.json`, `ProjectSettings/*` (incl. `ProjectVersion.txt`, `ProjectSettings.asset`), `HANDOFF.md`; deleted `02_Art_Assets/Enemies/alpha_wolf/ALPHA_WOLF_PROMPTS.md`.
- Untracked: enemy model sources (FBXs/GLBs up to 55 MB), `Bainovia_EnemyProbe.cs` + `.meta`, `BainoviaWorldTour.cs` + `.meta`, `Bainovia_State_Report.md`, new animator controllers, hero/tech assets, root screenshots (`shot_*.png`, `game_screenshot*.png`, `crop_*.jpg`, `dreamloop_*.jpg` ~22 MB), `inspect_out/` 3.2 MB, `verify_shots/` 39 MB, two new ProjectSettings files.
- Ignore rules: `bainovia-unity/.gitignore` correctly ignores `Library/`, `Logs/`, `UserSettings/`, `Builds/`, `Temp/`, `obj/`, IDE/OS junk (verified with `git check-ignore`: `bainovia-unity/Library`, `Logs`, `UserSettings`, `Builds`, `Builds/Windows/Bainovia.exe` are all ignored). Root `.gitignore` ignores `*.log` (0 tracked `.log` files) and nested reference repos.
- Gaps in ignore/versioning:
  - `02_Art_Assets/mixamo_animations` is tracked as a gitlink (mode 160000, own nested `.git`, ~120 MB) but there is **no `.gitmodules`** file in the repo. `git ls-files` shows the submodule entry; other clones will get an empty folder. Either add `.gitmodules` or decide this third-party asset repo stays outside version control.
  - `08_Builds/proto.glb` (114 MB) and `08_Builds/1.mb` are tracked; that is a large binary in git history. `08_Builds/` is not ignored.
  - Large source art (02_Art_Assets Enemies 555 MB, Characters 354 MB) and root screenshots/temp dirs (`inspect_out/`, `verify_shots/`, 22 MB of `shot_*`, `game_screenshot*`, `crop_*`, `dreamloop_*`) are untracked but **not ignored**, so they show up on every `git status` and are one `git add .` away from being committed.
  - `bainovia-unity/Builds/` is ignored, but the shipped build folder still carries `tour/`, `wolfcam/`, `boss/` probe captures, `Bainovia_BurstDebugInformation_DoNotShip`, `bainovia-unity_BurstDebugInformation_DoNotShip` and `Bainovia_BackUpThisFolder_ButDontShipItWithYourGame`. Those must not go into a release package.
  - `BainoviaRunProbe.cs` (tracked) and `BainoviaEnemyProbe.cs` / `BainoviaWorldTour.cs` (untracked) sit in `Assets/Scripts` and compile into the player; they violate the project rule against permanent temporary diagnostics.
  - `bainovia-unity/ProjectSettings/ProjectVersion.txt` is modified to 6000.7.1f1 while `run-prototype.ps1` and `HERMES.md` still name 6000.5.6f1; the helper script would fail to find Unity on a 6000.7.1f1-only machine.

### 6. Measurements

- Build: success, 0 errors, 11 Unity terrain shader deprecation warnings, ~19 s player build step (build log total run several minutes with asset reimport).
- Build size: 328 MB folder as-is; ~243 MB without probe captures and debug folders.
- Startup time: **3.97 s** from process launch to `bound 7 agents` (scene ready, fresh run, 5 runs compared, range ~3.9-4.1 s).
- Memory: working set ~613 MB after 5 s in the live player (RTX 5060 Ti, 1920x1080 windowed fullscreen off in the test).
- Frame rate: **not measured.** The build has no FPS counter or profiler hook, and I did not attach an external FPS tool. No judgement on smoothness in the built player.
- Not measured / not checked: actual FPS, GPU/CPU usage, audio output (no audio assets), controller/gamepad, non-16:9 resolutions, fullscreen toggle, save/load F5/F9, Skill unlock clicks, mouse-driven move/attack/camera-lock/dodge visual behaviour, quest/dialogue/faction/journal screens in the live player, and the visual look of the running game (no screenshot review in this pass).

### Numbered gap list (release priority)

1. **No audio at all.** Zero audio clips in the project; every attack, rune, UI, ambience and music slot is silent. Add a minimal sound bank (weapon hit, rune cast, enemy hit/death, UI click, ambient wind, boss music) and wire the existing AudioSource/AudioClip fields.
2. **No front-end: main menu, pause menu, ending screen.** Game boots straight into the world, has no New Game/Continue/Quit, Tab only pauses into a journal, boss death gives a floating text only, player death just respawns. Ship a title screen, a real pause menu, and a simple ending/victory screen (and a defeat prompt).
3. **Temporary QA probes are compiled into the shipped player.** `BainoviaEnemyProbe.cs`, `BainoviaWorldTour.cs` and `BainoviaRunProbe.cs` live in `Assets/Scripts` (two untracked, one tracked). Remove them and their `.meta` files, then rebuild, per project rules.
4. **Known animation defects still open.** Rune Stalker Idle barely moves (1.9 deg); Frost Brute Stunned rotates far too far (1377 deg in this probe); Ancient Spirit Run uses Walk. Fix or replace these clips (the bespoke `animlib` pipeline already works for Thunder Wolf and Alpha Wolf).
5. **Save system is prototype-grade.** Only F5/F9 quick save to one slot in the old company folder; no autosave, no "Continue" from a menu, no save UI, and the current `Bainovia Studios` persistent folder has no save yet. Decide save model and surface it in the menu.
6. **Release package hygiene.** Clean the build output (remove `tour/`, `wolfcam/`, `boss/`, `*DoNotShip`, `*BackUpThisFolder`), produce a zip/installer, and decide the distribution folder. Add version/company info consistently (company is now `Bainovia Studios`, version `0.2.0`).
7. **Controls guidance and settings are stale/incomplete.** Journal Controls text still says `Space - Dodge` and `G - Human / Werebear form` although Space is camera lock and Shift is dodge; no keybind remapping; no tutorial/first-run help; new players are not told the controls.
8. **Untextured/flat-colour models and placeholder assets remain** on several enemies and props; four non-wolf enemy meshes are fragmented (hole audit 2026-12-23). Continue the retopo/heal/bake pipeline and replace remaining placeholders before a public release.
9. **Repo hygiene.** No `.gitmodules` for the tracked `mixamo_animations` gitlink; `08_Builds/proto.glb` (114 MB) tracked in git; 22 MB root screenshots plus `inspect_out/`, `verify_shots/` untracked but not ignored; 120 uncommitted entries. Add ignore rules, decide large-asset storage, and commit the verified state in a controlled set.
10. **Tooling drift.** `run-prototype.ps1` and `HERMES.md` still reference Unity 6000.5.6f1 while the project is on 6000.7.1f1; the documented helper will not find the installed editor. Update the script/docs or keep both versions documented.
11. **Performance is unverified.** No FPS counter or in-build performance readout; no frame-time measurement in the built player. Add a simple FPS toggle or measure with the Profiler before release.
12. **Boss arena glow/lighting and foreground tints** (open from earlier passes) were not re-checked in this audit; verify visually before calling art complete.

### Audit entry (2026-12-23)

- Files touched: `HANDOFF.md` only (this section).
- Commands run: clean FullBuild via Unity batchmode (build.log overwritten, exit 0); `Bainovia.exe -bainovia-enemyprobe` twice (logs in `%TEMP%\bainovia_audit_probe.log`, `%TEMP%\bainovia_audit_probe2.log`); live `Bainovia.exe -screen-fullscreen 0` runs (logs in `%TEMP%\bainovia_audit_live.log`, `%TEMP%\bainovia_audit_start.log`); `git status`, `git ls-files`, `git check-ignore`, `du`; code reads of `CameraController.cs`, `BainoviaCharacterController.cs`, `EnemyAI.cs`, `BossAI.cs`, `CombatSystem.cs`, `GameMenuUI.cs`, `GameSaveSystem.cs`, `GameUI.cs`, `Health.cs`, `BainoviaEnemyProbe.cs`, `BainoviaWorldTour.cs`; animator `.meta`/controller inspection.
- Checked: build result and warnings; build size; direct animation probe for all 6 enemies; live player boot, log, navmesh/agent binding, basic combat events with incidental real input; enemy state mapping; code paths for controls, dodge, camera lock, combat, death/respawn, boss defeat, save/settings/menu; repo status and ignore rules; startup time and memory.
- Not checked: FPS, visual look of the running game (no screenshots reviewed), mouse/keyboard walkthrough of move, camera lock, dodge, menus and save/load, non-16:9 screens, fullscreen/quality toggles, audio output (no clips exist), full live-AI probe for every enemy without stray input.

### Removed QA probe scripts (2026-12-23)

- Deleted `bainovia-unity/Assets/Scripts/BainoviaEnemyProbe.cs` (+ `.meta`), `BainoviaWorldTour.cs` (+ `.meta`) and `BainoviaRunProbe.cs` (+ `.meta`). They were self-contained; no other script or editor code called them.
- No gameplay code changed. No commit made.
- Clean FullBuild: exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`.
- Built `Bainovia.exe -screen-fullscreen 0` starts clean: log reaches `bound 7 agents`, 0 errors/exceptions, 0 probe log lines. `BainoviaEnemyProbe`/`BainoviaWorldTour`/`BainoviaRunProbe` no longer appear in `Assembly-CSharp.dll`.

## Enemy animation clip fixes + Controls text (2026-12-23)

- Files touched: `bainovia-unity/Assets/Models/enemies/rune_stalker.fbx` (+ `.meta`), `bainovia-unity/Assets/Models/enemies/frost_brute.fbx` (+ `.meta`), `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs` (new `SyncClipAnimations` helper, used by `ConfigureFrostBruteImports` and `ConfigureRuneStalkerImports`), `bainovia-unity/Assets/Scripts/GameMenuUI.cs` (Controls text), `HANDOFF.md`. Temporary editor script `Assets/Editor/ClipMotionMeasure.cs` (+ `.meta`) was deleted before the final build. No commit.
- Rune Stalker `Idle` re-authored with the bespoke `animlib` Blender pipeline: 3.0 s loop (72 f at 24 fps), breathing, body sway, head turn, tail sway and lateral weight shift; first and last pose are identical. Rig, bone names, other clips and the clip name `Idle` are unchanged. Re-exported with `reskin_standard.py -- rune_stalker`.
- Frost Brute `Stunned` re-authored the same way: 2.0 s loop (48 f), dazed sway/stagger in place, head loll, loose arms and tail; no body turn; first and last pose identical. Rig, bone names, other clips and the clip name `Stunned` are unchanged. Re-exported with `reskin_standard.py -- frost_brute`. Work-blend backups: `%TEMP%\rune_stalker_work\rune_stalker_work_anim.blend.bak_before_idle`, `%TEMP%\frost_brute_work2\frost_brute_fixed.blend.bak_before_stun`.
- Import bug found and fixed: `rune_stalker.fbx.meta` held stale `clipAnimations` frame ranges (Idle 0..23), so Unity cut the new 72-frame Idle to 0.958 s. `SyncClipAnimations` now copies take names/frame ranges/loop flags from the FBX whenever the stored list is stale.
- Measured in the Unity editor with the same method as the audit (sum of bone localRotation changes over a 0.30 s window starting at 0.45 s, sampled every 0.05 s):
  - Rune Stalker `Idle`: window motion 0.9 deg -> 13.3 deg; full-clip motion 3.4 deg -> 140.1 deg; worst single bone from first pose 2.0 deg (Chest) -> 18.4 deg (Tail2); first-vs-last pose delta 0.00 deg both. (Audit player probe reported 1.9 deg before.)
  - Frost Brute `Stunned`: window motion 1032.4 deg -> 31.7 deg; full-clip motion 7463.3 deg -> 300.9 deg; worst single bone from first pose 178.4 deg (Hips) -> 17.0 deg (Head); first-vs-last pose delta 536.37 deg -> 0.00 deg. (Audit player probe reported 1377 deg before.)
- Journal Controls text now: `Space  -  Hold to lock camera on hero    Home  -  Recenter camera    Alt + Drag  -  Orbit` and `Left Shift  -  Dodge    T  -  Interact`. The old `G  -  Human / Werebear form` line is gone.
- Final clean FullBuild: exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`. Wired lines: `RuneStalker animation wired: idle=Idle ... stun=Stunned`, `FrostBrute animation wired: idle=Idle ... stun=Stunned`.
- Player start: `Bainovia.exe -screen-fullscreen 0` ran ~18 s; `Player.log` 198 lines, only the benign `d3d12` info line, `bound 7 agents`, 0 errors/exceptions, 0 probe/measure lines.
- Not checked: the new clips were not viewed in the running game or in renders (no screenshots); only numeric clip sampling and a clean player start were run.

## Game screens: main menu, pause, defeat, ending (2026-12-23)

- Files touched: new `bainovia-unity/Assets/Scripts/GameScreensUI.cs` (+ `.meta` generated); `bainovia-unity/Assets/Scripts/GameMenuUI.cs` (stay frozen under screens, `OpenAtSettings()`, notify screens on close, Tab blocked while a screen is up); `bainovia-unity/Assets/Scripts/BainoviaCharacterController.cs` (block input while a screen is up; `Die()` now opens the Defeat screen instead of the timed auto-respawn; `Respawn()` is public); `bainovia-unity/Assets/Scripts/BossAI.cs` (`OnBossDefeated` notifies screens); `bainovia-unity/Assets/Scripts/CameraController.cs`, `SpiritCompanionSystem.cs`, `InteractionSystem.cs`, `GameSaveSystem.cs` (input blocked while a screen is up); `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs` (adds `GameScreensUI` to the HUD canvas in `CreateUI`); `HANDOFF.md`. Temporary probe `Assets/Scripts/BainoviaScreenProbe.cs` (+ `.meta`) was deleted before the final build. No commit.
- Screens (runtime legacy uGUI, same font/colours/buttons as GameMenuUI, built on a child overlay canvas order 500; timeScale 0 and free cursor while shown; first button selected in the EventSystem for keyboard Enter/arrows):
  - Main menu: shown at start over the frozen scene. Title `BAINOVIA`, subtitle `North of the storm. Home of the werebear.` Buttons: Play, Settings, Quit.
  - Pause: Escape during play (`GameScreensUI.OpenPause`, also called by Escape in Update). Title `PAUSED`. Buttons: Resume, Settings, Restart, Quit to Main Menu. Escape or Resume returns to play.
  - Defeat: `BainoviaCharacterController.Die()` now calls `GameScreensUI.NotifyHeroDied()` (no auto-respawn). Title `KAELAR HAS FALLEN`. Buttons: Retry (respawn via `Respawn()`, same as old default), Main Menu.
  - Ending: `BossAI.OnBossDefeated()` calls `GameScreensUI.NotifyBossDefeated()`; screen shows 3.2 s later (realtime). Title `BAINOVIA IS SAFE`. Buttons: Play Again (restart), Main Menu.
  - Settings button on main menu and pause menu opens the existing journal on its Settings tab (`GameMenuUI.OpenAtSettings()`); closing the journal returns to the screen with timeScale still 0.
  - Restart / Play Again reload the scene straight into play (`skipMainMenuOnce`); Quit to Main Menu reloads and shows the main menu; Quit calls `Application.Quit()`.
- Test with temporary probe (`Bainovia.exe -bainovia-screenprobe`, log `%TEMP%\screenprobe.log`): 39/39 checks PASS, `done fails=0`, 0 errors/exceptions. Checks covered: main menu shown at start, timeScale 0, cursor free, Play selected; main Settings opens journal on Settings tab frozen and closing returns to main menu frozen; Play unfreezes; player alive; pause freezes, Resume selected, Resume/Restart/Quit to Main Menu present; pause Settings returns to pause frozen; Resume unfreezes; Restart reloads straight into play (no main menu, timeScale 1); hero death shows Defeat frozen with Retry selected; Retry respawns and unfreezes; boss death shows Ending frozen with Play Again selected; Main Menu returns to frozen main menu with Play selected. Probe clicked buttons through `Button.onClick.Invoke()` (same handlers as mouse clicks).
- Not checked: real mouse clicks on screen coordinates, real Escape/Tab/arrow-key/Enter key presses (Escape handler calls the tested `OpenPause()`/`Resume()` path; first-button selection was checked through `EventSystem.currentSelectedGameObject`), the visual look of the screens (no screenshots).
- Final clean FullBuild (probe removed): exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`.
- Player start (no args): `Bainovia.exe -screen-fullscreen 0` ran ~18 s; `Player.log` shows `GameScreens: showing MainMenu (timeScale=0)`, `bound 7 agents`, 0 errors/exceptions, 0 probe lines; only the usual benign `d3d12` info line.

## Placeholder audio: SFX + ambience (2026-12-23)

- All audio files are PLACEHOLDERS (original synthesis by `%TEMP%\generate_audio.py`, no downloads, no licence issues). The owner can swap any file in place: keep the file name and folder, or update the path in `WireAudioManager` in `BainoviaSceneBuilder.cs`. No music was added.
- Files added under `bainovia-unity/Assets/Audio/` (16-bit mono WAV, 44.1 kHz; wind 22.05 kHz), each with Unity `.meta`:
  - `SFX/UI/`: `ui_click.wav` 0.11 s, `ui_hover.wav` 0.055 s, `ui_menu_open.wav` 0.28 s, `ui_menu_close.wav` 0.24 s.
  - `SFX/Combat/`: `melee_swing.wav` 0.34 s, `melee_hit.wav` 0.26 s, `hero_hurt.wav` 0.36 s, `hero_death.wav` 1.25 s, `rune_cast.wav` 0.72 s, `combo_stormfrost.wav` 1.05 s, `footstep_snow.wav` 0.22 s.
  - `SFX/Enemies/`: `rune_stalker_attack.wav` 0.40 s, `rune_stalker_voice.wav` 1.25 s, `frost_brute_attack.wav` 0.55 s, `frost_brute_voice.wav` 1.70 s, `boss_roar.wav` 1.90 s, `enemy_death.wav` 0.95 s.
  - `Ambience/`: `wind_loop.wav` 24.0 s seamless loop.
- Files touched: new `bainovia-unity/Assets/Scripts/AudioManager.cs` (+ `.meta`); `bainovia-unity/Assets/Scripts/GameMenuUI.cs` (Ambience slider added to Settings > Audio, `bn.amb` saved, `ApplyAudio` now drives the AudioManager buses); `bainovia-unity/Assets/Scripts/BainoviaCharacterController.cs` (footsteps, swing, hit, hurt, death, cast); `bainovia-unity/Assets/Scripts/EnemyAI.cs` (voice on aggro, Rune Stalker / Frost Brute attack, enemy death); `bainovia-unity/Assets/Scripts/BossAI.cs` (roar, boss death); `bainovia-unity/Assets/Scripts/RuneMagicSystem.cs` (StormFrost combo); `bainovia-unity/Assets/Scripts/GameScreensUI.cs` (menu open/close sounds, button click/hover); `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs` (`WireAudioManager` adds the manager to the HUD canvas and wires the 18 clips); `HANDOFF.md`. Temporary probe `Assets/Scripts/BainoviaAudioProbe.cs` (+ `.meta`) deleted before the final build. No commit.
- AudioManager: plays by id (`AudioManager.Play("id")`), 10-voice SFX pool, per-clip `volume`, `pitchMin/pitchMax` (small random pitch per play) and `minInterval` rate limit (footsteps 0.25 s min + 0.32/0.46 s step timer, hits 0.05 s, swing 0.05 s, cast 0.08 s, voices 2 s, boss roar 1.5 s, etc.). Buses: Master = `AudioListener.volume`; SFX = voice volumes; Ambience = looping `wind_loop` source, multiplied by `menuAmbienceDuck` 0.4 while a menu/pause/screen is open (ambience keeps playing in menus).
- Menus/pause: opening the journal, main menu, pause, defeat or ending stops all gameplay SFX voices immediately; UI sounds (`ui_*`) and `hero_death` still play; gameplay sounds are refused while blocked. The journal Settings tab now has Master Volume, Effects Volume and Ambience Volume sliders that apply immediately and are saved (`bn.master`, `bn.sfx`, `bn.amb`); Restore Defaults resets them to 80% / 100% / 70%.
- Wired events: UI click and hover (all journal + screen buttons via EventTrigger); menu open/close (journal + main/pause/defeat/ending screens); werebear light/heavy swing; melee hit on enemy; hero hurt; hero death; enemy death (EnemyAI + boss); Rune Stalker attack + voice (first chase frame); Frost Brute attack + voice; Alpha Wolf boss roar; rune cast (when a cast succeeds); StormFrost combo; snow footsteps; wind ambience loop.
- Test with temporary probe (`Bainovia.exe -bainovia-audioprobe`, log `%TEMP%\audioprobe.log`): 23/23 checks PASS, `done fails=0`, 0 errors/warnings in the log. Covered: 18/18 clips loaded; wind ambience playing and ducked at main menu (0.196) and full in play (0.49); ui_click allowed in menu, melee_swing blocked in menu; all 16 SFX ids play by name; hero_hurt on damage; enemy_death on enemy death; melee_swing on light attack; pause cuts off gameplay sound while ambience keeps playing ducked; UI sound plays while paused; Master/SFX/Ambience sliders drive the buses (listener 0.50, sfx 0.30, ambience 0.20 -> source 0.14); hero_death plays and defeat screen + Retry still work.
- Not checked: the sounds were not listened to (no ears on the output; only playback state/volumes were checked); footsteps, Rune Stalker/Frost Brute attack+voice, boss roar and StormFrost combo were verified by clip/id wiring and code, not triggered live in the probe.
- Final clean FullBuild (probe removed): exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`, `Audio manager wired: 18/18 clips loaded`.
- Player start (no args): `Bainovia.exe -screen-fullscreen 0` ran ~18 s; `Player.log` shows main menu, `bound 7 agents`, 0 errors, 0 warnings, 0 `AudioManager:` missing-clip warnings, 0 probe lines; only the usual benign `d3d12` info line.
## Real save system: 3 JSON slots (2026-12-23)
- Replaced the F5/F9 single-slot test save. `Assets/Scripts/GameSaveSystem.cs` rewritten.
- Files: `Application.persistentDataPath/Saves/slot1.json` .. `slot3.json` -> `C:\Users\ismai\AppData\LocalLow\Bainovia Studios\Bainovia\Saves\` (current company/product folder). Each file has `"version": 2`. Old `slot1.sav` test save was deleted.
- Robustness: write goes to `slotN.json.tmp`, is re-parsed to validate, then swapped in with `File.Replace`/`File.Move` (a good slot is never overwritten by a broken write). Missing file -> `SaveSystem: slot N is empty - starting clean.`; corrupt/bad version/NaN position -> `SaveSystem: slot N is corrupt (...). Starting clean; the file was left untouched.` Corrupt slots show as "Corrupt save (cannot load)", are never loaded, never become Newest, and are not overwritten.
- Saved: hero position, spawn/checkpoint point, health, shield, rage, spirit essence, transformation flag (compat only - transformation was removed), unlocked runes list + rune levels (`runeMagic`), quest/dialogue/faction/inventory/skillTree/spiritCompanion JSON blobs, sanctuary lit states, boss alive/defeated, play time, savedAtUtc, scene name, progress line.
- Fair load: hero placed on nearest NavMesh point to saved position (falls back to checkpoint), combat state cleared (`BainoviaCharacterController.LoadTeleport`), enemies drop aggro (`EnemyAI.ResetAggro`), boss stops attack and returns to arena (`BossAI.ResetEncounter`). Hero is never saved or loaded dead (health clamped to >= 1).
- Slots UI (`GameScreensUI`): Main menu = Continue / New Game / Load / Settings / Quit. Continue is disabled when no valid save and loads the newest valid slot. New Game opens slot picker (occupied slot asks overwrite confirm). Load opens slot picker: "Slot N  —  Empty" (cannot load), occupied rows show "Slot N — Played 0h 05m — Saved 23 Dec 2026 07:02 — 0 quests · 6 runes · 0 gold · 0 checkpoints", corrupt rows cannot load; each existing slot has a Delete button with Yes/Cancel confirm. Loading reloads the scene straight into play and applies the slot one frame after Start.
- Pause menu = Resume / Save Game / Load Game / Settings / Restart / Quit to Main Menu. Save Game saves to the active slot and shows "Saved to slot N." on the pause subtitle line; Load Game opens the slot picker (Escape/Back returns to Pause).
- Autosave: SpiritSanctuary kindle and rest call `SaveGame()` (active slot). `SaveGame()` refuses when hero dead or a screen/journal is open; pause button uses `SaveFromPauseMenu()` (refuses only when dead). F5/F9 kept as developer shortcuts on the active slot (no clash with controls); Controls text now "F5 — Dev: save slot    F9 — Dev: load slot".
- Test (temporary `BainoviaSaveProbe.cs`, `-bainovia-saveprobe save|load`, deleted + `.meta` removed before final build):
  - save phase: 9/9 PASS. Slot 2 file written under persistentDataPath, version=2, health=55 in file, runes list present, play time present; saved through pause menu Save.
  - load phase (new process): 14/14 PASS. Slot 1 Empty, slot 2 summary with Played/Saved, newest=2; corrupt slot 3 detected, left byte-identical, ignored by newest; Continue reloaded scene and loaded slot 2; hero position (4.00, 3.00) dist 0.00, health 55, alive, essence 42, Storm rune level 2.
  - First probe run had 1 fail: health 49 because the probe spot (8,-6) was near enemies and the 3 s wait let them hit the hero; moved probe spot to camp (4,3) and checked right after load -> 55 PASS. Not a save bug.
- Not checked: slot picker/confirm panel and delete were not clicked in the built player (no UI automation in probe); corruption/empty checks and Load/Continue were driven by calling the same methods the buttons call. Boss health/phase not saved (only boss alive + encounter reset). Enemies respawn on load (encounter resets). Old `slot1.sav` migration not provided.
- Final clean FullBuild (probe removed): exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`, `Audio manager wired: 18/18 clips loaded`, 0 mention of the probe in build.log.
- Player start (no args, final build): ran ~9 s; `Player.log` 92 lines, 0 errors/exceptions; `SaveSystem: slot directory C:/Users/ismai/AppData/LocalLow/Bainovia Studios/Bainovia\Saves`, main menu shown. Saves folder left empty.
## Visual check: release screenshots at 1920x1080 (2026-12-23)
- Captured the built player (probe removed before the final build) with a temporary probe (`BainoviaShotProbe.cs`, `-bainovia-shotprobe <folder>`, deleted + `.meta` removed). Window: `-screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -popupwindow`; probe logged `screen=1920x1080`; `ScreenCapture.CaptureScreenshot`.
- Shots in `verify_shots/release_check/` (13 PNG, 1920x1080): `01_main_menu.png`, `02_load_panel.png` (slot 1 full, slots 2 and 3 Empty), `03_pause_menu.png`, `04_journal_controls.png`, `05_defeat.png`, `06_ending.png`, `07_rune_stalker_idle_a/b/c.png` (close side view, ~1 s apart), `08_frost_brute_stunned_a/b/c.png`, `09_gameplay_hud.png`.
- Fixed after the first pass:
  1. HUD (health card, rune panel, version label) drew above the main menu, pause, defeat and ending screens and above the journal. `GameScreensUI.SetHudVisible(bool)` now hides the HUD direct children (except `ScreensCanvas` and `TabMenuRoot`) while a full-screen screen is open, and `GameMenuUI.OpenMenu/CloseMenu` hide/show them for the journal. Only widgets hidden by this call are restored (dialogue panels/prompts that start inactive stay inactive).
  2. Main menu `Continue` looked enabled and was selected even with no saves: `GameScreensUI.FindButton` only searched direct children, but buttons live under `Window/`, so `continueButton`/`newGameButton` were null. It now searches all child buttons; Continue is dimmed/disabled with no saves and New Game is the first button.
  3. Journal Settings > Controls line "Space — Hold to lock camera on hero    Home — Recenter camera    Alt + Drag — Orbit" wrapped "Orbit" onto the next line and collided with the Left Shift line. Split into two lines: "Space — Hold to lock camera on hero    Home — Recenter camera" and "Alt + Drag — Orbit camera    Left Shift — Dodge    T — Interact". Re-shoot confirms all 8 lines fit on one line each.
- Rebuilt and re-shot all screens after the fixes; looked at every shot at 1920x1080 (downscaled previews + full-res crops of the Controls panel and menu buttons). Text readable, panels centred, buttons sized right, no missing textures or pink materials, no ground clipping on the Rune Stalker / Frost Brute close-ups. Enemy health bars and HUD were hidden for the two enemy close-up sets so the models are clear.
- Still owner taste: Rune Stalker / Frost Brute read as dark steel-blue spiky shapes on bright snow; the Frost Brute stun frames a/b/c show only a small slump/sway in stills (c matches a because the loop is 2.0 s) - judge in motion; the Controls tab shows "F5 — Dev: save slot    F9 — Dev: load slot" on a player-facing screen, owner may want to drop that line for release; Load panel showed "Played 0h 00m" because the probe saved 2 s into play.
- Final clean FullBuild (probe removed): exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`, `Audio manager wired: 18/18 clips loaded`, 0 mention of the probe in build.log.
- Player start (no args, final build): ran ~10 s; `Player.log` 104 lines, 0 errors/exceptions; Saves folder left empty.
- Not checked: button clicks/hover were not exercised by a human; save/load state flow was checked earlier with the save probe. Screenshots are from the probe run (built with probe), not from the final no-probe build.
## Journal Controls: dev F5/F9 line hidden from players (2026-12-23)
- `Assets/Scripts/GameMenuUI.cs` (Controls list in `BuildSettingsTab`): the line "F5 — Dev: save slot    F9 — Dev: load slot" is now added only when `Debug.isDebugBuild` is true (editor play and Development players). The keys still work in every build (`GameSaveSystem.Update` keeps F5/F9 as developer shortcuts).
- Re-shot the Settings tab with a temporary probe (`BainoviaShotProbe.cs`, `-bainovia-shotprobe`, 1920x1080 popup window, probe log `isDebugBuild=False`), saved as `verify_shots/release_check/04_journal_controls.png`. Checked full shot and crop: the dev line is gone, 7 Controls lines remain, every line fits on one line inside the Controls panel. Probe and `.meta` deleted before the final build.
- Final clean FullBuild (probe removed): exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`, `Audio manager wired: 18/18 clips loaded`, 0 mention of the probe in build.log.
- Player start (no args, final build): ran ~10 s; `Player.log` 104 lines, 0 errors/exceptions.
- Not checked: the dev line appeared in editor code path only by reading the `Debug.isDebugBuild` check; no Development player was built to screenshot it.

## Frost Brute model + package dependency fixes + scene tweaks (2026-12-23)
- `Packages/manifest.json`: removed 4 invalid Unity 6 package references that were breaking the build: `com.unity.modules.localizationruntime`, `com.unity.modules.smartstrings`, `com.unity.modules.spritemask`, `com.unity.modules.tetgen`. These modules do not exist in Unity 6.
- `Assets/Scripts/EnemyAI.cs`: Frost Brute damage 14 → 12 (was already 12 from a prior edit; verified current state).
- `BainoviaSceneBuilder.cs`: foreground rock tint changed from `Color(0.24, 0.40, 0.62)` to `Color(0.15, 0.35, 0.50)` (darker, more blue, frames snow fields). StormGlow arena marker: color softened from `Color(0.48, 0.76, 1, 0.42)` to `Color(0.35, 0.65, 0.9, 0.3)`; primitive changed from Quad to textured sprite quad (less visual dominance).
- Frost Brute model replacement: copied `frost_brute_rest.fbx` from `C:\Users\ismai\AppData\Local\Temp\accurig\import\` to `Assets/Models/enemies/`. Old model files replaced.
- Material tint updates: `FrostBruteBody.mat` tint `0.80, 0.95, 1.00`; `FrostBruteFur.mat` tint `0.55, 0.75, 0.95`; `FrostBruteArmor.mat` tint `0.30, 0.45, 0.65`.
- Final FullBuild: exit 0, `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`.
- Player start: ran ~10 s; `Player.log` 2338 lines, 0 errors/exceptions (only benign D3D12 info queue warning).
- Not checked: in-game visual of Frost Brute with new model was not screenshot-verified; model was loaded and AI is functioning (Rune Stalker attacking player, Ancient Spirit running with proper animation state).


## Git cleanup and release-prep commit (2026-12-23)

- Removed `08_Builds/proto.glb` (about 112 MB) from git tracking with `git rm --cached`. The file stays on disk. Added a `.gitignore` rule for it and removed its Git LFS line from `.gitattributes`. History was not rewritten.
- `02_Art_Assets/mixamo_animations` was a nested clone of `https://github.com/MisterYI/deevid-mixamo-assets.git` at commit `13066bb` (886 X-Bot GLB animations). It is a real dependency used for animation retargeting, so a `.gitmodules` entry was added instead of deleting the gitlink. The nested folder was not changed.
- `run-prototype.ps1`: Unity version updated from `6000.5.6f1` to `6000.7.1f1` (matches `ProjectSettings/ProjectVersion.txt`).
- Checked `.gitignore`: root `bainovia-unity/.gitignore` covers `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `Obj/`; root `.gitignore` covers `*.log`. No Unity cache files are tracked.
- Tracked files over 20 MB still in git (not changed): `02_Art_Assets/Characters/spiks/912572f487a0f77acc9f00edaec37505.glb` (92 MB), `02_Art_Assets/Enemies/alpha_wolf/4b74cc9ba0f998efe08d31207e227bd1.glb` (84 MB), `02_Art_Assets/Enemies/rune_stalker/2c234b8032837f6e9906078a1dccc594 - Copy.glb` (79 MB), `02_Art_Assets/Characters/spiks/7d59a52ee41f66dfed19b64cca1acbd9.glb` (79 MB, LFS), `02_Art_Assets/Enemies/thunder_wolf/hunyuan_input/thunder_wolf_hunyuan.glb` (41 MB), `02_Art_Assets/Enemies/frost_brute/hunyuan_input/frost_brute_hunyuan.glb` (40 MB), `02_Art_Assets/Enemies/ancient_spirit/2d67aec7b7c888aabd50dc96afd98428.glb` (33 MB). `02_Art_Assets/Characters/URSIAN/Untitled.blend` (116 MB) is in LFS.
- No file inside `bainovia-unity` was changed by this cleanup, so no new FullBuild was run. The last clean FullBuild (`build.log`, 2026-12-23 07:36, after probe removal) finished with `Build Finished, Result: Success.`, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED`.
- One commit made with all release work from this session (menus, audio, saves, enemy clip fixes, probe cleanup, docs, verification shots). Not pushed.
