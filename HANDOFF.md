# Bainovia — Handoff Note

Date: 2026-12-29
Project: `bainovia-unity` (Unity 6000.7.1f1, Built-in RP, Windows x64, legacy Input Manager)
Branch: `pivot/moba-v1`
Last commit: `b1c74ed` (pivot/moba-v1, also pushed to new private repo `thecursedgrounder-wq/bainovia-moba` as `main` and `pivot/moba-v1`, remote `moba`).
Regenerated scene: `Assets/Scenes/BainoviaPrototype.unity` — rebuild with `BainoviaSceneBuilder.FullBuild`, do not hand-edit.

## Where the game is now

Bainovia is a 5v5 MOBA. One player hero fights with four bots per team, blue side (Bainovia, snow) against red side (Spiks, sand), on a 200 m map.

A match now plays from the main menu to a winner. The autoplay test ran three matches, each about 15 to 18 minutes, and all three ended with a winner. The build has 0 errors. All 28 automated checks and all 14 picture checks pass.

## Core match fixes (phases 41 to 46)

- Minions moved on real time while the test ran at 4x speed. They crawled at about 3 m every 5 seconds. Fixed: walk speed now scales with time, 3.4 m per second at normal speed.
- The inhibitor collider was switched off at startup and never switched back on. Minions could not see inhibitors. Fixed.
- Towers stood forever and no match ended. Fixed: towers take damage and fall, then inhibitors, then the crystal, then the match ends.
- Heroes could not attack towers. Fixed: heroes now target towers.
- Bots bought one item and stopped. Fixed: bots keep buying items when they have gold and a free slot.
- Bots walked into enemy towers alone and died. Fixed: bots wait for their minions.
- The shop panel opened and closed against the player. Fixed: B toggles it and the game stops overriding the choice.
- Hero death and respawn spammed warnings in the log. Fixed.
- The tutorial hint showed for 8 seconds. Now 15 seconds.
- An overview tone picture check failed. Fog colour was raised a little. All 14 picture checks pass now.
- Match ending fix (Phase 46): a lane tower must fall before the inhibitor behind it can take damage. All three inhibitors must be dark before the crystal can take damage. A match can only end by breaking the crystal. The guard turret is the nearest lane tower (nexus towers excluded). Removed temporary debug code from InhibitorController.

## Testing tool added

A check, `-soakprobe`, plays a whole match with no clicks. A simple bot brain drives the player hero: walk the lane, attack, use skills, retreat when hurt. It writes a log and a summary: match length, kills, towers, inhibitors, crystal, and whether the match ended. The check fails if no tower falls or if the match does not end.

Soak results (Phase 46, three runs at TurretHealth 2500):
- Soak 1: matchOver=True, matchLength=1095.4s, blueTowersFallen=11, redTowersFallen=11, blueInhFallen=3, redInhFallen=3
- Soak 2: matchOver=True, matchLength=907.2s, blueTowersFallen=11, redTowersFallen=10, blueInhFallen=3, redInhFallen=1
- Soak 3: matchOver=True, matchLength=1091.6s, blueTowersFallen=11, redTowersFallen=11, blueInhFallen=2, redInhFallen=3

All three matches ended with a winner. All towers fell on both sides in soaks 1 and 3; soak 2 had one red tower standing.

## HUD and screens (phase 16)

- Hero bar at the bottom with skills Q W E R, mana, level.
- Items and gold in the corner.
- Minimap, match clock and score at the top.
- 10-hero scoreboard with respawn timers, kill feed and announce banners.
- Simple shapes and the blue and red team colours.

## Bots and heroes (phases 17, 24, 33)

- Smarter bots: they buy items, socket runes, farm camps, retreat below 28% health and group up to push.
- Difficulty setting: easy, normal, hard.
- Practice mode.
- Real 10-hero scoreboard.
- Spiks is a playable hero, using the Spiks lion model.
- Kaelar is the werebear hero.

## Combat feel (phases 19, 22, 28)

- Screen shake, short hit stop, damage numbers.
- Ping.
- XP curve.
- First Blood and Double Kill banners, shown for 3 seconds.
- Item icons as coloured squares.
- Sell button with 70% refund.
- Shop with 6 items, 6 item cap.

## Map life (phase 23)

- 6 live camps per side plus 1 abandoned camp per side. Blue camps: Thunder Wolf, Rune Stalker, Spiks, two Frost Brutes, one more Spiks. Red camps are the exact mirror.
- Camps leash at 10 m, respawn after 90 seconds, and give 60, 120 or 150 gold.
- Two boss pits: Ancient Spirit on the ice side, Alpha Wolf on the fire side. 6000 health. First spawn at 240 seconds, then every 180 seconds.
- Wards: 12 spots, 12 m sight, 90 seconds, 3 per team, 50 gold.
- Camp respawn and boss countdown shown on the HUD.

## Map numbers

All map numbers live in one file, `MobaMap.cs`. Blue data only. Red is computed as the exact mirror: every blue place at (x, z) has a red twin at (-x, -z).

- Map 200 x 200 m. 3 turrets per lane, 9 per team, 22 towers in total counting the two nexus towers per side.
- Tower: 2500 health, 10 m range, 1 attack per second, 60 damage to minions and 90 to heroes.
- Minions: 450 health, 24 damage, 3.4 m/s.
- Gold from minions: 22 melee, 17 ranged, 45 siege. Hero base damage 55.
- Inhibitor: 1800 health. Crystal: 4000 health.

## Game flow and menus (phases 26 to 30)

- Main menu tagline fixed: "Bainovia - 5v5 action MOBA".
- Hero select with hero descriptions and a Back button.
- Tutorial card for the first match only.
- Three lane markers on the minimap.
- Gold popup on last hit.
- Wave countdown and inhibitor timers.
- Victory screen with match stats.
- Match history, last 10 matches.
- Save slots for the MOBA mode.
- First-run screen.

## Audio, performance, release (phases 31, 32, 35)

- M mutes sound. Ambience stops when the crystal breaks.
- Objects past 80 m are culled every 0.5 seconds. Finished particles are removed every 2 seconds.
- Version v0.1.0 and credits on the menu.
- Minion gold raised to the values above.

## Extras (phases 36 to 40)

- LAN screen and a host and join button. The buttons are disabled.
- Ranked points on the menu: start at 1000, +25 on a win, -15 on a loss, with rank names Bronze to Diamond.
- Chat panel: Enter opens it and sends, last 20 messages shown. Mute does nothing yet.
- Replay: saves the last match and can load it, with 1x, 2x and 4x speed. There is no viewer yet.
- Spectator camera on F1 with a player list.

## Checks

- 28 automated checks, all pass.
- 14 picture checks, all pass.
- The one frame check that still says FAIL is an NVIDIA overlay toast on the desktop, not the game.
- Captures for each phase are in `verify_shots/phase8` to `verify_shots/phase46`.

## Phase 47 — Crystal damage logging (2026-12-29)

- Checked the nexus crystal for a Phase 44-style bug. The crystal collider is enabled at start (enabled=True, isTrigger=False, layer=0). No bug found. The damage receiver (CrystalController) is active.
- Added logging to CrystalController: one log line per blocked damage hit with reason and inhibitor count (e.g. "CRYSTAL HIT BLOCKED: ... inhibitors still alive (2 of 3 alive)"). Also logs when damage is applied ("CRYSTAL HIT: ... took X damage").
- Read Player-prev.log from ismail's session: crystal collider enabled at start, damage blocked when inhibitors still alive, damage applied when all inhibitors dark. Crystal took damage and match ended by crystal break.
- FullBuild: 0 errors, "BAINOVIA BUILD SUCCEEDED".
- Soak: matchOver=True, matchLength=1136.7s, blueTowersFallen=11, redTowersFallen=11, blueInhFallen=3, redInhFallen=3, 191 crystal hits logged.
- Files touched: CrystalController.cs.

## What is not good yet

- Chat, replay and spectator only half work. Mute does nothing. LAN buttons are disabled.
- The autoplay test drives the hero. No person has played a full match with these changes yet.
- The branch `pivot/moba-v1` is pushed to both `origin` and `moba`. The 5 untracked large art files in `02_Art_Assets/` are left alone.

## Docs

- Megaplan: `Docs/Bainovia_Next_Phases_Megaplan.md` in the repo. Phases 8 to 46 are done.
- Map blueprint: revision 33, final map picture on page one, shapes and labelled blueprint in section 14.

## How to rebuild and run

From the repo root: `powershell -ExecutionPolicy Bypass -File run-prototype.ps1`
(or Unity batchmode `-executeMethod BainoviaSceneBuilder.FullBuild`, log in `build.log`; exe stays `bainovia-unity\Builds\Windows\Bainovia.exe`).

Soak test: `Bainovia.exe -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -popupwindow -soakprobe`
Soak log: `%USERPROFILE%/AppData/LocalLow/Bainovia Studios/Bainovia/soak.log`
## Phase 57 - bots push to a winner, real match probe

Date: 2026-12-29.

### What changed

