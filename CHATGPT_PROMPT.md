# Prompt for ChatGPT — Bainovia Unity prototype: status, fixes needed now, roadmap

You are a senior Unity gameplay engineer and technical game designer. I'm working on **Bainovia**, a dark-fantasy action RPG currently at the playable-prototype stage. I need you to (A) root-cause and fix the concrete issues listed below, and (B) turn the roadmap into a prioritized, realistic plan. Be specific, reference the actual files/classes, and give complete copy-pasteable code.

## 1. The game (context)

- **Elevator pitch:** Kaelar "Storm-Breaker" Vane, a legendary Bainovian storm guardian (werebear-humanoid, 8.5 ft transformed / 6.2 ft human) carrying forbidden ancestral runes, must navigate the war between the brutal northern werebear clans of **Bainovia** and the sophisticated southern human kingdom of **Spikslia**, while awakening ancient spirits that threaten to reshape the world.
- **Genre / tone:** dark-fantasy action RPG. Inspirations: The Witcher, God of War, Diablo IV, Arcane. Mature, cinematic, heavy deliberate combat.
- **World:**
  - **Bainovia (north):** frozen mountains, perpetual storm clouds, aurora skies, rune shrines, spirit caves, rope bridges, stone fortresses. Regions: Frost Peaks, Storm Valley, Frozen Forest, Spirit Caves, Rune Canyons, Storm Hold.
  - **Spikslia (south):** desert kingdom, oasis cities (Fez Al-Madinah, Meknes El-Kebir, Chefchaouen El-Azraq), blue-painted medinas, tilework, scholar districts, nomad camps.
  - **The Border:** no-man's-land of ruined gates, shrines, battlefields, Storm Cultist strongholds.
- **Protagonist abilities:** storm lightning, spirit projection/communication, rune magic (forbidden knowledge), beast transformation (partial/full), thunder-based environmental destruction.
- **Core pillars:** cinematic storytelling; brutal combat with rune magic + spirit abilities; rich two-culture worldbuilding; atmospheric open-world exploration.
- **Design docs in repo root:** `Bainovia_GDD.md`, `Worldbuilding.md`, `Character_Design.md`, `Combat_System.md`, `Magic_Runes_System.md`, `Faction_System.md`, `Enemy_Bestiary.md`, `Project_Structure.md`.

## 2. Tech stack and where things live

- **Engine:** Unity `6000.5.6f1` (changeset `0e0577a1a2ac`), **Built-in Render Pipeline** (`m_CustomRenderPipeline: {fileID: 0}`), Windows Standalone x64, Mono backend, Direct3D 12.
- **Unity install (machine-specific):** `C:\Users\ismai\UnityEditors\6000.5.6f1\Editor\Unity.exe`
- **Project path:** `C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia\bainovia-unity`
- **Scene:** `Assets/Scenes/BainoviaPrototype.unity` — generated procedurally by `Assets/Editor/BainoviaSceneBuilder.cs` (~106 KB, 60+ helper methods). Menu items: `Bainovia/Build Prototype Scene + Windows Build` (`BainoviaSceneBuilder.FullBuild`), `Bainovia/Build Prototype Scene Only`, `Bainovia/Validate 3D Models`.
- **Build command that works:**
  `Unity.exe -batchmode -quit -nographics -projectPath <project> -executeMethod BainoviaSceneBuilder.FullBuild -logFile build.log`
