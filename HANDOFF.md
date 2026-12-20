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