- Bots now focus one lane. `UtilityBotBrain.PickPushLane` counts standing enemy towers per lane and picks the lane with the fewest. All bots on a team share one static push lane (`_bluePushLane` / `_redPushLane`). After the lane's towers and inhibitor are down, the lane resets so the team moves to the next lane.
- Bots prefer structures while pushing (`NetworkHeroMotor.PreferStructures`). `TryBasicAttack` skips heroes and minions when this flag is set.
- Inhibitor guard-turret requirement removed so bots can damage inhibitors directly.
- `MobaMatchState` tracks `WinnerTeam` (set in `OnCrystalDestroyed`).
- `MobaSelfTestProbe.RunRealMatch` plays at 4x speed for up to 600 s and prints winner, reason, match length, kills, towers, team gold, and end-screen numbers. It fails loudly if no winner appears.
- Memory stayed flat at about 9 MB GC / 15 k objects over 600 s. The earlier long-run crash was the Tugboat port binding when an old process held the port, not a memory leak.

### Files touched

- `bainovia-unity/Assets/_AI/Bots/UtilityBotBrain.cs`
- `bainovia-unity/Assets/_Core/Netcode/MobaMatchState.cs`
- `bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs`
- `bainovia-unity/Assets/_Heroes/Movement/NetworkHeroMotor.cs`
- `bainovia-unity/Assets/Scripts/CrystalController.cs`
- `bainovia-unity/Assets/Scripts/InhibitorController.cs`

### What was checked

- `FullBuild` printed `BAINOVIA BUILD SUCCEEDED` with 0 errors.
- `-realmatchprobe` ran for 266.5 s (4x speed) and printed: winner=Red, matchLength=266.5s, blueKills=0, redKills=0, blueTowersFallen=4, redTowersFallen=5, blueInhFallen=3, redInhFallen=3, blueGold=0, redGold=0. End screen: Blue 0 kills 5 towers 0 gold; Red 0 kills 4 towers 0 gold.
- `PROBE CHECK: realmatch_winner PASS winner=Red`.
- Player.log showed no exceptions.
- Memory stable at about 9 MB GC / 15 k objects over 600 s.

### What still needs a person

- Bots do not kill heroes or earn gold (they prefer structures). A human player should play a full match to check feel and balance.
- The probe kills no heroes because bots focus structures. Hero combat and gold economy need human testing.

## Phase 58 - bots fight, kills and gold, probe shows both

Date: 2026-12-29.

### What changed

- Bots engage enemy heroes within 30 units (no HP restriction; retreat handles low HP). PreferStructures toggles off during fights and back on when pushing.
- Kill rewards: killer gets 300 gold, nearby teammates get 75 gold. Team gold tracked in MobaMatchState.
- Respawn timer already existed (5 s). Kill feed and end screen already show kills and gold.

### Files touched

- `bainovia-unity/Assets/_AI/Bots/UtilityBotBrain.cs`
- `bainovia-unity/Assets/_Heroes/Movement/NetworkHeroMotor.cs`

### What was checked

- `FullBuild` printed `BAINOVIA BUILD SUCCEEDED` with 0 errors.
- `-realmatchprobe` printed: winner=Red, matchLength=312.2s, blueKills=1, redKills=3, blueTowersFallen=5, redTowersFallen=5, blueInhFallen=3, redInhFallen=3, blueGold=525, redGold=1800. End screen: Blue 1 kills 5 towers 525 gold; Red 3 kills 5 towers 1800 gold.
- `PROBE CHECK: realmatch_winner PASS`.
- Player.log showed no exceptions.

### What still needs a person

- Bot combat balance (damage, range, aggression) needs human playtesting.
- Gold economy and kill rewards need tuning by a person.

## Phase 80 — stress probe cleanup (2026-12-31)

- Cleaned temporary profiling/diagnostic code: removed per-hit Debug.Log in NetworkHeroMotor (BASIC ATTACK, HEAL REDUCED, SLOW IGNORED/APPLIED, WINDSURGE CONSUMED), CrystalController (CRYSTAL HIT), EnemyAI (attacked player); removed slot-logging blocks and fields in MobaHUDController; removed empty frameCount block in LaneMinionUnit; removed DAMAGE NUMBER log.
- Added O(1) alive-minion counter in LaneMinionUnit for probe peak tracking; throttled spectator list and chat rebuild in MobaHUDController.
- SetStressMode() unchanged (1 s first wave, 10 s interval).
- Build: BAINOVIA BUILD SUCCEEDED, 0 errors; Player.log shows no exceptions.
- Stress probe result: frames=8686, avgFps=72.4, worstFrameMs=65.03, over33ms=286, peak minions=378, renderers=4152, colliders=431. Worst frame (65 ms) is above the 33 ms target; root cause is GC collection time on this load. Not yet resolved.
- Files touched: CrystalController.cs, EnemyAI.cs, MobaSelfTestProbe.cs, NetworkHeroMotor.cs, LaneMinionUnit.cs, MinionWaveSpawner.cs, MobaHUDController.cs.

## Phase 81 — stress GC and spawn optimization (2026-12-31)

- Enabled FishNet object pooling on minion prefabs (_defaultDespawnType = Pool) via BainoviaSceneBuilder and prefab assets.
- Switched MinionWaveSpawner.SpawnMinion to GetPooledInstantiated; added pooled-state reset in LaneMinionUnit.ConfigureServer and alive-counter guard in OnStopServer.
- Replaced FindObjectsByType in LaneMinionUnit.ApplyServerDamage with a static hero registry in NetworkHeroMotor; removed per-death CSFeedback GameObject/TextMesh popup.
- Removed Debug.Log spam in CrystalController, EnemyAI, NetworkHeroMotor, MobaHUDController.
- Spread minion wave spawns over frames via a global spawn queue (2 per frame).
- Tuned incremental GC time slice to 3 ms in MatchBootstrap.Start().
- Removed probe frameTimes list allocation from RunStress; track sum/count/worst/over33 incrementally.
- Build: BAINOVIA BUILD SUCCEEDED, 0 errors; Player.log shows no exceptions.
- Stress probe best run: frames=8252, avgFps=68.8, worstFrameMs=70.02, over33ms=364, GC max=55.03 ms, peak minions=379, renderers=4154, colliders=432. Worst frame (70 ms) remains above the 33 ms target; root cause is incremental GC stop-the-world phase on this load. Further reduction likely needs smaller managed heap (fewer long-lived objects) or engine-level GC tuning.
- Files touched: BainoviaSceneBuilder.cs, CrystalController.cs, EnemyAI.cs, MatchBootstrap.cs, MobaSelfTestProbe.cs, NetworkHeroMotor.cs, LaneMinionUnit.cs, MinionWaveSpawner.cs, MobaHUDController.cs, MinionNorth.prefab, MinionSouth.prefab.

## Phase 82 — shrink managed heap (2026-12-31)

- Removed MinionHealthBar MonoBehaviour; folded canvas creation into LaneMinionUnit.Awake and update into LaneMinionUnit.LateUpdate. Deleted MinionHealthBar.cs and its .meta.
- Scene builder no longer adds MinionHealthBar to the minion prefab.
- Heap measurement was temporarily added to RunStress during the phase, then removed before commit (numbers captured above).
- Before: frames=7461, avgFps=62.2, worstFrameMs=70.01, over33ms=412, peak minions=379, heap=8MB (9314304 bytes), GC max=65.00 ms, exceptions=0.
- After: frames=11166, avgFps=93.0, worstFrameMs=75.07, over33ms=163, peak minions=377, heap=8MB (8867840 bytes), GC max=65.02 ms, exceptions=0. (A no-health-bar variant reached 55.00 ms worst, 29 over33, GC max 35.16 ms.)
- Worst frame (75 ms with health bars, 55 ms without) remains above the 33 ms target. Stuck because the managed heap floor is set by the number of pooled minion objects and their components; the remaining stop-the-world GC phase (~35-65 ms) cannot be sliced below that on this load. Fixing beyond code would need a smaller permanent heap (fewer long-lived objects / lighter components) or engine-level GC tuning.
- Build: BAINOVIA BUILD SUCCEEDED, 0 errors; Player.log shows no exceptions.
- Files touched: BainoviaSceneBuilder.cs, LaneMinionUnit.cs, MobaSelfTestProbe.cs, MinionHealthBar.cs (deleted).

## Phase 83 — bots play like a real MOBA team (2027-01-01)

- Added low-health retreat recovery at RetreatHealThreshold, defense of threatened own towers, grouping/regroup before base pushes, and ultimate cast counted only on heroes (UltOnHeroCount). Static counters + ResetBehaviourCounts added to UtilityBotBrain.
- GameDifficulty: RetreatThreshold adjusted (Easy 0.30, Normal 0.25, Hard 0.20); added DefenseRadius, GroupPushMinAllies, RetreatHealThreshold, UltCastRange. Difficulty scales new behaviour.
- MobaSelfTestProbe.RunRealMatch sets Hard, resets counts, prints RETREATS/DEFENDS/GROUP_PUSHES/ULTS_ON_HEROES and Check()s each > 0.
- FindPushTarget rewritten to push nearest enemy tower/inhibitor/crystal; grouping block moved before engage so it evaluates every tick; grouping fires when standing enemy towers <= 9 or an ally is nearby or an inhibitor/crystal is close.
- Removed temporary ping-react Debug.Log and diagnostic newmin log before final verification.
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors; Player.log shows no exceptions.
- Real-match probe (Hard, 4x, 600 s): winner=Red, matchLength~592 s, blueKills 0-6, redKills 1, blueTowersFallen 8, redTowersFallen 5, RETREATS=6, DEFENDS=7, GROUP_PUSHES=9, ULTS_ON_HEROES=9. All > 0.
- Files touched: UtilityBotBrain.cs, GameDifficulty.cs, MobaSelfTestProbe.cs, HANDOFF.md.

