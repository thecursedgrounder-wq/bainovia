# BAINOVIA — Project State Report

**Date:** December 21, 2026
**Engine:** Unity 6 (6000.7.1f1)
**Project Path:** C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia\bainovia-unity
**Git Branch:** master (1 commit ahead of origin)
**Last Build:** Succeeded (BAINOVIA BUILD SUCCEEDED)

---

## 1. Project Overview

Bainovia is a single-player action RPG prototype built in Unity 6. It uses a League of Legends-inspired design. The player controls a Storm Guardian hero with rune magic. Enemies include Frost Brute, Ancient Spirit, Rune Stalker, Thunder Wolf, Alpha Wolf (boss), and Spiks Champion (lion).

The game has a full scene builder (BainoviaSceneBuilder.cs, 4103 lines) that procedurally builds the entire scene including terrain, decor, enemies, UI, lighting, and VFX.

---

## 2. Directory Tree (bainovia-unity, excluding Library/Temp)

bainovia-unity/
  Assets/
    Animations/ (Player/WerebearRunCycle.FBX + RPG/ 10 FBX clips)
    Animators/ (9 .controller files + 2 .asset avatars)
    Editor/ (BainoviaSceneBuilder.cs, BainoviaScreenshot.cs, CheckCharacterMotion.cs, SceneTools/)
    Generated/ (SnowDrift.png, SnowGround.png, SnowTerrainData.asset, SnowTerrainLayer.terrainlayer, SnowTerrainMaterial.mat)
    Models/
      decor/ (25 GLB: arch, barrel, campfire, column, flower, grass, log_stack, rock, shrine, statue, tent, torch, tree)
      enemies/ (6 FBX + textures: alpha_wolf, ancient_spirit, frost_brute, rune_stalker, spiks_lion, thunder_wolf)
      kaykit/ (barbarian, coin, knight, mage, pillar, skeleton_rogue)
      kenney/ (bear, wolf)
      local/ (medieval_houses gltf + textures, attribution files)
    Resources/UI/ (RoundedFrame.png, RoundedPanel.png)
    Scenes/ (BainoviaPrototype.unity)
    Scripts/ (36 C# files)
    Shaders/ (BainoviaGrade.shader)
  Builds/Windows/ (Bainovia.exe + data)
  Logs/ (many log files)
  Packages/ (manifest.json, packages-lock.json)
  ProjectSettings/ (Unity project settings)
  SceneLayoutRef/ (4 PNG reference images)
  UserSettings/

---

## 3. Scripts (36 files in Assets/Scripts/)

BainoviaCharacterController.cs - Main player controller (movement, combat, health, death/respawn, second wind)
BainoviaEnemyProbe.cs - Enemy probe/debug tool
BainoviaPostFX.cs - Post-processing (vignette, contrast, saturation, grain)
BainoviaRunProbe.cs - Run probe/debug tool
BossAI.cs - Boss AI (Alpha Wolf, 3 phases)
CameraController.cs - Follow camera
CombatFX.cs - Combat visual effects
CombatSystem.cs - Combat system
CraftingStationInteractable.cs - Crafting station interaction
DialogueSystem.cs - Dialogue system
EnemyAI.cs - Enemy AI (movement, attack, health, death)
EnemyHealthBar.cs - Enemy health bar UI
EnemyStatus.cs - Enemy status effects
FactionSystem.cs - Faction system
GameMenuUI.cs - Game menu UI
GameSaveSystem.cs - Save/load system
GameUI.cs - Game UI (HUD)
Health.cs - Health component
HitStop.cs - Hit stop effect
Interactable.cs - Base interactable
InteractionSystem.cs - Interaction system
InventorySystem.cs - Inventory and gold system
ItemPickupInteractable.cs - Item pickup
NPCInteractable.cs - NPC interaction
PlayerController.cs - Simple player controller (legacy)
PrototypeNavMeshBaker.cs - NavMesh baking
QuestGiverInteractable.cs - Quest giver
QuestSystem.cs - Quest system
RuneMagicSystem.cs - Rune magic system
SkillTreeSystem.cs - Skill tree
SpiritCompanionSystem.cs - Spirit companion
SpiritSanctuary.cs - Spirit sanctuary

---

## 4. Animation Status

Enemies with FBX models and animation clips:
- alpha_wolf.fbx - boss, has animations
- ancient_spirit.fbx - has animations
- frost_brute.fbx - has animations (Idle, Walk, Run, Attack, Stunned, Death)
- rune_stalker.fbx - has animations
- spiks_lion.fbx - has animations (Idle, Walk, Run, Swipe, Hit, Stun, Death)
- thunder_wolf.fbx - has animations

Animation clip names:
- Frost Brute: frost_brute_armature|Idle/Walk/Run/Attack/Stunned/Death
- Ancient Spirit: ancient_spirit_armature|Idle/Walk/Cast/Death

Animation issues:
- Retarget script had a bug: read empty.rotation_euler in QUATERNION mode. Fixed by copying empty.rotation_quaternion onto pose bones.
- Result: 19/23 bones now rotate for Frost Brute.
- Ancient Spirit uses euler with real rotations - different bug, left untouched.
- FBX export must use use_mesh_modifiers=False to preserve skin weights.
- Mesh holes come from fragmentation (loose parts / open boundary edges), not skin weights.

Animators:
- PlayerAnimator.controller
- EnemyAnimator.controller (generic)
- AlphaWolfAnimator.controller
- AncientSpiritAnimator.controller
- FrostBruteAnimator.controller
- RuneStalkerAnimator.controller
- SpiksAnimator.controller + SpiksGenericAvatar.asset
- ThunderWolfAnimator.controller
- WerebearAnimator.controller + WerebearGenericAvatar.asset + WerebearRetopoAvatar.asset

---

## 5. Broken Textures

Untracked texture files (frost_brute):
- bainovia-unity/Assets/Models/enemies/frost_brute_albedo.png (untracked)
- bainovia-unity/Assets/Models/enemies/frost_brute_normal.png (untracked)
- bainovia-unity/Assets/Models/enemies/frost_brute_roughness.png (untracked)

These were generated during AccuRIG re-export and are not committed. They need verification.

Meta file changes:
- SnowDrift.png.meta (modified)
- SnowGround.png.meta (modified)
- RoundedFrame.png.meta (modified)
- RoundedPanel.png.meta (modified)

Missing texture issue:
- Frost Brute textures (albedo, normal, roughness) are untracked and may not be properly wired in the scene.
- Other enemies (alpha_wolf, ancient_spirit, rune_stalker, spiks_lion, thunder_wolf) have their textures committed.

---

## 6. Game State (Current)

What works:
- Scene builds successfully (BAINOVIA BUILD SUCCEEDED)
- Game runs without crashes
- Player can move, attack, take damage
- Enemies detect, chase, and attack player
- Enemies deal damage (Frost Brute: 14 dmg, Ancient Spirit: 25 dmg, Rune Stalker: 12 dmg)
- Death and respawn system (Phase 5 implemented)
  - Lose 20% of unspent Spirit Gold on death
  - Keep Essence (XP) on death
  - Respawn timer scales with deaths, caps at 45s
  - Second wind buff after 2 consecutive deaths (+10% damage and healing)
- Boss AI (Alpha Wolf, 3 phases)
- Combat system with light/heavy attacks
- Rune magic system
- Inventory and gold system
- Skill tree system
- Quest system
- Dialogue system
- Faction system
- Spirit companion system
- Game UI (HUD, health bars, rune attunement)
- Game menu UI
- Save/load system
- NavMesh navigation
- Post-processing (vignette, contrast, saturation, grain)
- Atmosphere (aurora, snowfall, campfire, ground mist)
- Terrain with crags, trees, rocks, village, shrine, camp

Recent changes (this session):
1. Brightened lighting: moon 1.25 to 2.0, fill 0.28 to 0.6, ambient 0.038/0.055/0.105 to 0.15/0.18/0.25
2. Reduced fog: density 0.0125 to 0.006, color brightened
3. Camera clear color: 0.018/0.030/0.060 to 0.08/0.10/0.16
4. Post FX: vignette 0.68 to 0.35, contrast 1.22 to 1.1, saturation 0.92 to 1.1
5. Taller mountains: crag count 14 to 18, radius 48-94 to 38-68, height 16-31 to 24-44
6. Cleaned EnemyAI.cs (removed debug code and DieAfterCastDebug)

Known issues:
- Game is still low-poly (GLB models, not high-fidelity)
- Frost Brute textures are untracked (may not be wired)
- Ancient Spirit animation bug not fixed (uses euler rotations)
- Mesh holes in some enemy models (fragmentation issue)
- No multiplayer (by design, single-player only)
- Many plan phases not yet implemented (46 of 51 phases are documentation only)

---

## 7. Plans (Implementation Plan - 51 Phases)

The implementation plan doc has 51 phases. Only Phase 5 (Death and Respawn) is implemented. The rest are documented but not built.

Key unimplemented phases:
- Phase 1: Player kit (Storm Guardian abilities Q/W/E/R)
- Phase 2: Enemy kits (detailed abilities per enemy type)
- Phase 3: Progression (Essence/XP, levels, skill points)
- Phase 4: Items and runes (hub shop, item components)
- Phase 6: Packs and bosses (pack spawner, elite packs)
- Phase 7: Clarity pass (telegraphs, hitboxes, color coding)
- Phases 8-51: Vision, neutral camps, summoner spells,
map objectives, minions, communication, cosmetics, stats, epic monsters, recall, bounty, loadout, roles, roaming, split push, training, passive gold, power spikes, matchups, combos, CC, damage types, healing, shields, mobility, audio, UI, tutorial, accessibility, performance, modding, live ops, mastery, loot, battle pass, profile, leaderboards, honor, chromas, events, visual target (Dreamloop)

---

## 8. Dreamloop Visual Target

Dreamloop is used to create an accurate visual representation of the end goal. Constant screenshots are taken and used as reference for development.

Generated target image: snowy mountainous scene with aurora borealis, stone castles, pine forests, Storm Guardian vs Alpha Wolf boss fight, dramatic lightning effects.

The game currently does NOT match this target - it is low-poly and dark. The recent lighting and terrain changes are steps toward matching.

---

## 9. Git Status

Modified files (unstaged):
- bainovia-unity/Assets/Animators/*.controller (5 files)
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/Generated/* (meta + assets)
- bainovia-unity/Assets/Resources/* (meta)
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Scripts/BainoviaCharacterController.cs
- bainovia-unity/Assets/Scripts/BossAI.cs
- bainovia-unity/Assets/Scripts/EnemyAI.cs
- bainovia-unity/Packages/manifest.json + packages-lock.json
- bainovia-unity/ProjectSettings/* (multiple)

Untracked files:
- 02_Art_Assets/Enemies/* (converted FBXs and GLBs)
- bainovia-unity/Assets/Animators/AlphaWolfAnimator.controller
- bainovia-unity/Assets/Animators/RuneStalkerAnimator.controller
- bainovia-unity/Assets/Models/enemies/frost_brute_*.png (3 textures)
- bainovia-unity/Assets/Scripts/BainoviaEnemyProbe.cs
- bainovia-unity/ProjectSettings/PackageManagerSettings.asset
- bainovia-unity/ProjectSettings/UIToolkitProjectSettings.asset
- inspect_out/

Last commit: f089e51 "Rig enemy FBXs in AccuRIG and clean EnemyAI debug code"

---

## 10. Build and Run

Build command:
"C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe" -batchmode -quit -projectPath "C:/Users/ismai/OneDrive/Documents/ChatGPT/bainovia/bainovia-unity" -executeMethod BainoviaSceneBuilder.FullBuild -logFile "unity_build.log"

Run command:
bainovia-unity/Builds/Windows/Bainovia.exe

Player log:
%USERPROFILE%\AppData\LocalLow\DefaultCompany\bainovia-unity\Player.log

Screenshots taken this session:
- game_screenshot.png (original, dark)
- game_screenshot2.png (brighter)
- shot_5.png, shot_15.png, shot_25.png (gameplay at different times)
- shot_terrain.png (after terrain changes)
- dreamloop_target.jpg (Dreamloop generated target)

---

## 11. Key Paths

| Item | Path |
|------|------|
| Project root | C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia |
| Unity project | C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia\bainovia-unity |
| Scene builder | bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs |
| Player controller | bainovia-unity/Assets/Scripts/BainoviaCharacterController.cs |
| Enemy AI | bainovia-unity/Assets/Scripts/EnemyAI.cs |
| Boss AI | bainovia-unity/Assets/Scripts/BossAI.cs |
| Build output | bainovia-unity/Builds/Windows/Bainovia.exe |
| Unity editor | C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe |
| Blender | C:/Users/ismai/AppData/Local/Temp/blender_port/blender-4.5.9-windows-x64/blender.exe |
| Design plan | Bainovia_LoL_Design_Plan.md |
| Implementation plan | Cloud artifact (Bainovia Implementation Plan) |
| This report | Bainovia_State_Report.md |

---

## 12. Open Questions / Next Steps

1. Should the frost_brute textures be committed or regenerated?
2. Should Ancient Spirit animation bug be fixed?
3. Which of the 50 unimplemented phases should be built next?
4. Should the game visuals be further improved to match the Dreamloop target?
5. Should the untracked 02_Art_Assets files be cleaned up or committed?