- **Build output:** `bainovia-unity\Builds\Windows\Bainovia.exe` (+ `Bainovia_Data`, `UnityPlayer.dll`, `D3D12`, `MonoBleedingEdge`).
- **Packages (`Packages/manifest.json`):** `com.unity.cloud.gltfast 6.20.0`, `com.unity.nuget.newtonsoft-json 3.2.1`, `com.unity.multiplayer.center 1.0.1`, standard built-in modules (ai, animation, audio, physics, ui, particlesystem, etc.). **No URP/HDRP, no TextMeshPro package, no Input System package.**
- **Player settings:** legacy Input Manager (`UnityEngine.Input`), product name `bainovia-unity`, company `DefaultCompany`, bundle version `0.2.0`, default 1920x1080, fullscreen mode 1.
- **Art assets (`Assets/Models`):** KayKit GLBs (knight, mage, barbarian, skeleton_rogue, pillar, coin), Kenney GLBs (wolf, bear), Quaternius crystal, URSIAN werebear (`ursian/UNITY CHAR.fbx`, generic rig, textures in `.fbm`), ~20 low-poly decor GLBs (tent, campfire, shrine, torches, trees, rocks, flowers, grass, arch, columns, statues), local `well.gltf` and `medieval_houses.gltf` + PNG textures.
- **Animation:** 10 FBX clips in `Assets/Animations/RPG` (2H sword attacks, unarmed attacks, idle, run, jump, fall, get-hit, death). Animator controllers: `PlayerAnimator`, `EnemyAnimator`, `WerebearAnimator` (+ `WerebearGenericAvatar`).
- **UI icons:** 6 rune PNGs in `Assets/UI/Icons` (Storm, Frost, Wind, Spirit, Blood, Forbidden).
- **Helper script:** repo root `run-prototype.ps1` (finds editor, runs FullBuild, launches exe). Build log: `bainovia/build.log`.

## 3. Gameplay scripts already implemented (`Assets/Scripts`, namespace-less, all compile clean)

`BainoviaCharacterController` (keybindings: RMB move/attack-move, LMB attack, Q Storm, W Frost, E Wind, R Spirit, F Blood, D Forbidden, G human↔werebear transform, J/K extra actions, Space dodge, T interact, Alt+drag orbit camera, backtick target-only cast; starts in werebear form; walk 3, run 8, HP 200, shield 100, rage meter, berserk mode, spirit essence), `BossAI`, `CameraController`, `CombatFX`, `CombatSystem`, `CraftingStationInteractable`, `DialogueSystem`, `EnemyAI`, `EnemyHealthBar`, `EnemyStatus`, `FactionSystem`, `GameSaveSystem`, `GameUI`, `Health`, `HitStop`, `Interactable`, `InteractionSystem`, `InventorySystem`, `ItemPickupInteractable`, `NPCInteractable`, `PrototypeNavMeshBaker`, `QuestGiverInteractable`, `QuestSystem`, `RuneMagicSystem`, `SkillTreeSystem`, `SpiritCompanionSystem`, `SpiritSanctuary`.

Scene builder currently creates: ground + snow path + ground detail, lighting, atmosphere (night sky dome + aurora particles + snowfall), crag skyline, decor props, player, 5-ish enemies, a boss with Tempest Aura + lightning warning, sanctuary circle, HUD (health/spirit/rage/shield sliders, berserk indicator, 6 rune cooldown icons with radial overlay, quest panel, dialogue UI), systems object, NPC, item pickups/fragments, and the `NavMeshBaker` object.

## 4. Verified current state (I just built and ran it)

- Build succeeded with **0 errors**. Game launches (`Bainovia.exe`), main window `bainovia-unity`, ~420 MB RAM, D3D12 on RTX 5060 Ti.
- Screenshot shows: snowy low-poly arena with blue sanctuary circle, the werebear player, several enemies/companions clustered nearby, HUD bars top-left (red/blue/orange/blue, with "17%" visible), rune hotbar top-right (Q Storm, W Frost, E Wind, R Spirit, F Blood, D Forb + "BAINOVIA v0.2.0"), snow particles, a large **flat faceted brown/olive shell** filling the sky instead of a stormy night sky.
- Player log: `C:\Users\ismai\AppData\LocalLow\DefaultCompany\bainovia-unity\Player.log`.

## 5. Issues to fix NOW (P0), in priority order

1. **NavMesh agents fail at boot, then get rebound.**
   Log shows 6× `Failed to create agent because there is no valid NavMesh`, then `PrototypeNavMeshBaker: baked 58 sources.` and `PrototypeNavMeshBaker: rebound 6 agents.`
   `PrototypeNavMeshBaker` (execution order `-1000`) bakes in `Awake()` from `NavMeshBuilder.CollectSources(bounds 200×40×200 at origin, PhysicsColliders)` and re-enables all `NavMeshAgent`s one frame later in a coroutine. Expected: agents created cleanly once (or silently deferred) and enemies actually path to the player. Root-cause the ordering problem and make enemy AI pathing provably work in the built player. Consider editor-time bake in `BainoviaSceneBuilder` as the robust alternative.