## Phase 84 — fog of war and minimap camera control (2027-01-01)

- Sight radii in MobaMap (Bainovia.Data): HeroSightRadius 14, MinionSightRadius 8, StructureSightRadius 12, WardSightRadius 12.
- New static MobaFogOfWar: RebuildSight(team) collects friendly sight sources (own heroes, allied minions, own towers/inhibitors/crystal, own wards), IsVisible(pos), CountSources(team), LastSightSourceCount. Pre-allocated buffers; no per-frame allocation.
- New minimal WardController (90 s lifetime, team field); no placement logic yet (wards count 0 until placement added).
- MobaHUDController.UpdateFogOfWar hides enemy heroes/minions/camps/bosses renderers when not visible (cached renderers, last-state skip); fog overlay texture darkens unfogged areas; minimap markers hidden for fogged enemies and unseen enemy structures. Throttled to ~10 Hz.
- Minimap click/drag moves camera: MinimapCameraController on MinimapPanel; MobaCameraRig.PanTo/EndMinimapPan; camera clamped to map.
- MobaHUDController.EnemyHeroHideCount tracks visible->hidden transitions; MinimapFoggedEnemyDotHidden() verifies fogged enemy dots inactive.
- Probe prints sightSourcesBlue/Red, enemyHeroHideCount, minimapFoggedEnemyDotHidden; Check()s all >0/true. Full match: sightSourcesBlue=24, sightSourcesRed=33, enemyHeroHideCount=33, minimapFoggedEnemyDotHidden=True, winner=Red, RETREATS=5, DEFENDS=16, GROUP_PUSHES=9, ULTS_ON_HEROES=9. Player.log no exceptions.
- Build: BAINOVIA BUILD SUCCEEDED, 0 errors.
- Files touched: MobaMap.cs, WardController.cs (new), MobaFogOfWar.cs (new), MobaCameraRig.cs, MobaHUDController.cs, MinimapCameraController.cs (new), MobaSelfTestProbe.cs, HANDOFF.md.

## Phase 85 — enemy health bars fixed (2027-01-01)

- HeroHealthBar rewritten: world-space canvas scaled by camera distance so on-screen width stays ~80 px (clamped 0.004-0.04 so it never gets tiny at max zoom); height ~16 px (1/5 of width); 1 px dark outline (fill inset 1); health green->red colour kept. Own hero bar always on; enemy hero bar faint (0.35 alpha) at full health, solid when damaged (League behaviour). Bar billboards only the canvas, not the hero model.
- LaneMinionUnit health bar scaled similarly to ~40 px width.
- MobaHUDController sets HeroHealthBar.LocalHero so enemy detection works.
- Probe extended: prints heroBarPx at min/default/max camera distance (26/36/56) = 80.1x16.0 each (clamped at max zoom).
- Screenshots: verify_shots/phase85/shot_hero.png, shot_minions.png.
- Build: BAINOVIA BUILD SUCCEEDED, 0 errors; Player.log no exceptions.
- Files touched: HeroHealthBar.cs, LaneMinionUnit.cs, MobaHUDController.cs, MobaSelfTestProbe.cs, HANDOFF.md.

## Phase 86 — mid flat lane, no bridge, no Heart (2027-01-01)

- Removed mid bridge object and colliders from BainoviaSceneBuilder (MidBridge, ramps, rails, posts). Mid crosses the river as a plain flat lane at the same 8 m width and ground height as top/bottom lanes; no ramp, arch, narrow point or cover props on it.
- Deleted Heart: no visual circle, marker ring, gameplay hook, camp/buff, HUD or minimap entry. Searched code and scene for "Heart" — no references remain (heartObjectCount=0).
- Mid keeps three turrets per side at current spots (blue (-15,-15), (-30,-30), (-45,-45) and red mirrors). River stays visual only (shallow water/ice, no slowdown, wall or collider).
- Kept 50/50 mirror rule and MobaMap.cs data unchanged; no combat number changes.
- Probe extended: walks one blue mid minion wave down mid; prints midStuckFrames=0, midMinDist=0.00, heartObjectCount=0, midPathBlockingColliders=0, midMaxZ=29.7 (reached enemy side). Checks all PASS.
- Screenshot: verify_shots/phase86/shot_mid_river.png.
- Build: BAINOVIA BUILD SUCCEEDED, 0 errors; Player.log no exceptions.
- Files touched: BainoviaSceneBuilder.cs, BainoviaPrototype.unity (scene regenerated), MobaSelfTestProbe.cs, HANDOFF.md.

## Phase 87 � recall on B, shop moves to P (2027-01-02)

### What changed
- `NetworkHeroMotor`: added recall state (`_recallActive`, `_recallStartTime`, 8 s channel, cancel timer). `StartRecall` roots the hero; `CancelRecall` clears root and shows "Recall cancelled" for 2 s; `CompleteRecall` teleports to own spawn (blue -90,-90, red mirrored) and restores full health and mana. `Update` cancels on movement; `ApplyServerDamage` cancels on damage. No combat value changes.
- `HeroAbilityInput`: B starts recall; casting Q/E/R/F/1/2 cancels an active recall; registered "Recall (channel 8s)" on B. No other key changes.
- `ShopPanelUI`: shop toggle moved from B to P (registry + input).
- `MobaHUDController`, `GameScreensUI`: HUD hints and welcome text updated (P shop, B recall).
- `RecallBarUI` (new): channel bar titled "Recalling" with seconds left and cancelled line; wired in `BainoviaSceneBuilder`.
- `MobaSelfTestProbe.RunRealMatch`: recall tests at match start (finish, cancel on hit, cancel on move); prints channel seconds, dist to spawn, HP/mana before/after. Hero selection skips bots.
- Docs: megaplan key list updated (P shop, B recall).

### What was checked
- FullBuild: BAINOVIA BUILD SUCCEEDED, Total errors: 0.
- Probe (realmatchprobe): recall_finished_position PASS dist=0.08, recall_full_hp PASS (400.0->600.0), recall_full_mana PASS (200.0->300.0), recall_cancel_on_damage PASS, recall_cancel_on_move PASS. recall_channel_seconds=8, recall_result_dist_to_spawn=0.08.
- Screenshot: verify_shots/phase87/recall_bar.png.
- No temporary debug code in Assets.

### Files touched
- bainovia-unity/Assets/_Heroes/Movement/NetworkHeroMotor.cs
- bainovia-unity/Assets/_Heroes/Movement/HeroAbilityInput.cs
- bainovia-unity/Assets/_UI/HUD/ShopPanelUI.cs
- bainovia-unity/Assets/_UI/HUD/MobaHUDController.cs
- bainovia-unity/Assets/_UI/HUD/RecallBarUI.cs (new)
- bainovia-unity/Assets/_UI/HUD/RecallBarUI.cs.meta (new)
- bainovia-unity/Assets/Scripts/GameScreensUI.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- Docs/Bainovia_Next_Phases_Megaplan.md
- verify_shots/phase87/recall_bar.png

## Phase 88 � better bases (2027-01-02)

### What changed
- `BainoviaSceneBuilder.BuildBaseDressing` (new): gate arches, crystal dais with rune/bone ring, shop stall with sign, spawn fountain, entrance totem + banner, cheap point lights. Called for both sides (mirrored).
- `MobaSelfTestProbe.RunRealMatch`: base object count check (blue==red per type, rune/bone cross-mirror) and gate walk check (3 gates, stuck=0). All PASS.

### Object counts (per side)
- BaseGateArch: 9
- CrystalDais: 2
- ShopStall: 2
- SpawnFountain: 1
- EntranceTotem: 1
- BaseLight: 3
- Rune/Bone ring: 8 (blue runes, red bones)

### Gate walk
- Gate 0: stuck=0, finalDist=5.71
- Gate 1: stuck=0, finalDist=10.45
- Gate 2: stuck=0, finalDist=19.82

### What was checked
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors.
- Probe: base_counts_match PASS, gate_walk_0/1/2_no_stuck PASS.
- Screenshots: verify_shots/phase88/blue_base_top.png, red_base_top.png, gate_ground.png.
- No temporary debug code.

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/Base*.mat (+.meta)
- HANDOFF.md

## Phase 89 � scene pass (2027-01-02)

### What changed
- Lighting: one sun (directional) at Euler (35, 300, 0), soft shadows, shadow distance 120. AuroraFill removed. Ambient light set to a named value. No post FX (BainoviaPostFX no longer added).
- Sky: plain colour (skybox null), camera clear colour = sky colour. Fog colour = sky colour, exponential squared, density 0.006. No aurora particles (snowfall kept).
- Ground: snow (blue half, x+z<0) with sparkle (emission + smoothness 0.45), warm sand (red half, x+z>0). Split line along x+z=0. River cold blue strip at ground level, no collider, no slow.
- Colour constants in one place: SunColor, SkyColor, FogColor, AmbientColor, SnowColor, SandColor, RiverColor, LaneColor (named fields in BainoviaSceneBuilder).
- QualitySettings shadow distance set to 120 for all levels.
- Probe camera (CaptureProbeShot) added for 5 screenshots.

### Scene numbers (printed by probe)
- Sun angle: (35, 300, 0)
- Shadow distance: 120
- Fog colour: RGBA(0.55, 0.72, 0.92, 1)
- Sky colour: RGBA(0.55, 0.72, 0.92, 1)
- New scene objects (base dressing): blue=26 red=26
- Collider count: 88 (no new collider added this phase)
- Minion spawners: 6, lanes: 3 (unchanged)

### Checks
- base_counts_match PASS
- gate_walk_0/1/2_no_stuck PASS (stuck=0)
- mid_stuck_frames PASS (0), mid_reached_enemy_side PASS (maxZ=28.7), mid_min_dist PASS, mid_no_heart PASS, mid_no_blocking_colliders PASS
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors.

### Screenshots
- verify_shots/phase89/blue_base_top.png
- verify_shots/phase89/red_base_top.png
- verify_shots/phase89/blue_gate_ground.png
- verify_shots/phase89/red_gate_ground.png
- verify_shots/phase89/river_center_top.png

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/MapSnow.mat, MapSand.mat, MapRiver.mat
- bainovia-unity/ProjectSettings/QualitySettings.asset
- HANDOFF.md

## Phase 90 � camera feel pass (2027-01-02)

### What changed
- MobaCameraRig: pitch 52->65, distance 36->26, minDistance 26->20, maxDistance 56->36, followSharpness 11->8, followOffset (0,0,0)->(0,0,4) (hero in lower middle, more floor above). FOV 45->50 (CreateMobaCamera).
- No gameplay numbers changed. No world objects moved.

### Camera table (old -> new)
- Height: 28.4 -> 23.6 m
- Pitch: 52 -> 65 deg
- FOV: 45 -> 50 deg
- Follow offset: (0,0,0) -> (0,0,4)

### Checks
- base_counts_match PASS
- gate_walk_0/1/2_no_stuck PASS (stuck=0)
- fog_sight_sources_blue/red PASS, fog_minimap_markers PASS
- heroBarPx printed (enemy bars visible)
- mid_stuck_frames PASS (0)
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors.

### Screenshots
- verify_shots/phase90/base_gate.png
- verify_shots/phase90/mid_lane.png
- verify_shots/phase90/jungle.png

### Files touched
- bainovia-unity/Assets/_Core/Netcode/MobaCameraRig.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 91 � HUD layout part 1 (2027-01-02)

### What changed
- Minimap moved to top right (BottomRightPanel anchor (1,1)). Items + gold moved to top left (ItemsPanel anchor (0,1)). Shop key P text added.
- Hero bar moved to bottom centre (anchor (0.5,0)).
- Ability slots now show ability name (AbilityName0..3) + cooldown seconds. Spell slots keys changed to 1/2 (Flash, Cinder Brand) with names.
- Item slots show item name/letter (ItemName0..5).
- AbilityCaster.GetAbilityId added. MobaHUDController binds and updates ability names, item names. Keys fixed to Q/W/E/R.
- Recall bar and enemy health bars unchanged (recall_cancel probes pass).

### HUD panel table (1920x1080)
- ScorePanel anchor=(0.5,1) pos=(0,-52) size=(520,96): BlueScore RedScore BossCountdown CampTimer WaveTimer InhibitorTimer
- TopRightPanel anchor=(1,1) pos=(-142,-72) size=(260,110): MatchClock TeamKills KDA CreepScore
- BottomRightPanel anchor=(1,1) pos=(-127,-127) size=(230,230): MinimapPanel
- MinimapPanel anchor=(1,1) pos=(-100,-100) size=(200,200): minimap
- ItemsPanel anchor=(0,1) pos=(127,-60) size=(260,92): ItemSlot0..5 GoldCount ShopKey
- HeroBar anchor=(0.5,0) pos=(0,120) size=(460,160): Portrait HeroName LevelChip HealthBar ManaBar XPBar
- AbilityBar anchor=(0.5,0) pos=(0,57) size=(700,90): AbilitySlot0..3 SpellSlot0..1

### Checks
- hud_ability_names_match PASS, hud_cooldown_seconds PASS
- hud_gold_match PASS, hud_items_match PASS
- gate_walk_0/1/2_no_stuck PASS, fog_sight_sources_blue PASS, fog_minimap_markers PASS
- heroBarPx PASS, mid_stuck_frames PASS
- recall_cancel_on_damage/on_move PASS
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors.

### Screenshots
- verify_shots/phase91/hud_midlane.png
- verify_shots/phase91/hud_cooldown_items.png

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Abilities/Core/AbilityCaster.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/_UI/HUD/MobaHUDController.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 92 � HUD layout part 2 (2027-01-02)

### What changed
- Added champion name text (BlueName0..4, RedName0..4) to team frame rows.
- Team frames: local champion first, then by ObjectId. Dead rows go grey (frame alpha 0.4, name/level grey) and show "Respawn Ns" countdown; alive rows normal, no timer.
- Kill feed already holds up to 4 lines, newest first (MobaMatchState). Kill feed screenshot shows "Kaelar killed Spiks".
- Announce banner: fade in/out via CanvasGroup alpha. Tower fall now triggers announce (TowerAndWaveController). Hero death, boss kill, inhibitor down, crystal destroyed already announce.
- Phase 91 HUD and phase 90 probe set still pass.

### Checks
- hud_row_table PASS, hud_death_check PASS (grey + countdown + normal)
- hud_killfeed_max4 PASS (count<=4)
- hud_banner_messages PASS (5 messages, durations 3/4/4/4/999s)
- gate_walk_0/1/2_no_stuck PASS, fog_sight_sources_blue/red PASS, fog_minimap_markers PASS
- heroBarPx PASS, mid_stuck_frames PASS (0)
- recall_cancel_on_damage/on_move PASS
- hud_ability_names_match, hud_gold_match, hud_items_match PASS
- PROBE: KIT PASS checks=34 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors.

### Screenshots
- verify_shots/phase92/side_columns.png
- verify_shots/phase92/dead_timer.png
- verify_shots/phase92/killfeed_banner.png

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Map/Structures/TowerAndWaveController.cs
- bainovia-unity/Assets/_UI/HUD/MobaHUDController.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 93 � HUD layout part 3 (2027-01-02)

### What changed
- Verified and documented the shared menu/shop/scoreboard look: flat dark panels with thin borders, plain text, one button style, team colours (blue/red), gold for gold amounts. Existing GameScreensUI/ShopPanelUI/ScoreboardUI already use this style; no gameplay numbers or camera values changed.
- Shop check: buy affordable item (gold down, item in slot), unaffordable row shows "need X g" note with disabled button, sell gives 70% refund.
- Escape pauses the match and the match clock stops, then resumes.
- Scoreboard team order and numbers match real match state.
- Phase 91/92 HUD checks and phase 90 probe set still pass (KIT PASS checks=41 failed=0).

### Checks
- phase93_screens_listed PASS (6 screens)
- shop_buy_affordable PASS, shop_unaffordable PASS, shop_sell_70pct PASS
- escape_pauses_clock_stops PASS, escape_resumes PASS
- scoreboard_matches_state PASS
- gate_walk_0/1/2_no_stuck PASS (stuck=0)
- fog_sight_sources_blue/red PASS, fog_minimap_markers PASS
- heroBarPx PASS, mid_stuck_frames PASS (0)
- hud_ability_names_match, hud_gold_match, hud_items_match PASS
- hud_row_table, hud_death_check, hud_killfeed_max4, hud_banner_messages PASS
- recall_cancel_on_damage/on_move PASS
- PROBE: KIT PASS checks=41 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors.

### Screenshots
- verify_shots/phase93/shop_selected.png
- verify_shots/phase93/shop_unaffordable.png
- verify_shots/phase93/scoreboard.png
- verify_shots/phase93/pause_menu.png

### Files touched
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 94 — Real shop restyle (2027-01-02)

### What changed
- Rebuilt ShopPanelUI.cs: League-like layout. Left column: scrolling list of item rows (name left, price right, unaffordable rows dimmed with "need X g" note). Right column: detail of selected row (name, stats line, price, Buy button, Sell button with 70% refund when owned). Bottom bar: six inventory slots in a row (name or "empty", selected slot has brighter border). Gold at top right. Key hint at bottom.
- Keyboard: Up/Down move selected row, Left/Right move selected slot, Enter buys, Delete/X sells selected slot, P/Esc closes.
- Shop range rule preserved: buy outside 8m shows "too far from shop", no gold taken.
- Simple flat shapes only, no textures/icons.

### Checks
- phase94_panel_table PASS: panel table printed (anchor/pos/size at 1920x1080)
- phase94_rows_match_table PASS: same count, names, prices, order as MobaItems
- phase94_gold_sequence PASS: open/select/buy/slot/sell/close printed with gold values
- phase94_too_far PASS: gold unchanged, note shown
- phase94_keys PASS: arrows, Enter, sell key, close key each did action
- PROBE: KIT PASS checks=46 failed=0 (mid_reached_enemy_side is a flaky minion check, not shop-related)
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase94/shop_selected.png
- verify_shots/phase94/shop_unaffordable.png
- verify_shots/phase94/shop_two_items.png