2. **Floating black rectangles in the 3D view.** ~4 solid black bars hover above characters on screen (enemy world-space health bars / nameplates via `EnemyHealthBar`), with no visible fill or text. HUD legacy `UnityEngine.UI.Text` (font `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`) itself renders fine ("17%"), so this is specific to the world-space bars. Fix them so they show a proper fill and readable label, or hide them until populated.
3. **Sky dome looks wrong.** `CreateAtmosphere()` builds `NightSkyDome`: a `Sphere` primitive at `(0,40,0)` with scale `(-420,-420,-420)`, material from `MakeMat("NightSkyMat", new Color(0.025f, 0.04f, 0.075f))` with `_EMISSION` enabled + emission `(0.04,0.06,0.12)`, collider destroyed. In the built player it renders as a flat lit brown/olive faceted shell (ambient/fog likely tinting it; Standard shader without unlit setup). Fix so the sky reads as a dark stormy night with aurora and snow; keep it deterministic in batch/built contexts (the builder comment says skybox shaders were unreliable).
4. **Player.log spam.** Hundreds/thousands of `Particle Velocity curves must all be in the same mode` lines. Find which `ParticleSystem` in `CreateAtmosphere()` / `CreateTempestAura()` / `CreateLightningWarning()` / VFX setups mixes velocity curve modes and clean it up.
5. **HUD text sync:** health bar looks near-full while its label reads "17%" at start. Verify `GameUI` bound slider/text values.
6. **Small polish:** product/company name (`bainovia-unity` / `DefaultCompany`) should become `Bainovia` / your studio name; `d3d12: failed to query info queue interface` warning is harmless, ignore.

## 6. Future work (roadmap)

**Now → Vertical Slice (finish the prototype into a real vertical slice):**
- Combat feel: true 3-hit claw combo, charged heavy slam with AoE, spirit dash with i-frames, timed counter, hit-stop, poise/stagger, lock-on or robust click-to-move target handling.
- Rune magic depth: all 6 runes (Storm, Frost, Wind, Spirit, Blood, Forbidden) with distinct VFX/SFX, cooldowns, resource costs, combos/status effects, and the "target-only cast" mode.
- Enemy roster from `Enemy_Bestiary.md`: corrupted beasts, rune-mutated, frost giants, sand wraiths, guardians, plus elites; a real boss fight (phases, telegraphs, arena mechanics).
- Werebear ↔ human transformation as a full mechanic (stats, movesets, cost/cooldown, narrative use).
- Spirit companion + sanctuary progression, skill tree, inventory/crafting, quests and branching dialogue with real content, save/load that persists progress.
- One polished Bainovia region (Frost Peaks / Storm Valley): hand-placed set pieces, shrines, camps, secrets, proper lighting/fog/sky, audio (music/SFX/ambience), main menu + pause + settings.
- First story chapter with objective flow from start to boss.

**Later (Production, per GDD phases):**
- Phase 1 Foundation (6 mo): core mechanics, controller, basic combat, world blockout — *mostly done in prototype*.
- Phase 2 Vertical Slice (8 mo): complete combat, Bainovia region, main character model, first chapter.
- Phase 3 Production (24 mo): full world (Bainovia + Spikslia + Border), all systems, narrative, audio/music.
- Phase 4 Polish (6 mo): bug fixing, performance, final polish, marketing assets.
- Target platforms per GDD: PC, PS5, Xbox Series X/S.

## 7. What I want from you

1. **Diagnosis + fix plan** for P0 issues 1–5, each with root cause, exact file/class/line references, and minimal-diff patches (full code blocks).
2. **Constraints:** stay on Unity 6000.5.6f1, Built-in RP, legacy Input Manager and `UnityEngine.UI`; do not add packages unless truly unavoidable; all scene changes must be reproducible by re-running `BainoviaSceneBuilder.FullBuild` in batchmode (don't rely on hand-editing the `.unity` file); don't regress existing HUD/dialogue wiring (`WireDialogueUI` ordering is deliberate).
3. **Verification steps** after the patches: rebuild command, what to grep in `build.log` / `Player.log` to prove each fix, and what to look for in a fresh screenshot.
4. **Roadmap:** turn section 6 into a sequenced milestone table (2-week chunks, each with acceptance criteria and which files/systems it touches), flagging the riskiest items first.
5. Only ask clarifying questions if something is genuinely blocking; otherwise make reasonable assumptions and proceed.