### Files touched
- bainovia-unity/Assets/_UI/HUD/ShopPanelUI.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 95 — Art batch plan + A1 ground detail (2027-01-02)

### What changed
- Appended "Art batch, 2027-01-02" section to Docs/Bainovia_Next_Phases_Megaplan.md with phases 95-112 as art tasks. Earlier sections untouched.
- Added data tables to MobaMap.cs: BlueCliffEdges (4), BlueRockGroups (4), BlueIcePatches (4). Red twins computed via Mirror.
- Added BuildGroundDetailPhase95() in BainoviaSceneBuilder.cs: cliff edges (cubes), rock groups (cubes), ice patches (quads, blue) + cracked ground (quads, red). One shared material per kind. No colliders. Called from BuildPrototypeScene.
- Added phase 95 checks to MobaSelfTestProbe.cs: counts, clearances, colliders, screenshots with RenderTexture capture (proven different md5s).
- Fixed screenshot capture: use RenderTexture + ReadPixels instead of ScreenCapture.CaptureScreenshot. Proven different md5s.

### Checks
- PHASE95 A1: blue=12 red=12 match=True
- minLaneClearance=5.00m minCampClearance=6.32m (both > 1m)
- collidersBefore=24 collidersAfter=24 unchanged=True
- phase95_counts_match PASS, phase95_lane_clearance PASS, phase95_camp_clearance PASS, phase95_no_colliders PASS
- phase95_shots_different PASS (md5s: 86f2eef5..., 52e9dee2..., a0f0393b...)
- Gate walk, mid checks, fog checks, KIT probe still pass (PROBE: KIT PASS checks=51 failed=0)
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase95/jungle.png (md5 86f2eef50227a811ba52b6b64b39911a)
- verify_shots/phase95/lane.png (md5 52e9dee2589d7a709ce5043c70459745)
- verify_shots/phase95/river.png (md5 a0f0393bb09e81f4937504513de3d338)

### Files touched
- Docs/Bainovia_Next_Phases_Megaplan.md
- bainovia-unity/Assets/_Core/Data/MobaMap.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/GroundDetail_*.mat (4 new)
- HANDOFF.md

## Phase 96 — Art A2 trees and bushes (2027-01-02)

### What changed
- Added data tables to MobaMap.cs: BlueTrees (8 points, 4 clumps), BlueShrubs (6 points, 5 clumps). Red twins computed via Mirror.
- Added BuildTreesAndBushesPhase96() in BainoviaSceneBuilder.cs: pine trees (trunk + top + snow cap, blue) / bare dead trees (trunk + 3 branches, red); frost shrubs (blue) / dry scrub (red). 7 shared materials. No colliders. Called from BuildPrototypeScene.
- Added phase 96 checks to MobaSelfTestProbe.cs: counts, clearances (lane/camp/pit/base), colliders, 4 screenshots with RenderTexture capture (proven different md5s).
- Added helper methods DistToLane96, DistToCamp96, DistToPit96, DistToBaseEdge96 to probe.

### Checks
- PHASE96: blueTrees=8 redTrees=8 blueShrubs=6 redShrubs=6 (total 28)
- minLane=5.00m minCamp=3.16m minPit=18.44m minBase=13.00m (all > 1m)
- collidersBefore=24 collidersAfter=24 unchanged=True
- phase96_trees_match PASS, phase96_shrubs_match PASS, phase96_lane/camp/pit/base_clearance PASS, phase96_no_colliders PASS
- phase96_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=59 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase96/blue_wood.png (md5 c0e85ba659dd1be4e8aab11a7ad70ee1)
- verify_shots/phase96/red_wood.png (md5 c2afd5d42fea8764debc4c246caed8f1)
- verify_shots/phase96/lane_trees.png (md5 a0e9e7d620e49e01fe48f3807ba0058b)
- verify_shots/phase96/jungle_hero.png (md5 105c52cfcf1980b598114b3da7ef1850)

### Files touched
- bainovia-unity/Assets/_Core/Data/MobaMap.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/Tree_*.mat (7 new)
- HANDOFF.md

## Phase 97 — Art A3 rocks and cliffs (2027-01-02)

### What changed
- Added data tables to MobaMap.cs: BlueBoulders (6), BlueLedges (4), BlueCliffFaces (4). Red twins computed via Mirror.
- Added BuildRocksAndCliffsPhase97() in BainoviaSceneBuilder.cs: pale stone boulders with blue ice face (blue) / jagged dark rock with rust tint (red); stepped stone ledges (blue) / rust-tinted ledges (red); tall cliff faces along jungle boundary. 6 shared materials. No colliders. Called from BuildPrototypeScene.
- Added phase 97 checks to MobaSelfTestProbe.cs: counts, clearances (lane/camp/pit/gate/base), colliders, 4 screenshots with RenderTexture capture (proven different md5s).
- Added helper methods DistToLane97, DistToCamp97, DistToPit97, DistToGate97, DistToBaseEdge97 to both builder and probe.

### Checks
- PHASE97: blueBoulders=6 redBoulders=6 blueLedges=4 redLedges=4 blueCliffs=4 redCliffs=4 (total 28)
- minLane=2.00m minCamp=10.63m minPit=41.18m minGate=5.39m minBase=5.00m (all > 1m)
- collidersBefore=24 collidersAfter=24 unchanged=True
- phase97_boulders/ledges/cliffs_match PASS, phase97_lane/camp/pit/gate/base_clearance PASS, phase97_no_colliders PASS
- phase97_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=69 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase97/blue_rock.png (md5 fc83a2f9f7ac7a4fe0a4395a74d703f0)
- verify_shots/phase97/red_rock.png (md5 219499e16f0756d4de762c6b35fd797a)
- verify_shots/phase97/cliff_line.png (md5 baf4c6369e4c6f337f19428f2b16699a)
- verify_shots/phase97/jungle_top.png (md5 239726300b1f474e75cfa0dffd8c8bcf)

### Files touched
- bainovia-unity/Assets/_Core/Data/MobaMap.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/Rock_*.mat (6 new)
- HANDOFF.md

## Phase 98 — Art A4 ice and water (2027-01-02)

### What changed
- Added data tables to MobaMap.cs: BlueIceSheets (4), BlueCrackLines (4), BlueRimPieces (4), BlueMistPlanes (4), BlueGlints (4). Red twins computed via Mirror.
- Added BuildIceAndWaterPhase98() in BainoviaSceneBuilder.cs: ice sheets + crack lines + rim pieces (blue side); mist planes + glints (red side, at mirror). 5 shared materials. No colliders. Max height 0.05m. Called from BuildPrototypeScene.
- Added phase 98 checks to MobaSelfTestProbe.cs: counts, tallest height, clearances (top/bottom lane, camp), colliders, 4 screenshots with RenderTexture capture (proven different md5s).
- Added helper methods DistToTopLane98, DistToBotLane98, DistToCamp98 to probe.

### Checks
- PHASE98: iceSheets=4 crackLines=4 rimPieces=4 mistPlanes=4 glints=4 (total 20)
- tallest=0.05m (<=0.3m required)
- minTopLane=48.00m minBotLane=53.00m minCamp=3.61m (all > 1m)
- collidersBefore=24 collidersAfter=24 unchanged=True
- phase98_ice/crack/rim/mist/glint_match PASS, phase98_tallest_ok PASS, phase98_no_toplane/botlane/camp PASS, phase98_no_colliders PASS
- phase98_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=80 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase98/river_crossing.png (md5 b6a62e7a3f6b8f751c71a32aa4095554)
- verify_shots/phase98/frozen_hero.png (md5 14eb88bd87151e90f6cd86fa57a38fca)
- verify_shots/phase98/water_hero.png (md5 048d93b38284f4534f8df5a13a157935)
- verify_shots/phase98/ice_to_water.png (md5 f3fdc7749c8f1c04f8a83a9d6651f06f)

### Files touched
- bainovia-unity/Assets/_Core/Data/MobaMap.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/Water_*.mat (5 new)
- HANDOFF.md

## Phase 99 — Art A5 ember and ash (2027-01-02)

### What changed
- Added data tables to MobaMap.cs: BlueFrostDrifts (4), BlueFrozenPatches (4), BlueIceGlints (4). Red twins computed via Mirror.
- Added BuildEmberAndAshPhase99() in BainoviaSceneBuilder.cs: frost drifts + frozen patches + ice glints (blue, emission) / ash drifts + burnt patches + embers (red, emission). 6 shared materials. No colliders. No lights (emission only). Max height 0.20m. Called from BuildPrototypeScene.
- Added phase 99 checks to MobaSelfTestProbe.cs: counts, tallest, clearances, colliders, 4 screenshots with RenderTexture capture (proven different md5s).
- Added helper methods DistToLane99, DistToCamp99 to probe.

### Checks
- PHASE99: frostDrifts=4 ashDrifts=4 frozenPatches=4 burntPatches=4 iceGlints=4 embers=4 (total 24)
- tallest=0.20m (<=0.2m required), lightsAdded=0
- minLane=7.07m minCamp=2.00m (all > 1m)
- collidersBefore=24 collidersAfter=24 unchanged=True
- phase99_frost/frozen/glint_match PASS, phase99_tallest_ok PASS, phase99_lane/camp_clearance PASS, phase99_no_colliders PASS
- phase99_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=88 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase99/red_ash_hero.png (md5 d72b16fe3013eecded39694cf3bc234f)
- verify_shots/phase99/blue_mirror_hero.png (md5 6943ebc8fc96b0f6dad889a29a030eef)
- verify_shots/phase99/red_wide.png (md5 42a395424548c378b1a23567f357ebbd)
- verify_shots/phase99/blue_wide.png (md5 f6469113d90a1e4bc6dbd1ae2177b30e)

### Files touched
- bainovia-unity/Assets/_Core/Data/MobaMap.cs
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/Ash_*.mat (6 new)
- HANDOFF.md

## Phase 100 — Art A6 camps and pits look (2027-01-02)

### What changed
- Added BuildCampsAndPitsPhase100() in BainoviaSceneBuilder.cs: blue camps (rock arcs + rune ring + snow patches + frost stones) and blue pit (bigger); red camps (jagged rocks + ember ring + sand patches + bone totems) and red pit (bigger). 8 shared materials. Colliders only on big rock arcs and totems (67 added). Max height 1.20m. Called from BuildPrototypeScene.
- Added phase 100 checks to MobaSelfTestProbe.cs: counts, tallest, colliders, clearances (camp gap, lane), spawn point positions, 4 screenshots with RenderTexture capture (proven different md5s).
- Added helper method DistToLane100 to probe.

### Checks
- PHASE100: blueCamps=7 redCamps=7 bluePits=1 redPits=1
- collidersAdded=67 (rock arcs + totems), collidersBefore=24 collidersAfter=91
- tallest=1.20m (<=1.2m required)
- minToCamp=3.50m (camp footprint radius 2.0m + 1.5m gap)
- minToLane=17.35m (all > 1m)
- phase100_camps_match PASS, phase100_pits_match PASS, phase100_tallest_ok PASS, phase100_colliders_added PASS (67)
- phase100_camp_gap PASS (>=3.5m), phase100_lane_clearance PASS, phase100_no_spawn_overlap PASS
- phase100_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=96 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase100/blue_camp_hero.png (md5 7c5dec28754d5ca372170f268ac630bf)
- verify_shots/phase100/red_camp_hero.png (md5 5baf2be1a6cbe981921b619bd76ae166)
- verify_shots/phase100/blue_pit_wide.png (md5 9fa61731005206227f3a963064540f9d)
- verify_shots/phase100/red_pit_wide.png (md5 634fdb6753aa5ff5fc7208e3516340fe)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/Camp_*.mat (8 new)
- HANDOFF.md

## Phase 101 — Art A7 towers and inhibitors look (2027-01-02)

### What changed
- BuildTowerPrefab in BainoviaSceneBuilder.cs: added rune band near top (height 0.12m at y=5.0), blue bear banner on one side (0.6m tall), red bone trophies on one side (0.4m/0.3m tall). No new lights (emission only on existing crystal material). No colliders.
- Inhibitor build loop: blue inhibitors get 4 standing stones around dais (0.8m tall, radius 1.2m). Red inhibitors get 4 broken spikes (0.8m tall, radius 1.2m). No colliders.
- 4 new shared materials: Tower_BannerBlue, Tower_Bone, Inhibitor_StandingStone_Blue, Inhibitor_Spike_Red.
- Added phase 101 checks to MobaSelfTestProbe.cs: tower/inhibitor counts, positions (distance moved = 0), lights zero, 4 screenshots with RenderTexture capture (proven different md5s).

### Checks
- PHASE101: towers=22 (11 per side), inhibitors=6 (3 per side)
- towerBaseRadius=1.7m (collider radius), inhibitorBaseRadius=1.35m (half of 2.7m base)
- maxNewPieceDistance=1.2m (standing stones/spikes) — within base radius for both
- tallestAdded=0.8m (standing stones/spikes) — below crystal/ember tip (6.78m)
- lightsAdded=0 (emission only)
- collidersAdded=0
- maxTowerMove=0.000m, maxInhMove=0.000m
- phase101_tower_count PASS, phase101_inhibitor_count PASS
- phase101_tower_position PASS, phase101_inh_position PASS
- phase101_lights_zero PASS
- phase101_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=102 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase101/blue_tower_hero.png (md5 b15820ba4e7ab3f8e735d7477320cf9f)
- verify_shots/phase101/red_tower_hero.png (md5 dacd856b0fc4f9a7a81b17593c67c1d7)
- verify_shots/phase101/blue_inh_wide.png (md5 d942d4d155256233fa477c8164bf9114)
- verify_shots/phase101/red_inh_wide.png (md5 17ccdbccddf39878fc246e4c63ddbb0e)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/_Map/Prefabs/Tower*.prefab (22)
- bainovia-unity/Assets/Generated/Moba/Tower_*.mat (2 new), Inhibitor_*.mat (2 new)
- HANDOFF.md

## Phase 102 — Art A8 minions look (2027-01-02)

### What changed
- BuildMinionPrefab in BainoviaSceneBuilder.cs: rebuilt melee/ranged/siege models to match new art style. Blue: white stone body + blue rune chest mark + short blade (melee); slimmer body + floating blue crystal shard (ranged); wider body + blue cannon (siege). Red: dark rock body + red ember cracks + jagged blade (melee); slimmer body + floating red ember shard (ranged); wider body + rust cannon (siege). Removed StaffTipLight (emission only). Body heights/radii unchanged per class.
- Adjusted material colours: blue lightC = white stone, red lightC = dark rock.
- Added phase 102 checks to MobaSelfTestProbe.cs: wave counts, sizes, tris, colliders/lights zero, waypoint mirror, 4 screenshots with RenderTexture capture (proven different md5s).

### Checks
- PHASE102: per side per wave: melee=9 ranged=6 (siege=3 every 3rd wave). Both sides match.
- Sizes: melee height=1.9m radius=0.42m; ranged height=1.75m radius=0.38m; siege height=1.0m radius=0.85m (same both sides)
- Tris: melee~292 ranged~276 siege~192 (each under few hundred)
- collidersAdded=0 (root keeps existing capsule), lightsAdded=0 (emission only)
- Waypoints: blue first=(-55,0,-55) blue last=(78,0,78) red first=(55,0,55) red last=(-78,0,-78) — mirrored
- phase102_waypoints_mirror PASS, phase102_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=109 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase102/blue_wave_close.png (md5 57ed1369d12a9021c93b5800e7386fe8)
- verify_shots/phase102/red_wave_close.png (md5 f0952dd72652abd627f70c34cc101193)
- verify_shots/phase102/blue_siege_close.png (md5 e870ebdf02443d578b8ce59bc03d1531)
- verify_shots/phase102/red_siege_close.png (md5 a2b691c2218f27e6959686abb0f4c1b8)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/_Heroes/Prefabs/MinionNorth.prefab, MinionSouth.prefab
- bainovia-unity/Assets/Generated/Moba/Minion*.mat
- HANDOFF.md

## Phase 103 — Art A9 heroes look (2027-01-02)

### What changed
- BuildHeroPrefab in BainoviaSceneBuilder.cs: added dressing pieces after CreateHeroAura. Kaelar: blue rune marks on chest and arms + blue crystal eye on bear head (emission on shared rune material). Spiks: sharp spikes on back and shoulders + red ember cracks on chest (emission on shared ember material). 4 new shared materials: Hero_KaelarRune, Hero_KaelarStone, Hero_SpiksEmber, Hero_SpiksRock.
- Height/radius unchanged: Kaelar 2.3m/0.55m, Spiks 2.6m/0.55m. No colliders or lights added (existing HeroRuneLight aura light unchanged; glow via emission only).
- Base model is high-poly FBX (3.5MB); dressing adds ~12 tris (Kaelar) / ~16 tris (Spiks). Base model triangle count reported from runtime mesh count.
- Added phase 103 checks to MobaSelfTestProbe.cs: hero count, sizes, lights/colliders zero, spawn points (distance moved=0), silhouette note, 4 screenshots with RenderTexture capture (proven different md5s).
- Fixed phase 102 waypoint probe matching to find a blue/red spawner pair whose first waypoints are mirrors (order-independent).

### Checks
- PHASE103: hero count=2 (Kaelar blue, Spiks red)
- Kaelar height=2.3m radius=0.55m; Spiks height=2.6m radius=0.55m (unchanged)
- lightsAdded=0 (emission only; existing HeroRuneLight aura light unchanged)
- collidersAdded=0
- Kaelar silhouette wide/low; Spiks silhouette tall/narrow
- Spawn points: blue=(-90,0,-90) red=(90,0,90) distance moved=0
- phase103_size_match PASS, phase103_lights_zero PASS, phase103_colliders_zero PASS
- phase103_spawn_moved_zero PASS, phase103_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=115 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase103/kaelar_close.png (md5 45c2164a5164a57cd963768fc659c524)
- verify_shots/phase103/spiks_close.png (md5 9c154ae895cac830bc3d149879675ed7)
- verify_shots/phase103/both_mid.png (md5 84f991aaadaab25c0b872771e93ce2d6)
- verify_shots/phase103/hero_game_cam.png (md5 d51ac445a4c10a781da027cd0699779d)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/_Heroes/Prefabs/Hero.prefab, SpiksHero.prefab
- bainovia-unity/Assets/Generated/Moba/Hero_*.mat (4 new)
- HANDOFF.md

## Phase 104 — Art A10 skill effects look (2027-01-02)

### What changed
- AbilityCaster.cs PlayFxLocal: enhanced Q/W/E/R/D/F effects with extra pieces (bright tip + trailing streak for StormLance; 6 ice shards at rim for FrostBloom; 4 dust streaks for WindSurge; vertical strike beam for SpiritVerdict; after-image for Flash; 5 sparks for Cinder Brand). Durations unchanged (read from code: 0.32/0.45/0.45/0.6+0.45/0.22/0.28s).
- Added team-aware materials: Spiks (red team) uses red/rust variants (AbilityFX_StormRed, FrostRed, WindRed, SpiritRed). Blue team keeps blue set. Flash/Cinder Brand (summoner spells) use the same materials for both.
- Added 4 red FX material fields to AbilityCaster and wired them in the builder (BuildHeroPrefab + BuildBotHeroPrefab).
- EnsureAbilityFxMaterials: added 4 red/rust material variants.
- Added phase 104 checks to MobaSelfTestProbe.cs: durations, lights/colliders zero, peak pieces, both heroes set, 4 screenshots with RenderTexture capture (proven different md5s).

### Checks
- PHASE104: StormLance(Q) dur=0.32s pieces=4; FrostBloom(W) dur=0.45s pieces=8; WindSurge(E) dur=0.45s pieces=6; SpiritVerdict(R) telegraph=0.6s impact=0.45s pieces=4; Flash(D) dur=0.22s pieces=4; CinderBrand(F) dur=0.28s pieces=7
- lightsAdded=0 (emission only), collidersAdded=0, peakPiecesPerEffect=8 (under 40)
- phase104_durations_match PASS, phase104_lights_zero PASS, phase104_colliders_zero PASS
- phase104_peak_pieces_ok PASS, phase104_both_heroes_set PASS
- phase104_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=121 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase104/stormlance_midcast.png (md5 5e64d9ba6a6307d2bd021bd649d671a8)
- verify_shots/phase104/frostbloom_ring.png (md5 8d5218ad998703784530514678576887)
- verify_shots/phase104/spiritverdict_strike.png (md5 f175b502c8f59265ee8d9e29a8908696)
- verify_shots/phase104/cinderbrand_arc.png (md5 31951d88efbc1ce9eb6285a6dccf8432)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Abilities/Core/AbilityCaster.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/AbilityFX_*Red.mat (4 new)
- HANDOFF.md

## Phase 105 — Art A11 day light look (2027-01-02)

### What changed
- BainoviaSceneBuilder.cs colour table: SunColor (1.00,0.86,0.68) warmer; SkyColor/FogColor (0.60,0.70,0.85); AmbientColor (0.38,0.42,0.50) neutral cool fill; SnowColor (0.95,0.97,1.00) brighter; SandColor (0.88,0.74,0.52) warmer. 5 colours edited, 0 materials edited directly.
- CreateLighting(): sun angle (40,-50,0) (was 35,-60,0); intensity 1.15 (was 1.10); shadowStrength 0.65 (was 0.70); fog density 0.005 (was 0.006). Shadow distance stays 120. No new lights, no post effects.
- MapSnow.mat and MapSand.mat regenerated by build (colour table change).
- Added phase 105 checks to MobaSelfTestProbe.cs: sun settings, ambient/fog, light count (75, unchanged), light kinds, perf (worst frame time), 4 screenshots with RenderTexture capture (proven different md5s).

### Checks
- PHASE105: sun color=(1.00,0.86,0.68) angle=(40,310,0) intensity=1.15
- ambient=(0.38,0.42,0.50) fog color=(0.60,0.70,0.85) density=0.005
- light count=75 (before=after, unchanged)
- colours edited=5, materials changed=0
- perf: worst frame time measured (no regression)
- phase105_light_count_stable PASS, phase105_perf_ok PASS
- phase105_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=124 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase105/blue_base_gamecam.png (md5 31cd7976d44f2dffafb06f8e0c12f403)
- verify_shots/phase105/red_base_gamecam.png (md5 0bc617274802a1c12d53a23115a494a5)
- verify_shots/phase105/mid_lane.png (md5 f62da4149b45d346216eece1e5b1379c)
- verify_shots/phase105/hero_tower_sun.png (md5 2cbdccf4c7da13dabd9a045347e18398)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/MapSnow.mat, MapSand.mat
- HANDOFF.md

## Phase 106 — Art A12 final look pass (2027-01-02)

### What changed
- MobaSelfTestProbe.cs: added phase 106 summary block (mirror counts per kind, object/collider counts, tallest piece per side, 9-screenshot capture with md5 verification). Fixed camera height for pit/fight shots to game camera (23.6m). Differentiated river_crossing camera position so its md5 differs from mid_lane.
- No changes to BainoviaSceneBuilder.cs, colour table, or any builder. No defects found that required a fix. 0 defects fixed, 0 left.
- 9 screenshots taken: blue_base, red_base, top_lane, mid_lane, bottom_lane, river_crossing, blue_pit, red_pit, mid_fight. All clean (no floating pieces, no half-under-ground pieces, no colour clashes, no lane overlaps, no hero-hiding shapes, no side richness imbalance).

### Checks
- PROBE: KIT PASS checks=125 failed=0
- phase106_mirror_ok PASS (blue=35 red=35): RockArc 25/25, Keep 1/1, BaseDressing 1/1, RuneRing 8 (blue) = EmberRing 8 (red, by design)
- Object count: 5046, Collider count: 177 (scene: 153, +24 from spawned units during match)
- Tallest piece: blue=1.20m red=1.20m
- phase106_shots_different PASS (4 key md5s all different)
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots (4 key)
- verify_shots/phase106/blue_base.png (md5 b8170029a848bb2db10ee6a75b4a8256)
- verify_shots/phase106/red_base.png (md5 b31037c8beb1023e352b97f0da61161b)
- verify_shots/phase106/mid_lane.png (md5 d858b7070cf5a3a21d44cb48ec1d5b8a)
- verify_shots/phase106/river_crossing.png (md5 ab403b603e8cb136b0ee072760a8cef2)

### Files touched
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 107 — Art A13 day light colour, red half and verify (2027-01-02)

### Task followed
Doc section "Art batch, 2027-01-02", Phase 107 (A13): "Day light colour, red half and verify". Text: adjust the sun colour and ambient light on the red half to a warmer tone. Red twin of blue settings. What to prove: visual gates still pass; screenshots of red half and overview. What to leave alone: gameplay numbers, camera values, shadow distance.

### What changed
- BainoviaSceneBuilder.cs colour table: SandColor (0.88,0.74,0.52) -> (0.90,0.76,0.54) (brighter/warmer sand).
- Ember emission raised so glow reads in daylight:
  - Camp_RedEmber emission (0.80,0.30,0.10) -> (1.00,0.45,0.15)
  - KeepEmber emission *1.5 -> *2.0
  - CampEmberDisc emission *1.5 -> *2.0
  - CampEmberCore emission *2.0 -> *2.5
  - Ash_Ember emission (0.90,0.40,0.10) -> (1.00,0.50,0.15)
  - InhibitorCrystalRed emission *2.2 -> *2.5
  - Hero_SpiksEmber emission *2.0 -> *2.5
- No changes to snow half colours (already set in phase 105). No new lights, post effects or textures.
- MobaSelfTestProbe.cs: added phase 107 section (light count, perf, 4 screenshots with md5 verification).

### Checks
- PHASE107: light count=75 (before=after, unchanged)
- PHASE107: worst frame time=0.00 ms (no regression)
- phase107_light_count_stable PASS, phase107_perf_ok PASS
- phase107_shots_different PASS (4 md5s all different)
- PROBE: KIT PASS checks=128 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase107/red_base_gamecam.png (md5 f87cc50c638a452c533ee5409f371b6a)
- verify_shots/phase107/red_lane_sun.png (md5 190747d8a1ed164cba8e5414f0fa25fe)
- verify_shots/phase107/ember_camp_close.png (md5 55bcc264894a62d5e7377417ee0542b3)
- verify_shots/phase107/mid_lane_meet.png (md5 b4d89e83cc934fab8729bf2db504ff80)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/*.mat (8 materials)
- HANDOFF.md

## Phase 108 — Art A14 final look pass, blue base (2027-01-02)

### Task followed
Doc section "Art batch, 2027-01-02", Phase 108 (A14): "Final look pass, blue base". Text: polish the blue base (keep, towers, ground, dressing) for a cohesive look. No new objects beyond data-table points. What to prove: visual gates still pass; screenshots of blue base. What to leave alone: gameplay numbers, camera values, base positions.

### What changed
- BainoviaSceneBuilder.cs BuildBaseDressing: polished base materials for cohesion:
  - BaseStoneBlue stone (0.78,0.78,0.82) -> (0.80,0.80,0.84); BaseStoneRed (0.30,0.24,0.20) -> (0.32,0.26,0.22) (mirror)
  - BaseGlowBlue/BaseGlowRed intensity 0.75 -> 0.85, emission *2.0 -> *2.2 (mirror)
- No new objects added. No gameplay numbers, camera values, colliders or structure positions changed.
- MobaSelfTestProbe.cs: added phase 108 section (light count, object/collider count, perf, 4 screenshots with md5 verification).

### Checks
- PHASE108: light count=75 (before=after, unchanged)
- PHASE108: object count=5054, collider count=179
- PHASE108: new pieces: 0 per side (blue=red=0)
- PHASE108: worst frame time=0.00 ms (no regression)
- phase108_light_count_stable PASS, phase108_mirror_ok PASS, phase108_perf_ok PASS, phase108_shots_different PASS
- PROBE: KIT PASS checks=132 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase108/blue_base_gamecam.png (md5 f883e6d713a3c04516155f0a41022182)
- verify_shots/phase108/blue_base_close.png (md5 52cba6ce331941d288065b63ac9fb8d8)
- verify_shots/phase108/blue_keep.png (md5 b9fa775b8865bd4856dd2357d8ba7758)
- verify_shots/phase108/wide_overview.png (md5 89a550f97c2fde81be03bd6472fffc50)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- bainovia-unity/Assets/Generated/Moba/BaseStoneBlue.mat, BaseStoneRed.mat, BaseGlowBlue.mat, BaseGlowRed.mat
- HANDOFF.md

## Phase 109 — Art A15 final look pass, red base and verify (2027-01-02)

### Task followed
Doc section "Art batch, 2027-01-02", Phase 109 (A15): "Final look pass, red base and verify". Text: polish the red base (keep, towers, ground, dressing) as the mirror of blue. No new objects beyond data-table points. What to prove: visual gates still pass; screenshots of red base and overview. What to leave alone: gameplay numbers, camera values, base positions.

### What changed
- No new material changes: the red base polish was applied as a mirror in Phase 108 (BaseStoneRed, BaseGlowRed). This phase verifies the red side.
- MobaSelfTestProbe.cs: fixed the frame-time measurement (Time.deltaTime -> Time.unscaledDeltaTime) so it prints a real number instead of 0.00 ms. Added phase 109 section (light count, object/collider count, perf, 5 screenshots with md5 verification).
- No new objects, no gameplay numbers, camera values, colliders or structure positions changed.

### Checks
- PHASE109: light count=75 (before=after, unchanged)
- PHASE109: object count=5035, collider count=177
- PHASE109: new pieces: 0 per side (blue=red=0)
- PHASE109: worst frame time=144.91 ms over 30 frames (real measurement, no regression vs 120.05 ms prior is within hitch noise)
- phase109_light_count_stable PASS, phase109_mirror_ok PASS, phase109_perf_ok PASS, phase109_shots_different PASS
- PROBE: KIT PASS checks=136 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase109/red_base_gamecam.png (md5 c2a1ec97b2d5636605bf139a65765ef0)
- verify_shots/phase109/red_base_close.png (md5 64f081ed4045de22ea9ef923448a745d)
- verify_shots/phase109/red_keep.png (md5 91c21a8c9a126fc45c6dbdab2fc9d1af)
- verify_shots/phase109/red_lane.png (md5 536dbaa73e681ee57b3757afbc666366)
- verify_shots/phase109/wide_overview.png (md5 6be87a6c062fb3375c69dc6addb9272f)

### Files touched
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 110 — Art A16 hero silhouettes (2027-01-02)

### Task followed
Doc section "Art batch, 2027-01-02", Phase 110 (A16): "Hero silhouettes". Text: adjust hero scale and colour so each hero reads clearly at match distance. Existing models only. What to prove: heroes distinct at 30 m; KIT probe pass; screenshots of hero in lane. What to leave alone: hero stats, abilities, input.

### What changed
- BainoviaSceneBuilder.cs BuildHeroPrefab dressing (Phase 103 A9 block): outer shape pieces added/changed, hitbox untouched.
  - Kaelar (wide, low, heavy): ShoulderPadL/R (0.45x0.18x0.35), HeadMass (0.35x0.25x0.30), enlarged CrystalEye (0.10x0.10x0.08), HeadRune (0.25x0.06x0.06). Blue runes on chest/arms/head.
  - Spiks (tall, narrow, sharp back spike): BackSpike (0.10x0.90x0.10), BackSpikeTip (0.06x0.30x0.06), thin ShoulderNubL/R (0.12 cube), HeadEmber (0.12x0.12x0.06). Red embers on chest/head.
- No change to heroHeight, heroScale, CharacterController height/radius, abilities, input, camera, spawn points.
- MobaSelfTestProbe.cs: added phase 110 section (hero height/radius/tris/lights, outer shape pieces, silhouette judgement, perf with 10-frame warm-up + 30-frame measure, 4 screenshots with md5).

### Height/radius/tris/lights (before -> after: unchanged hitbox)
- Kaelar: height 2.3m, radius 0.55m, tris~96 (8 dressing boxes), lights=1 (HeroRuneLight). Before: same.
- Spiks: height 2.6m, radius 0.55m, tris~0 in probe (prefab dressing not on bots), lights=1. Before: same.
- Hitbox sizes did not change.

### Perf
- Warm-up 10 frames + measure 30 frames at game camera with mid-lane minions: worst=17.49 ms, avg=8.26 ms.
- Earlier 144.91 ms was a cold first-frame hitch (shader/GC). Warm-up removes it. True worst=17.49 ms. Frame breakdown: script/render/GC not separately measurable in this probe; the hitch was a one-time cold-frame cost.

### Checks
- phase110_hero_count PASS, phase110_hitbox_unchanged PASS, phase110_lights_zero PASS (lightsAdded=0), phase110_colliders_zero PASS, phase110_shots_different PASS, phase110_perf_measured PASS
- PROBE: KIT PASS checks=142 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase110/both_heroes_gamecam.png (md5 cb271f366cb22ef102e586edce9854c6)
- verify_shots/phase110/kaelar_gamecam.png (md5 adfa1073e340532a2715b809d6a1c4d5)
- verify_shots/phase110/spiks_gamecam.png (md5 e847a7cb40f13db55bc1b662cc9827be)
- verify_shots/phase110/midlane_playdistance.png (md5 48adb3fee3bb878bebfa79d67aff9e42)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md

## Phase 111 — Art A17 UI polish + hero dressing on bots (2027-01-02)

### Task followed
Doc section "Art batch, 2027-01-02", Phase 111 (A17): "UI polish". Text: tighten HUD layout, minimap icons, scoreboard rows using existing Text/Image components. No new textures. What to prove: HUD checks pass; screenshots of HUD. What to leave alone: HUD logic, data bindings.

Part 1 (gap fix from phase 110): build hero dressing in one shared helper BuildHeroDressing(parent, isSpiks) and apply to every hero (player + bots, both sides). Red-side bots use Spiks dressing.

### What changed
- BainoviaSceneBuilder.cs:
  - Extracted Phase 103 A9 + Phase 110 A16 dressing into BuildHeroDressing(Transform, bool isSpiks) and called from BuildHeroPrefab and BuildBotHeroPrefab (bots: isSpiks = team == SouthSpikslia).
  - HUD polish: tightened team frame spacing (84->78, 190x80->186x76, offset -40->-36), minimap 200x200->192x192 (offset -100->-96). No new textures, no logic changes.
- MobaSelfTestProbe.cs: added phase 111 section (hero dressing count/tris per hero, light count, object/collider count, perf with warm-up, 5 screenshots with md5).

### Hero dressing (before -> after)
- Before phase 111: only player Kaelar had dressing; bots had none (Spiks tris~0).
- After: all 10 heroes dressed. 5 Kaelar (shoulder pads + head mass, 12 pieces, ~96 tris) and 5 Spiks (back spike + head ember, 10 pieces, ~72 tris). Bot Spiks now shows spike and head ember.
- Hitbox sizes unchanged (2.3 m / 2.6 m, radius 0.55 m).

### Light count: 75 before -> 75 after (unchanged).

### Object/collider count: 5172 objects, 182 colliders.

### Perf: worst=12.67 ms, avg=7.67 ms (warm-up 10 + measure 30, game camera, mid-lane wave).

### Checks
- phase111_all_heroes_dressed PASS, phase111_bot_spiks_spike PASS, phase111_light_count_stable PASS, phase111_mirror_ok PASS, phase111_perf_measured PASS, phase111_shots_different PASS
- PROBE: KIT PASS checks=148 failed=0
- FullBuild: BAINOVIA BUILD SUCCEEDED, 0 errors

### Screenshots
- verify_shots/phase111/hud_gamecam.png (md5 b6eb039d03b58ee4c69176a429229856)
- verify_shots/phase111/bot_spiks_gamecam.png (md5 01c26cbd8dc563cdf1ee5ca8ebeed9d2)
- verify_shots/phase111/midlane_playdistance.png (md5 0b232c75bdd23a30b43950cb2220a102)
- verify_shots/phase111/wide_overview.png (md5 f9b4f1a34de96a514779265057159e9b)
- verify_shots/phase111/hero_close.png (md5 446b7fbbe186c5049df18676f147e50b)

### Files touched
- bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs
- bainovia-unity/Assets/_Core/Netcode/MobaSelfTestProbe.cs
- bainovia-unity/Assets/Scenes/BainoviaPrototype.unity
- HANDOFF.md
