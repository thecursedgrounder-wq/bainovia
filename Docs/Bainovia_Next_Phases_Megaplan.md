# Bainovia — Next Phases Megaplan (2026-12-28)

**From "Bainovia Night-Map Target v2" to "Playable Match v1"**

Companion to `Docs/Dreamloop_Next_Target_Megaplan.md` (Phases 0–7, visual target v2).
This document covers **Phase 8 onward**: the work that turns the verified night-map
5v5 arena (great visuals, good HUD, minions/towers/camps, one hero) into a match a
human can actually play from the main menu to a Victory/Defeat screen.

Status at time of writing (measured, not planned):
- Phases 0–7 of the visual megaplan: **done**. Fresh FullBuild `2026-12-28_phase7b` (exit 0, `Total errors: 0`),
  QA loop `2026-12-28_phase7c`: **14/14 visual gates PASS**, 20 frames real, liveness PASS, both logs clean,
  post-Continue match evidence PASS (see §1).
- All earlier decisions and guardrails from the visual megaplan §10 stay in force.

---

## 0. TL;DR

| | |
|---|---|
| **Where we are** | A night-map 5v5 arena that photographs correctly and simulates a lane (waves, towers, inhibitors, crystals, camps, bosses, one hero with WASD + auto-attack). |
| **Where we are not** | A playable 5v5 match: the hero has **no abilities wired** (no Q/W/E/R/D/F input, no `AbilityCaster` on the prefab, no ability assets), normal play runs on the **fixed league camera**, there are **no allied/enemy heroes or bots**, **no XP/levels**, a 6-item flat shop, and crystal death reuses the legacy ARPG Defeat/Ending screens. |
| **Next milestone** | **Playable Match v1**: Main Menu → (New Game / Continue) → hero-focused camera, **4 rune abilities (Q/W/E/R) + 2 summoner spells (D/F: Flash mandatory + 1 original pick)** + basic attack → 1 human + 4 allied bots vs 5 enemy bots on 3 lanes → last-hit gold, XP/levels, shop, rune socketing → towers → inhibitors → crystal → proper Victory/Defeat screen → Rematch. |
| **Core phases** | **Phase 8** Hero kit (rune abilities + summoner spells incl. Flash) + playable camera · **Phase 9** Bots & 5v5 teams · **Phase 10** Economy, XP, shop, runes · **Phase 11** Match flow, results, menu/pause cleanup |
| **Then** | **Phase 12** Multiplayer decision & LAN hardening · **Phase 13** Audio & game-feel · **Phase 14** Hero/minion art upgrade · **Phase 15** Onboarding, settings, performance |
| **Continuous** | Phase 7 QA loop after every FullBuild (`.\p7_run.ps1 -Build`), extended with gameplay probes (`-Probe`), HANDOFF append after every phase. |
| **Free tooling only** | Blender 4.5, PIL/numpy, Unity primitives, existing GLBs/WAVs, procedural textures in the builder. No paid APIs, no AccuRIG. Thunder Wolf texture stays untouched. |

---

## 1. Verified baseline (2026-12-28 03:16, iteration `2026-12-28_phase7c`)

### 1.1 What is verified working right now
- **Build**: `BainoviaSceneBuilder.FullBuild` → exit 0, `Total errors: 0`, `BAINOVIA BUILD SUCCEEDED` (37.4 s on 12/28 03:09).
- **Visual gates (14/14 PASS)** on `ov_02` + `ln_01`:
  - overview (107.2, 116.4, 135.8) sd 51.8; sand red-half R−B +20.3; blue half R−B −53.1;
  - snow shadow (94.9, 112.8, 152.9); snow lit (153.2, 171.3, 207.8); aurora band G mean 125.8 max 255;
  - lane (112.4, 125.5, 149.4) sd 55.1; lane warm 3.9 % whole / 5.8 % scene; bridge box (133.1, 134.2, 145.1);
  - lane cyan 27.5 %; lane top band G 134.5; overview warm 1.2 %.
  - Thin margins still to protect: snow shadow B 152.9/155, G 112.8/115; red-half R−B +20.3/18; overview B 135.8/135; lane R 112.4/115.
- **Sequences**: 6 overview frames + 6 lane frames at 1.00 s cadence, liveness 1.85–2.33; 4 Continue frames 1.92–1.98.
- **Runtime**: `-lanedemo` 0 exceptions / failed agents / no-NavMesh / could-not-bind, `bound 14 agents`, 6 × wave 1 spawns, HUD live (clock 00:02→00:36, boss 3:57→3:23).
- **Menu → Continue**: main menu over dimmed map (HUD hidden) → ENTER on Continue → scene reload → post-Continue `bound 14 agents`, 6 × wave 1 spawns, `HUD LIVE ... K/D/A=0/0/0` (hero exists), clock 00:08→00:11, Boss 3:51→3:48.
  - Fixed 12/28: `MobaHUDController` binds refs after the HUD becomes active (`BindHudRefs()` retry in `Update()`); scene `NetworkManager` is no longer `DontDestroyOnLoad` (`_dontDestroyOnLoad = false` in `CreateMobaNetwork`) so Continue's scene reload shuts the old server down and starts a fresh match.
- **QA loop**: `p7_capture.ps1` (lanedemo + menu modes, `-ContHold 20`), `p7_metrics.py` (sanity, overlay guard, 14 gates, target comparison, liveness, both logs, post-Continue gate), `p7_run.ps1` (`-Build`, `-LaneDemoOnly`), archived per iteration in `<iter>/tools/`.

### 1.2 What exists in the MOBA gameplay code (audit 12/28 03:15)
| System | Exists | Missing / placeholder |
|---|---|---|
| Hero movement | `NetworkHeroMotor`: WASD relative to camera yaw, Space jump, Shift dash, server-reconciled via FishNet | No aim/attack-move, no mouse, no controller bindings, no slow/CC besides stun bool |
| Hero combat | Auto basic attack on nearest enemy within 3 m every 1 s (`TryBasicAttack`: heroes, minions, camp enemies — **not** bosses/structures); `ApplyServerDamage`, death, 5 s respawn, assists | **No ability input** (Q/W/E/R/D/F); `AbilityCaster` is not on `Hero.prefab`; no `AbilityDefinitionSO` assets exist; `AbilitySlot` enum has 5 slots (missing W/D); no VFX/SFX hooks |
| Hero stats | `StatContainer`, `CombatMath`, 6 flat items (`MobaItems`), `TryBuyItem` near shop; gold from last hits (`LaneMinionUnit` `AddCS`/`AddGold`), hero kills, camp kills | **No XP/level** anywhere (HUD level chip and team levels hard-coded "1"); no passive gold; no sell; no item icons; shop is blue-side only, opens by proximity |
| Runes | `RuneItemSO`, `AbilityCaster.TrySocketRune` (5 slots, stat + mutation) | No rune assets, no shard currency, no socket UI, not wired to hero |
| Cameras | League overview + lane camera applied by `MatchBootstrap.ApplyLaneDemoCamera()` (called unconditionally in `Start`) | **Normal play has a fixed overview camera**, no hero follow, no zoom, no edge pan / mouse-look |
| Teams / bots | `UtilityBotBrain` (94 lines: moves to nearest `IDamageable`, casts Q/basic; placeholder `_currentHp=600`, no lane logic) — **not spawned anywhere** | Only **one hero** (blue) spawns; no allied bots, no enemy heroes; red side has minions/towers/camps only |
| Minions | 3 lanes × 2 teams, 3 melee + 2 ranged per wave, siege every 3rd wave, 30 s interval, 10 s first wave; target preference minion → hero → structure | Verify structure targeting end-to-end (inhibitor/crystal); upgrade models later |
| Structures | 12 towers (`TowerController`: minions first, then heroes, server tick shots), 6 inhibitors (`InhibitorController`: guarded by nearest tower, 180 s respawn, stops lane spawn), 2 crystals (`CrystalController`: only damageable when all 3 own inhibitors dark, dies → `NotifyMatchOver`) | Towers/inhibitors/crystals are plain host MonoBehaviours (not FishNet objects, not visible to remote clients); never exercised by an automated probe to match end |
| Camps / bosses | 12 camp enemies + 2 pit bosses (Phase 6), gold/buff rewards, FX | Boss/pit buffs not tied to team-wide effects; contested-AI priority not tested |
| Match flow | `MobaMatchState` (clock, kills, kill feed, announcements, boss respawn timer); `GameScreensUI`: MainMenu, Pause, Defeat, Ending + Slots + Settings; crystals call `NotifyMatchOver(winner)` | `NotifyMatchOver` reuses the **Defeat** screen (legacy buttons Retry/Main Menu; Retry calls legacy `BainoviaCharacterController.Respawn`); no MOBA Victory screen, no stats, no Rematch; `Time.timeScale = 0` before the screen; legacy `Ending` text still "Alpha Loup-Tonnerre is slain" |
| Menus / HUD | Main menu (Continue/New Game/Load/Settings/Quit), Pause (Resume/Save/Load/Settings/Restart/Quit), HUD with hero bar, QWER + D/F slots (cooldown overlays exist, **nothing drives them**), minimap, top strip, team frames | MENU labels are ARPG ("North of the storm…", slots save ARPG state); Tab opens the legacy ARPG journal; Settings inside journal; no scoreboard; no controls screen; HUD cooldown/value feed from hero missing |
| Netcode | FishNet 4.7.5, local server always auto-started in `MatchBootstrap` (Tugboat), scene-owned `NetworkManager` (after 12/28 fix), default spawnable prefabs | No host/join UI, no client path tested, no lobby/team select, transport unconfigured; 1 human only |
| Audio | `AudioManager` + 18 WAVs (ambience, UI, combat, enemies) wired by builder | Comments still call them placeholder SFX; no ability/minion/tower/crystal/announcer/music cues; 1–2 benign "disabled audio source" warnings |
| Art | Hero = legacy `ursian/UNITY CHAR.fbx` (2.3 m); minions = new primitive silhouettes; turrets/keeps/pits/camps reworked in Phases 3/6 | URSIAN 30k retopo (HANDOFF 12-20) not exported to Unity; Spiks not rigged; minions still primitives; thin visual-gate margins; cyan/warm delta vs target (informational) |
| Save | `GameSaveSystem` slot1.json v2 (ARPG fields: playTime, health, runes, pos, progress); Continue reloads scene | No MOBA save (match state / settings only); main menu "New Game" writes an ARPG-style slot |

---

## 2. Gap analysis → phases

| # | Area | Current | Target (Playable Match v1) | Severity | Phase |
|---|---|---|---|---|---|
| 1 | Hero abilities + input | Auto-attack only; no Q/W/E/R/D/F; `AbilityCaster` unused | 5 castable abilities + basic attack, cooldown/cost/aim, HUD cooldown + level feed, VFX/SFX | **P0** | 8 |
| 2 | Playable camera | Fixed overview camera in normal play | Hero-follow camera (angled, zoom, edge/mouse pan or lock), legacy ARPG camera untouched | **P0** | 8 |
| 3 | Bots / 5v5 teams | 1 hero, 0 bots | 4 allied bots + 5 enemy heroes (configurable, staged 2v2→5v5), lane/objective AI | **P0** | 9 |
| 4 | XP / levels | None (HUD static "1") | Levels 1–15, XP from nearby minion deaths/kills/camps, stat growth, ability ranks | **P1** | 10 |
| 5 | Economy / shop / runes | Gold from kills/last hits/camps; 6 flat items; socket API unused | Passive gold, sell, item icons, 6+ items, rune shards + 5 rune sockets wired to abilities | **P1** | 10 |
| 6 | Match end / screens | Crystal → legacy Defeat screen, `timeScale=0`, legacy Retry | Proper Victory/Defeat screens with stats + Rematch/Main Menu, clean pause, match reset | **P0** | 11 |
| 7 | Menu / pause for MOBA | ARPG copy, slots, Tab journal | MOBA main menu (Play/Continue/Settings/Quit), start-match flow, no legacy journal in match | **P1** | 11 |
| 8 | Multiplayer | Local server only | Decision + (if chosen) LAN host/join, networked structures, 2-instance test | P1/P2 | 12 |
| 9 | Audio / feel | Placeholder SFX set | Complete cue map (abilities, minions, towers, objectives, announcer, victory/defeat, music) | P2 | 13 |
| 10 | Art | Legacy hero model, primitive minions, thin margins | URSIAN retopo export + Spiks rig (free Blender), upgraded minions, margins ≥ 3 % | P2 | 14 |
| 11 | Onboarding / settings / perf | Journal settings, no tutorial, no FPS gate | Controls screen, MOBA settings, 60 fps @ 1080p gate, build size budget | P2 | 15 |
| 12 | QA coverage | Visual + health gates only | Gameplay probes per phase: `PROBE:` log cues, zero exceptions, FPS, integrated in `p7_run.ps1` | **P0 continuous** | 8–15 |

---

## 3. Definition of Done — "Playable Match v1" (after Phases 8–11)

A person with no dev tools can:
1. Launch `Bainovia.exe`, see the Main Menu, press **Play** (or Continue) and land in a running match.
2. Move with WASD, aim with the mouse, attack and cast Q/W/E/R/D/F with visible cooldowns and costs.
3. Play with 4 allied bots against 5 enemy bots across 3 lanes; waves fight, towers shoot, camps and pit bosses can be cleared.
4. Earn gold and XP, level up (level chip, XP bar, ability ranks), open the shop at base, buy and sell items, socket runes.
5. Push towers → inhibitors → crystal; when a crystal falls, a MOBA Victory/Defeat screen with match stats appears; **Rematch** starts a clean match, **Main Menu** returns to the menu.
6. See and hear complete feedback (HUD, VFX, SFX) with **0 exceptions** in `Player.log`, the **14/14 visual gates still PASS**, and **≥ 60 fps at 1920×1080** during a 10-bot team fight.
7. Everything still automated by `.\p7_run.ps1 -Build` (visual gates + health + new gameplay probes) and documented in `HANDOFF.md`.

---

## 4. Phases

Each phase ends with: FullBuild → `.\p7_run.ps1 -Build` (visual gates + health + new probe) → HANDOFF append.
Recommended order is the phase number; lessons/regressions from a phase are fixed before the next starts.

### Phase 8 — Playable hero kit + camera (P0, 2–3 passes)
Goal: the human hero can aim, attack, cast **4 rune abilities (Q/W/E/R)** and **2 summoner spells (D/F — Flash is mandatory, the second is an original Bainovia spell)**, and the camera follows the action. Full spec, numbers and anti-break invariants: **§10 Appendix — Ability & Summoner-Spell Kit v1** (owner directive 2026-12-28).

Tasks:
1. **Camera rig**: new `MobaCameraRig.cs` (or extend `MatchBootstrap`): hero-follow at ~48–52° pitch, distance ~34–40 m, smooth damping, zoom (wheel, clamp 26–56), optional edge pan / middle-drag or lock toggle; used in normal play and in `-lanedemo` captures keep the existing two fixed cameras (visual gates depend on them). Legacy `CameraController` defaults untouched.
2. **Rune ability data**: create 4 `AbilityDefinitionSO` assets via the builder under `Assets/Resources/Abilities/`: **Q Storm Lance** (line skillshot, Arcane), **W Frost Bloom** (ground circle AoE + 35 % slow 1.5 s), **E Wind Surge** (self buff: +35 % move speed 2.5 s, clears slows, next basic attack +40 arcane & 15 % slow 1 s), **R Spirit Verdict** (ultimate ground burst after 0.6 s windup, 30 % slow 1.2 s, +12 % damage taken 3 s). Extend `AbilitySlot` with `SkillW = 5, SpellD = 6, SpellF = 7` (existing values unchanged) and add the line-pierce + self-buff geometries.
3. **Summoner spells (D/F)**: new `SummonerSpells.cs` (`SummonerSpellId`, static def table, 2-slot loadout in `MatchConfig`): **Flash** (required, default on D: 6.5 m NavMesh-validated blink, 90 s CD, blocked = rejected without cooldown) + one original spell on F, default **Cinder Brand** (Ignite-inspired: 3 s burn + heal reduction, kill refunds 30 s); alternatives **Rimebind** (Exhaust-inspired), **Wardspark** (Smite-inspired, monsters only), **Mender's Pulse** (Heal/Ghost-inspired). Zero energy, fixed cooldowns, never mutated by runes.
4. **Hero wiring**: add `AbilityCaster` + `HeroAbilityInput` to `BuildHeroPrefab` with the 4 ability assets, 2 summoner spells, `_targetMask` limited to enemy heroes / minions / camps / bosses (never towers, inhibitors or crystals). Add the mana pool to `NetworkHeroMotor` (MaxRuneEnergy 300, regen 6/s, `TrySpendMana`, `RestoreMana`, `HealServer`), expiring slow / damage-amp modifiers, and `ServerBlink` (bounds + `NavMesh.SamplePosition` + unblocked `NavMesh.Raycast`, same controller toggle as respawn). Expose cooldown-ready ticks + mana for the HUD (replicated via `ObserversRpc`).
5. **Input**: new `HeroAbilityInput.cs`: mouse aim ray from camera to ground plane, LMB/auto basic attack toward cursor (keep auto-target fallback), Q/W/E/R rune abilities + D/F summoner spells → server-validated casts, 0.35 s global lockout; Shift dash stays; ignore input while `GameScreensUI.IsBlocking` or the shop panel is open.
6. **Feedback**: per-ability cast VFX (short-lived, non-collider, additive quads/rings/particles reusing `CombatFX` / `RewardFXLibrary` / `BuffRingFX` patterns; colour per rune; Flash afterimage + ring), SFX through `AudioManager`, log cues `ABILITY CAST: ...`, `SUMMONER CAST: ...`, `FLASH BLOCKED ...`.
7. **HUD feed**: `MobaHUDController` drives `AbilitySlot0..3/Cooldown*` radial fills, `SpellSlot0..1/SpellCD*` from the local hero's `AbilityCaster`; hero bar resource bar shows mana/energy (`MP x/300`); level chip + XP bar ready for Phase 10.

Files: new `MobaCameraRig.cs`, `HeroAbilityInput.cs`, `SummonerSpells.cs`, `MobaSelfTestProbe.cs`, edited `AbilityAndRuneSystem.cs`, `NetworkHeroMotor.cs`, `MatchConfig.cs`, `MobaHUDController.cs`, `BainoviaSceneBuilder.cs` (`BuildHeroPrefab`, `CreateMobaNetwork`), `MatchBootstrap.cs`.
Gate: new `-kitprobe` run: Q/W/E/R each cast once (4 × `ABILITY CAST`, mana spent, cooldown ticks > 0), Flash valid blink (≤ 6.5 m, on NavMesh, `SUMMONER CAST: Flash ...`), Flash at a wall/off-mesh rejected (`FLASH BLOCKED ...`, cooldown still ready), Cinder Brand applied to a staged camp dummy (burn ticks logged), basic attack hits the dummy, `PROBE: KIT PASS`, 0 exceptions, 14/14 visual gates unchanged; capture a `kit_01..04` sequence at 1 s cadence with the follow camera showing the hero in lane.

### Phase 9 — Bots & 5v5 teams (P0, 2–3 passes)
Goal: 1 human + 4 allied bots vs 5 enemy heroes, all driven by an objective AI, on 3 lanes.

Tasks:
1. **Bot hero prefab**: `BuildBotHeroPrefab` (duplicate of Hero prefab with `NavMeshAgent`, `AbilityCaster`, `NetworkHeroMotor` or lightweight `BotHeroMotor`, team tint/ring blue ally vs red enemy, name labels "A1..A4"/"E1..E5"); add to spawnable prefabs and spawn list.
2. **Team roster data**: `MatchConfig`/`MobaRoster` (team, slot, lane 0–2, hero name, spawn offset, bot count) so staging 2v2 → 3v3 → 5v5 is one constant; default 5v5 after gates pass.
3. **Rewrite `UtilityBotBrain.cs`** (currently 94 lines, unwired): state machine PushLane / Farm / Fight / RetreatToSanctum / ContestColossus / SiegeStructure; lane waypoints from `MobaMap.BlueLanes`; target selection last-hit minions → enemy hero in range → tower/inhibitor/crystal when lane is pushed; avoid enemy tower aggro without own minions; cast via `AbilityCaster` with real aim points; buy items at shop when gold allows (Phase 10 hook); retreat at < 28 % HP to heal pad/sanctum.
4. **Perception & perf**: 4 Hz decision tick, shared overlap buffers, no per-frame `FindObjectsByType` in ticks (cache team lists); NavMeshAgents bound by `PrototypeNavMeshBaker` (`bound N agents` log grows with hero count).
5. **Team frames feed**: HUD blue/red side panels read the real 10 heroes (HP bars, levels, respawn countdown, dead tint); kill feed/scoreboard uses existing `MobaMatchState`.
6. **Boss/team buffs**: pit boss kills apply team-wide buff (`SetTeamDamageBuff`/`SetTeamRuneBuff` already on hero) to all heroes of the killer team.

Files: `Assets/_AI/Bots/UtilityBotBrain.cs`, new `BotHeroMotor.cs` (if not reusing `NetworkHeroMotor`), `MatchConfig.cs`, `MatchBootstrap.cs`, `MobaHUDController.cs`, `BainoviaSceneBuilder.cs`.
Gate: `-bottest` probe: 10 heroes alive, all 6 bot lanes assigned, ≥ 1 bot ability cast and ≥ 1 bot kill logged in 90 s, `bound` count = expected, 0 exceptions; 14/14 visual gates still PASS on `-lanedemo`; lane frame shows both teams; FPS ≥ 60 sampled over 10 s at 1080p.

### Phase 10 — Economy, progression, shop & runes (P1, 2 passes)
Goal: a real MOBA progression loop behind the HUD gold/XP/level/shop/rune panels.

Tasks:
1. **XP / levels**: `HeroProgression` on the hero (XP curve 1→15, max ~ 18 min), XP from nearby minion deaths (shared radius), hero kills/assists, camps/bosses; level-up → base stat growth (MaxHealth, PhysicalMight, ArcaneRunePower, DamageReduction), ability rank points (R at 6/11/16), HUD level chip + XP bar + ability slot `Level` labels live; bots pick ranks automatically.
2. **Gold**: passive trickle (~2 g/s), last-hit + kill + camp/boss gold already present, assist gold; starting gold; verify shop `TryBuyItem` path with HUD gold count; cap 6 items; add **sell** (70 % refund) and item icons (generate simple UI sprites in builder under `Assets/Generated/`).
3. **Shop UI**: open/close key (B) + at base only when in shop radius, close on walk-away, ESC closes, blocks hero input while open; item rows show icon/name/cost/bonus/owned; `ShopMsg` feedback; disable in menus.
4. **Runes**: create 5 `RuneItemSO` assets (Storm/Frost/Wind/Spirit/Blood or Forbidden capstone) with shard costs, stat passives and slot mutations; shard currency from camp/boss kills; rune socket panel/keys (e.g. `1..5` at base or a rune panel) calling `AbilityCaster.TrySocketRune`; mutations visibly change cooldown/damage/radius; HUD icon overlays per socketed rune.
5. **HUD**: `GoldCount`, `CreepScore`, `KDA`, item panel (6 slots + ward) driven from local hero; wave counter/time on top strip.

Files: new `HeroProgression.cs` / `RuneInventory.cs`, `NetworkHeroMotor.cs`, `MobaItems.cs`, `ShopPanelUI.cs`, `AbilityAndRuneSystem.cs`, `MobaHUDController.cs`, `BainoviaSceneBuilder.cs`.
Gate: `-econprobe`: hero gains gold passively, last-hits a minion (+gold +CS), kills a camp (+gold +XP), levels up twice (`LEVEL UP` ×2, XP bar), buys and sells an item at base, sockets 2 runes (`RUNE SOCKET`), then a Q cast shows mutated damage/cooldown; 0 exceptions; 14/14 visual gates PASS.

### Phase 11 — Match flow, results & menu/pause cleanup (P0/P1, 2 passes)
Goal: a complete, coherent match wrapper: start → play → win/lose → rematch, without legacy ARPG screens leaking into MOBA.

Tasks:
1. **MOBA screens**: dedicated `Screen.Victory` + `Screen.Defeat` (built in `GameScreensUI` when in MOBA mode): team-coloured title ("VICTORY"/"DEFEAT" + winning team), subtitle, match stats (duration, K/D/A, CS, gold, towers/inhibitors), buttons **Rematch** (scene reload straight into play, new match state, `timeScale = 1`) and **Main Menu**; remove `Time.timeScale = 0` before showing the screen or make screens run with unscaled time and restore on Rematch.
2. **MOBA main menu**: in MOBA mode show Play, Continue (if a save exists), Settings, Quit; hide ARPG "New Game/Load" slots unless they now create a MOBA session; update tagline ("Bainovia" + MOBA line); Pause keeps Resume / Settings / Restart Match / Quit to Main Menu; hide "Save Game" for MOBA (or save only settings); block Tab journal (or route Tab to a MOBA scoreboard) while in a match.
3. **Crystal / match over**: `CrystalController.Die` stops waves/towers, disables hero input, writes result to `MobaMatchState`, shows the MOBA Victory/Defeat screen; verify inhibitor respawn (180 s) and crystal damage guard (all 3 inhibitors dark) with logs.
4. **Pause integrity**: ESC ↔ Pause only when match running and not over; `GameScreensUI.IsBlocking` blocks hero input & bots; pause doesn't advance `MatchTime`.
5. **Save/Continue semantics for MOBA**: keep slot1.json compatibility; Continue from menu = start match (existing path verified in QA); document what is saved (settings, last result) and what is not (live match).

Files: `GameScreensUI.cs`, `CrystalController.cs`, `MobaMatchState.cs`, `MatchBootstrap.cs`, `GameMenuUI.cs` (Tab gating), `BainoviaSceneBuilder.cs` (`CreateUI` / menu copy).
Gate: `-matchprobe` (fast-forward kills all 3 red inhibitors + red crystal through `ApplyServerDamage`): log `MATCH OVER: ... crystal destroyed`, Victory screen frame sanity + "VICTORY" visible, Rematch reloads with `timeScale=1`, clock 00:00, 6 × wave 1 spawns again, 0 exceptions; menu→Continue QA step still PASS; 14/14 visual gates PASS.

### Phase 12 — Multiplayer decision & network hardening (P1/P2, 2 passes if LAN)
Decision required from owner (see §7): **bots-first** (recommended for v1) or **LAN multiplayer now**.
- If **bots-first**: freeze the local-server model, document the seam (server-authoritative `NetworkHeroMotor`, `LaneMinionUnit`, `TowerController`, `MinionWaveSpawner`; host-only structures), keep all gameplay changes server-side so a client can be added later without rework. Gate: doc + code comment + no regression.
- If **LAN**: host/join menu, Tugboat port config, client input/cast replication, convert `CrystalController` / `InhibitorController` / `CampEnemy` / `BossEnemy` to networked or server-routed objects, owner assignment (one human per team), disconnect handling. Gate: two local instances (host + client) capture + log proof, client sees 10 heroes, towers, crystal changes, and can cast/buy.

### Phase 13 — Audio & game-feel (P2, 1–2 passes)
Goal: replace placeholder-level audio and add feedback punctuation.
Tasks: complete `AudioManager` cue table for abilities (6), hits (melee/ranged/siege), minion death, tower shot, inhibitor/crystal break, level-up, purchase, rune socket, boss roar, victory/defeat stings, light music bed; wire every gameplay event to a cue; eliminate the disabled-audio-source startup warning; screen-shake/hit-stop hooks on abilities and crystal death (camera-only, small).
Gate: probe log lists the expected cue ids played (≥ 10 distinct in a match), 0 disabled-audio warnings, manual listen note in HANDOFF; 0 exceptions; visual gates PASS.

### Phase 14 — Hero & minion art upgrade (P2, 2–3 passes)
Goal: retire the legacy hero mesh and primitive minions while keeping the verified night look and thin gate margins.
Tasks:
1. **URSIAN retopo**: export the 30k mesh + 2K albedo/normal/ORM from the HANDOFF 12-20 temp work into `Assets/Models/ursian/` (or a new hero folder), rig to the existing Humanoid clips (free Blender; no AccuRIG), wire in `BuildHeroPrefab` with a saved standard material; keep collider/height (2.3 m) and rune ring.
2. **Spiks**: free Blender rig (26-bone plan in HANDOFF) + 10 clips (Idle/Walk/Run/…), export `spiks_lion.fbx` + 2K maps, use as a red/neutral champion/boss silhouette.
3. **Minions**: replace primitive stack with cleaner low-poly silhouettes (melee shield, ranged hood/staff, siege cart) under the same `CapsuleCollider`/`NavMeshAgent`, saved materials under `Assets/Generated/`.
4. **Gate margins**: raise thin margins (snow shadow B/G, red-half R−B, overview B, lane R) to ≥ 3 % headroom without drifting the target comparison; Thunder Wolf texture stays untouched pending owner.

Gate: 14/14 gates PASS with the margins above; before/after frames of hero + minions in lane; 0 exceptions; clean-LP / 0 holes check per HANDOFF workflow.

### Phase 15 — Onboarding, settings & performance (P2, 1–2 passes)
Goal: a first-time player understands the game and the build holds 60 fps.
Tasks:
1. **Controls / how-to-play** screen or first-match hint card (move WASD, aim mouse, Q/W/E/R/D/F, P shop, B recall, Shift dash, Esc pause), key labels read from one input map.
2. **Settings**: MOBA Settings (master/sfx/ambience volumes, resolution/fullscreen/quality already in journal — surface them from main menu/pause), persist to `PlayerPrefs`/settings file; verify audio sliders change `AudioManager`.
3. **Scoreboard**: Tab (or hold key) shows K/D/A/CS/gold/items for all 10 heroes + match time; replaces legacy journal in match.
4. **Performance**: FPS/frame-time probe over 10 s of 10-hero + 3-lane fight at 1920×1080 (target avg ≥ 60 fps, 1 % low ≥ 45); reduce bot/sensor overhead if needed; build size and load time note.
5. **Polish sweep**: cursor lock/hide in play, window title, quit cleanly, no orphan processes, 16:9 + 16:10 HUD anchors, UI scale at 1600×900 sanity frame.

Gate: fresh-profile scripted playthrough (menu → Play → move → cast → shop → objective → Victory → Rematch) passes end-to-end; FPS gate PASS; 14/14 visual gates PASS.

---

## 5. QA loop extensions (Phase 7 keeps running)

- `.\p7_run.ps1 -Build` stays the single entry point after every FullBuild. It already runs: FullBuild gate → lanedemo sequence → menu→Continue → metrics → screenshot copy on PASS.
- Add **probes** as separate player launches (each writes `Player_probe_<name>.log` into the iteration dir and prints `PROBE:` lines):
  - `-kitprobe` (Phase 8), `-bottest` (Phase 9), `-econprobe` (Phase 10), `-matchprobe` (Phase 11), optional `-perfprobe` (Phase 15).
  - Implement in a dedicated `MobaSelfTestProbe.cs` (scene object added by the builder, only active when the flag is passed; keep `Phase6DemoProbe` untouched for Phase 6 evidence).
- `p7_metrics.py` gains a **gameplay** section: required `PROBE:` lines per enabled probe, 0 exceptions/NullReference per probe log, FPS thresholds from `-perfprobe`; verdict = visual gates (14/14) + health + post-Continue + gameplay probes.
- Visual gates remain frozen as regression protection: no phase may drop below 14/14 or the liveness checks. Keep the old iterations untouched under `verify_shots/dreamloop/`.

---

## 6. Suggested pass budget

| Phase | Priority | Passes (est.) | Depends on |
|---|---|---|---|
| 8 Hero kit + camera | P0 | 2–3 | — |
| 9 Bots & 5v5 teams | P0 | 2–3 | 8 (AbilityCaster on hero) |
| 10 Economy, XP, shop, runes | P1 | 2 | 8, 9 (gold/XP sources) |
| 11 Match flow & screens | P0 | 2 | 9 (bots to end a match), 10 (stats) — can start after 9 |
| 12 Multiplayer (decision) | P1/P2 | 1–2 | 8–11 |
| 13 Audio & feel | P2 | 1–2 | 8–11 |
| 14 Hero/minion art | P2 | 2–3 | can run in parallel to 10–11 |
| 15 Onboarding, settings, perf | P2 | 1–2 | 8–11 |

Milestone **Playable Match v1** = Phases 8–11 done and §3 DoD met.

---

## 7. Open questions for owner

1. **Multiplayer scope for v1**: bots-first single-player (1 human + 4 ally bots vs 5 enemy bots — recommended, fastest to a fun match) or LAN 5v5 humans now (Phase 12 expanded)?
2. **Team size staging**: okay to bring bots up as 1v1 → 3v3 → 5v5 behind a config, with 5v5 as the default once gates pass?
3. **Match length**: full MOBA pacing (~15–20 min) or a shorter brawl (~6–8 min, faster XP/gold, lower structure HP)?
4. **Hero roster**: Kaelar only with 6 rune abilities (Storm/Frost/Wind/Spirit/Blood/Forbidden) for v1, or multiple heroes?
5. **Menu model**: do we drop ARPG save slots from the MOBA main menu (Play / Continue / Settings / Quit) and keep slot1.json only as a legacy-compatible "Continue" + settings store?
6. **Ability mapping** — **resolved 2026-12-28 (owner directive)**: take inspiration from League of Legends summoner spells (Flash, Exhaust, Ignite and the rest); **Flash is required**; the rest may be original ideas that don't break the game flow or the game. Adopted as the kit in **§10** (Q/W/E/R rune abilities, D/F summoner spells with Flash mandatory + one original pick). Remaining sub-question: is **Cinder Brand** the right default F spell, or should the default be Rimebind / Mender's Pulse?
7. **Art priority**: URSIAN retopo export (hero) first or Spiks rig (a second character silhouette) first?
8. **Bots difficulty**: one difficulty for v1 or Easy/Normal/Hard selector?

---

## 8. Guardrails (carried forward + new)

- **Concurrency**: Hermes edits `HANDOFF.md` and `BainoviaSceneBuilder.cs` and launches builds. Re-check size/mtime and the target region before editing; HANDOFF is append-only; run FullBuild serially (kill stale Unity/Bainovia, remove `Temp\UnityLockfile`).
- **Scene builder is the source of truth**: prefab/scene materials must be saved assets (`MakeStdMaterial` / `SaveMobaMaterial`) under `Assets/Generated/`; never rely on in-memory `MakeMat` in prefabs.
- **Don't break the verified visual QA**: `-lanedemo` cameras, gate geometry, `ov_*`/`ln_*` capture timing, and the 14/14 gates stay as they are; new camera/features must not alter the gate frames' look without re-baselining the target on purpose.
- **Don't break the legacy ARPG**: LegacyWorld, ARPG camera defaults (15.5 / 46 / 45), legacy HUD/menus stay intact behind the MOBA mode.
- **Don't break gameplay data**: map coordinates, lane widths, turret/inhibitor/crystal values, spawner cadence, NavMesh coverage stay valid; balance changes go through `MatchConfig`/`MobaMap` constants with probes updated.
- **Keep the 12/28 runtime fixes**: HUD refs bind lazily after the HUD becomes active; scene `NetworkManager` stays scene-owned (`_dontDestroyOnLoad = false`) so scene reload (Continue/Rematch) cleanly restarts the server.
- **Free/open-source only**: Blender 4.5, PIL/numpy, Unity primitives, existing project GLBs/WAVs, procedural textures. No paid APIs, no AccuRIG.
- **Thunder Wolf texture** pending owner — do not judge or replace it.
- **HANDOFF after every step**; screenshots only with sanity check + metrics; no commit unless asked.

---

## 9. First 10 actions (next session checklist)

1. Read `HANDOFF.md` tail + `Docs/Bainovia_Next_Phases_Megaplan.md`; re-check no Unity/Bainovia process is running.
2. Start **Phase 8** (§10 kit): add `AbilityDefinitionSO` builder helper + 4 assets (Q Storm Lance / W Frost Bloom / E Wind Surge / R Spirit Verdict) and `SummonerSpells.cs` (Flash mandatory on D + default Cinder Brand on F); extend `AbilitySlot` with `SkillW`, `SpellD`, `SpellF` and the line-pierce / self-buff geometries.
3. Wire `AbilityCaster` + `HeroAbilityInput` + mana pool (`NetworkHeroMotor`), `ServerBlink` (NavMesh/bounds validated), expiring slow/amp modifiers and cooldown getters on `Hero.prefab` in `BuildHeroPrefab`; block input when `GameScreensUI.IsBlocking` or the shop is open.
4. Add `MobaCameraRig.cs` (hero follow, zoom, edge pan/lock); keep `-lanedemo` fixed cameras untouched.
5. Feed `MobaHUDController` cooldown overlays + resource bar from the local hero; check `-lanedemo` HUD still passes gates.
6. Add `MobaSelfTestProbe` with `-kitprobe` (6 casts + basic attack + 0 exceptions) and run `.\p7_run.ps1 -Build` on the new iteration.
7. Visual check of `kit_01..04` frames + log; append HANDOFF; then start **Phase 9** (`UtilityBotBrain` rewrite + bot hero prefab + roster staging 2v2→5v5).
8. While Phase 9 cooks, ask the owner §7 questions 1–4 (multiplayer scope, match length, roster, menu model).
9. After 9: **Phase 10** (XP/levels/passive gold/sell/item icons/rune sockets) then **Phase 11** (Victory/Defeat screens + MOBA main menu + Rematch probe).
10. Re-run the full QA loop after each FullBuild; keep `gameplay_screenshot.png` updated from the newest PASSing iteration.

---

## 10. Appendix — Ability & Summoner-Spell Kit v1 (owner directive, 2026-12-28)

> Owner: "Get inspired from League (Flash, Exhaust, Ignite and the rest). I need Flash. The rest can be an original idea that won't break the game flow and the game in general."

### 10.1 Slot grammar (matches the HUD slots that already exist)

| Key | HUD slot | Category | Ability | Identity |
|---|---|---|---|---|
| Q | `AbilitySlot0` | Storm rune | **Storm Lance** | Lightning line skillshot toward the cursor; pierces every enemy in the line |
| W | `AbilitySlot1` | Frost rune | **Frost Bloom** | Ground-target frost burst that chills and slows everyone inside |
| E | `AbilitySlot2` | Wind rune | **Wind Surge** | Self buff: speed surge that clears slows and charges the next basic attack |
| R | `AbilitySlot3` | Spirit rune | **Spirit Verdict** | Ultimate: delayed spirit eruption that marks enemies to take more damage |
| D | `SpellSlot0` | Summoner spell | **Flash** (required, default D) | Instant short blink toward the cursor, validated on walkable ground |
| F | `SpellSlot1` | Summoner spell | **Cinder Brand** (default) — or Rimebind / Wardspark / Mender's Pulse | One original second summoner spell (see 10.3) |

Rune abilities (Q/W/E/R) are the hero's kit and follow the rune lore in `Magic_Runes_System.md` (Storm/Frost/Wind/Spirit). Summoner spells (D/F) are League-inspired: Flash is mandatory; everything else is original Bainovia design, built to be simple, server-validated and flow-safe.

### 10.2 Rune abilities — numbers (first pass, tuned via `-kitprobe`)

| Ability | Delivery | Type | Range / radius | Damage | Rider / CC | CD | Energy |
|---|---|---|---|---|---|---|---|
| **Q Storm Lance** | line skillshot (8 m long, 1.2 m wide; one-shot overlap sweep) | Arcane | 8 m | 70 + 0.60 × Arcane Power | — | 5.5 s | 35 |
| **W Frost Bloom** | ground circle AoE, instant | Arcane | cast 7 m, radius 2.5 m | 60 + 0.40 × Arcane Power | 35 % slow for 1.5 s | 10 s | 45 |
| **E Wind Surge** | self buff, instant | — | self | next basic attack within 4 s: +40 Arcane (flat) | +35 % MoveSpeed 2.5 s, clears slows; next hit applies 15 % slow 1 s | 14 s | 30 |
| **R Spirit Verdict** | ground circle AoE after 0.6 s windup (telegraphed ring) | Arcane | cast 8 m, radius 4 m | 160 + 0.90 × Arcane Power | 30 % slow 1.2 s; +12 % `DamageAmp` for 3 s | 60 s | 100 |

- Hero base stats added in Phase 8: `MaxRuneEnergy` 300, `EnergyRegen` 6 /s, `ArcaneRunePower` 50 (with existing 600 HP, 50 Might, 4.4 m/s, 1.0 aspd). Mana shows in the HUD `MP x/300` bar.
- Targeting: aim = cursor ray → ground plane (hero feet height). Out-of-range aims clamp to max range. Structures are never valid targets.
- Slow / DamageAmp riders are expiring `StatModifier`s (`MoveSpeed` percent, `DamageAmp` flat) — the same mechanism items and buffs already use; re-application refreshes, never stacks.

### 10.3 Summoner spells (D/F) — Flash mandatory, the rest original

| Spell | LoL inspiration | Effect (server-validated) | CD | Target / range |
|---|---|---|---|---|
| **Flash** (always equipped, default D) | Flash | Instant blink toward the cursor, up to **6.5 m**. Destination clamped to 6.5 m, to map bounds (`|x|,|z| ≤ 97`) and snapped to NavMesh (`SamplePosition` ≤ 1.2 m). If `NavMesh.Raycast(hero → dest)` is blocked or no walkable spot is found, the cast is **rejected with no cooldown and no effect** (`FLASH BLOCKED`). Blocked while stunned / rooted / silenced / dead. | 90 s | self, cursor |
| **Cinder Brand** (default F) | Ignite | Enemy hero or jungle monster ≤ 6.5 m under cursor: 40 True damage/s for 3 s (120 total) + 40 % healing reduction for 3 s. If the target dies while branded, this spell's cooldown is reduced by 30 s. Cannot target structures. | 75 s | single enemy hero / monster |
| **Rimebind** (alternative) | Exhaust | Enemy hero ≤ 6.5 m: 35 % slow + −30 % damage dealt (`DamageAmp −0.30`) for 2.5 s. | 100 s | single enemy hero |
| **Wardspark** (alternative) | Smite | Jungle monster only (`CampEnemy` / `BossEnemy`) ≤ 7 m: 350 True damage; if it kills: heal 10 % max HP and +15 gold. Cannot target heroes, minions or structures. | 60 s | single monster |
| **Mender's Pulse** (alternative) | Heal / Ghost | Self + allied heroes within 6 m: heal 18 % max HP over 2 s and +25 % MoveSpeed for 1.6 s. | 90 s | self + allies |

Rules: exactly 2 summoner spells equipped (D/F); **Flash is always one of them in v1** (owner requirement). The second slot defaults to Cinder Brand and is switchable via `MatchConfig` (loadout UI comes with the Phase 11 menu). Summoner spells cost 0 energy, ignore AbilityHaste and rune mutations (fixed cooldowns = predictable balance), and share a 0.35 s global cast lockout with rune abilities to prevent input-burst double casts from one keypress.

### 10.4 Why this kit cannot break the match flow (design invariants)

1. **Server-authoritative, validated casts.** Every cast is a `[ServerRpc]` `(slot, aimPoint, tick)` request checked on the server: caster alive, not stunned/silenced, cooldown tick elapsed, enough mana, range clamped, legal target type/team. An invalid request does nothing and costs nothing (no cooldown, no mana). Cooldown-ready ticks are replicated back to the owner (`ObserversRpc`) for the HUD.
2. **No displacement or hard CC on other units.** No knockbacks, pulls, roots, stuns, fears or suppress on any target — only slows, a DoT mark, damage amp/reduction and self movement. Minions / bots (`NavMeshAgent`) and the hero (`CharacterController`) can never be pushed off the NavMesh or out of bounds; minion/tower targeting and aggro logic stay byte-for-byte untouched.
3. **Flash only ever lands on walkable ground.** Server checks `NavMesh.Raycast` (unblocked straight line), `NavMesh.SamplePosition` (≤ 1.2 m snap) and map bounds; the move uses the same `_controller.enabled = false; position = dest; enabled = true` sequence respawn already uses, applied on server and mirrored to the owner/observers via `ObserversRpc`. A failed check rejects the cast and leaves the cooldown ready.
4. **Pace and structures untouched.** Abilities and summoner spells can only affect `NetworkHeroMotor` (enemy team), `LaneMinionUnit`, `CampEnemy` and `BossEnemy`. Towers, inhibitors and crystals keep their exact HP/damage/respawn values and can only be damaged the way they are today (minions). Spawner cadence, gold/CS rules, boss timers and match clock are not modified.
5. **No new persistent objects or colliders.** AoE / line hits are one-shot overlap queries at cast time (reusing the existing `_hitBuffer`); VFX are short-lived (≤ 1.2 s), non-collider renderers/particles with capped counts and saved materials under `Assets/Generated/` (60 fps guardrail).
6. **Bounded numbers.** Max range 8 m (R) / 6.5 m (Flash) inside an 8 m lane, 12 m bridge and 200 m map; cooldowns 5.5–90 s; energy costs 30–100 against a 300 pool at 6 /s; repeated effects refresh durations instead of stacking (one source id per effect).
7. **Input isolation.** `HeroAbilityInput` only reads Q/W/E/R/D/F when `!GameScreensUI.IsBlocking` (no menu, pause, Defeat/Ending), the shop panel is closed and no text field is focused. Mouse aim never moves the hero; Shift dash and WASD stay exactly as today. Legacy ARPG input components are not touched.
8. **Visual gates & `-lanedemo` untouched.** `-lanedemo` keeps its fixed cameras and capture cadence; the new HUD feeds only replace the cooldown-overlay fill values and mana text (same layout/colours), so the 14 numeric gates must stay 14/14.

### 10.5 Implementation map (Phase 8)

- `_Abilities/Core/AbilityAndRuneSystem.cs`: extend `AbilitySlot` (`SkillW = 5, SpellD = 6, SpellF = 7`; existing values unchanged), `AbilityGeometry` (`LinePierce = 4, SelfBuff = 5`), `_equippedAbilities` indexed by slot; add line-pierce sweep, ground-circle with windup, self-buff; apply slow / DamageAmp riders as expiring `StatModifier`s; mana gate via `NetworkHeroMotor.TrySpendMana`; cooldown replication; per-cast logs.
- `_Abilities/Core/SummonerSpells.cs` (new): `SummonerSpellId { Flash, CinderBrand, Rimebind, Wardspark, MendersPulse }`, static definition table + validation/execute helpers, `FLASH BLOCKED` / `SUMMONER CAST` logs.
- `_Heroes/Movement/NetworkHeroMotor.cs`: mana pool (`_mana`, `_maxMana = 300`, 6 /s regen, `TrySpendMana`, `RestoreMana`, `HealServer`), expiring slow / DamageAmp helpers mirrored to observers, `ServerBlink(Vector3 dest)` + `ObserversRpcBlink`, `Mana` / `MaxMana` properties, "next basic attack charged by Wind Surge" hook in `TryBasicAttack`.
- `_Core/Data/MatchConfig.cs` + `Resources/MatchConfig.asset`: `SummonerSpells[2]` = `[Flash, CinderBrand]`, hero base stats (300 mana, 6 /s regen, 50 arcane power).
- `_Heroes/Movement/HeroAbilityInput.cs` (new): mouse aim, Q/W/E/R/D/F, 0.35 s lockout, menu/shop gates; optionally LMB "attack-move toward cursor" on top of the existing auto-attack timer.
- `_Core/Netcode/MobaSelfTestProbe.cs` (new, `-kitprobe`, inert otherwise): stages hero at a camp dummy, casts Q/W/E/R, Flash valid hop across the lane (log distance, on-NavMesh check, controller grounded), Flash into a lane wall (must log `FLASH BLOCKED` and keep cooldown ready), Cinder Brand burn ticks, mana spent, cooldown ticks > 0, `PROBE: KIT PASS`, 0 exceptions.
- `BainoviaSceneBuilder.cs`: `BuildHeroPrefab` adds `AbilityCaster` (4 ability assets + 2 summoner spells + `_targetMask`), `HeroAbilityInput`, `MobaSelfTestProbe`; 4 `AbilityDefinitionSO` assets saved under `Assets/Resources/Abilities/`; `MatchConfig.asset` gets the loadout; FX materials under `Assets/Generated/`.
- `_UI/HUD/MobaHUDController.cs`: drive `AbilitySlot0..3/Cooldown*` and `SpellSlot0..1/SpellCD*` radial fills + cooldown seconds text, resource bar (`MP x/300`), Flash-ready tint; skip while refs are null (lazy bind stays).
- QA: `p7_metrics.py` gains a gameplay section that requires the `-kitprobe` log lines (`ABILITY CAST` ×4, `SUMMONER CAST: Flash`, `FLASH BLOCKED`, `SUMMONER CAST: CinderBrand`, `PROBE: KIT PASS`, 0 exceptions).

### 10.6 Kit open sub-questions (non-blocking; defaults chosen)

1. Default second summoner spell: **Cinder Brand** (chosen; alternatives Rimebind / Wardspark / Mender's Pulse).
2. Flash on D by default (F swap allowed) — chosen.
3. Ability/lore names (Storm Lance, Frost Bloom, Wind Surge, Spirit Verdict, Cinder Brand, Rimebind, Wardspark, Mender's Pulse) are placeholders the owner can rename without touching code beyond the display strings.

---

## Phase 16 — HUD and screens finished (P1, 1–2 passes)

Goal: complete the in-match HUD and screen flow so a first-time player can read the game.

Tasks:
1. **Tab scoreboard**: hold Tab to show K/D/A/CS/gold/items for all 10 heroes + match time; replaces the legacy journal while in a match (already gated in Phase 12).
2. **Controls / how-to-play screen**: a first-match hint card (move WASD, aim mouse, Q/W/E/R/D/F, P shop, B recall, Shift dash, Esc pause), key labels read from one input map.
3. **Cursor lock/hide in play**: lock and hide the cursor during a match; free it on pause/menu.
4. **Window title**: set the application window title to "Bainovia".
5. **HUD anchors**: 16:9 + 16:10 HUD anchors; UI scale sanity frame at 1600×900.
6. **Shop on B key**: open/close the shop panel with B (already auto-opens near shop; add explicit toggle).
7. **Rune socket panel in HUD**: show socketed runes and allow socketing from the HUD.
8. **Item icons**: simple shape sprites generated in the builder under `Assets/Generated/`; no new art files.

Files: `GameMenuUI.cs`, `GameScreensUI.cs`, `MobaHUDController.cs`, `ShopPanelUI.cs`, `BainoviaSceneBuilder.cs`.

Gate: fresh-profile playthrough menu → Play → move → cast → shop → objective → Victory → Rematch passes end-to-end; 14/14 visual gates PASS; `-matchprobe` and `-perfprobe` PASS.

## Phase 17 — Bots get smarter (P1, 2 passes)

Goal: bots buy items, socket runes, farm camps, retreat, and the team frames show the real 10 heroes.

Tasks:
1. **Bots buy items**: when gold allows, bots walk to shop and buy a fitting item.
2. **Bots socket runes**: bots socket 2 runes at base.
3. **Bots farm camps**: bots path to neutral camps when lane is pushed.
4. **Bots retreat**: retreat to sanctum below 28 % HP, heal, return.
5. **Team frames**: HUD team frames driven by the real 10 heroes (names, levels, health bars).

Files: `UtilityBotBrain.cs`, `MobaHUDController.cs`, `BainoviaSceneBuilder.cs`.

Gate: `-bottest` extended: ≥ 1 bot buys an item, ≥ 1 bot sockets a rune, ≥ 1 bot farms a camp, ≥ 1 bot retreats, team frames show 10 heroes; 0 exceptions; 14/14 visual gates PASS.

## Phase 18 — Spiks is a playable character (P1, 2 passes)

Goal: Spiks becomes a second playable hero like Kaelar, and the Spiks camp becomes a small "Spikling" camp.

Tasks:
1. **Spikling camp**: replace the Spiks camp with a new small camp "Spikling": small jagged rock creature, uses the Spiks model at about 1.2 m, 500 HP, 15 damage, 60 gold, 90 s respawn, one per camp, same 4 places: blue (-66, 40) and (36, -64), red mirror. All numbers in `MobaMap.cs`.
2. **Spiks hero**: picked like Kaelar. Add a second hero prefab using the existing Spiks model (scaled to hero size), with the same kit hooks (Q/W/E/R/D/F) and a distinct colour. Mirror rule still holds (blue data, red computed).
3. **Hero select**: main menu / match start lets the player pick Kaelar or Spiks.

Files: `MobaMap.cs`, `BainoviaSceneBuilder.cs`, `NetworkHeroMotor.cs`, `MatchBootstrap.cs`, `GameScreensUI.cs`.

Gate: `-spiksprobe`: Spiks spawns, casts Q, kills a minion, buys an item; Spikling camp spawns and respawns; mirror check (red = mirror of blue); 0 exceptions; 14/14 visual gates PASS.

## Phase 19 — Game feel and polish (P2, 1–2 passes)

Goal: add feedback punctuation and fix small feel issues.

Tasks:
1. **Screen shake**: small camera shake on kills and crystal break.
2. **Hit stop**: brief freeze on kill / crystal break.
3. **Basic attack feedback**: animation or sound hook on the basic attack (use existing melee_swing/melee_hit cues).
4. **Minimap ping**: Tab key or click to ping a spot on the minimap.
5. **Level 15 tune**: adjust XP curve so level 15 lands around 18 min.
6. **Slow effects off**: remove slow where nothing moves (cleanup).

Files: `CameraController.cs`, `BainoviaCharacterController.cs`, `NetworkHeroMotor.cs`, `MobaHUDController.cs`.

Gate: `-feelprobe`: screen shake fires on kill, hit stop on crystal break, ping visible, 0 exceptions; 14/14 visual gates PASS.

## Phase 20 — Release pass (P0, 1 pass)

Goal: leave the repo ready for a git commit.

Tasks:
1. **Fresh FullBuild**: run `BainoviaSceneBuilder.FullBuild`, require `Total errors: 0` and `BAINOVIA BUILD SUCCEEDED`.
2. **Run every probe**: `-kitprobe`, `-bottest`, `-econprobe`, `-matchprobe`, `-audioprobe`, `-perfprobe`, `-spiksprobe`, `-feelprobe` in one go; write one results file `verify_shots/release/results.txt`.
3. **Update HANDOFF.md and docs**: final entry summarising all phases 8–20.
4. **Repo ready**: no temporary probes left in Assets (remove probe .meta files if unused), no debug logs, clean working tree ready for commit (do not commit).

Files: all. Gate: every probe PASS, 14/14 visual gates PASS, 0 exceptions, `BAINOVIA BUILD SUCCEEDED`.


## Phase 21 — Real art pass (P2, 1 pass)

Goal: make UI and heroes read clearly using only existing models, no new art files.

Tasks:
1. **Hero silhouettes**: Ursian (werebear) and Spiks (lion) readable at match distance (26-56 m). Adjust model scale/pose in `BuildHeroPrefab` so each hero's outline is distinct. Use existing models only.
2. **UI polish**: tighten HUD layout, minimap icons, scoreboard rows using existing Text/Image components. No new textures.
3. **Camp/boss markers**: distinct shapes for Spikling camps and boss using existing primitive meshes.

Files: `BainoviaSceneBuilder.cs`, `MobaHUDController.cs`, `MobaMap.cs`. Gate: `-artprobe` (heroes distinct at 30 m, 0 exceptions), 14/14 visual gates PASS.

## Phase 22 — Combat depth (P2, 1 pass)

Goal: add combat feedback and impact without new art.

Tasks:
1. **Attack animation hooks**: trigger melee swing/hit cues on basic attack (already wired); add hit reaction (brief stun flash) on the target.
2. **Ability impact FX**: reuse existing particle prefabs (Burst, FrostBurst) for Q/W/E/R impacts.
3. **Damage numbers**: floating text above damaged units using existing UI Text.

Files: `NetworkHeroMotor.cs`, `AbilityCaster.cs`, `MobaHUDController.cs`. Gate: `-combatprobe` (damage numbers visible, hit reactions fire, 0 exceptions), 14/14 visual gates PASS.

## Phase 23 — Map life (P2, 1 pass)

Goal: show map information on the HUD and minimap.

Tasks:
1. **Ward spots**: mark wardable spots on the minimap using existing dots.
2. **Jungle timers**: show camp respawn timers on the minimap.
3. **Boss/camp timers on HUD**: display next boss spawn and camp timers in the HUD.

Files: `MobaHUDController.cs`, `MobaMap.cs`, `CampEnemy.cs`. Gate: `-mapprobe` (timers visible, ward spots shown, 0 exceptions), 14/14 visual gates PASS.

## Phase 24 — Bot difficulty and practice mode (P2, 1 pass)

Goal: let a solo player choose bot difficulty and practice.

Tasks:
1. **Bot difficulty levels**: Easy/Normal/Hard adjust bot reaction time, accuracy, and aggression in `UtilityBotBrain`.
2. **Practice mode**: a solo lane with no bots, infinite gold/XP, for learning abilities. Toggle via menu.

Files: `UtilityBotBrain.cs`, `GameMenuUI.cs`, `MatchBootstrap.cs`. Gate: `-practiceprobe` (practice mode starts, bots scale with difficulty, 0 exceptions), 14/14 visual gates PASS.

## Phase 25 — Save, settings and first-run polish (P2, 1 pass)

Goal: clean first-run experience and persistent settings.

Tasks:
1. **Settings panel**: volume, graphics quality, keybinds. Persist to PlayerPrefs.
2. **Match history**: save last 10 matches (winner, duration, KDA) to PlayerPrefs.
3. **First-run flow**: show a short tutorial overlay on first launch; skip on subsequent runs.

Files: `GameSaveSystem.cs`, `GameMenuUI.cs`, `GameScreensUI.cs`. Gate: `-saveprobe` (settings persist, history saved, first-run overlay shows once, 0 exceptions), 14/14 visual gates PASS.

## Phase 26 — Menu and hero select cleanup (P1, 1 pass)

Goal: make the main menu and hero select read as a MOBA, not the old ARPG.

Tasks:
1. **Main menu copy**: replace "North of the storm. Home of the werebear." with a MOBA tagline; rename "New Game"/"Load" to "Play"/"Continue" in MOBA mode; hide ARPG slot buttons unless in ARPG mode.
2. **Hero select descriptions**: show a short line for each hero (Kaelar: storm werebear, Spiks: lion assassin) plus a colour swatch; add a back button.
3. **Hero preview**: tint the selected hero's aura in the select panel.

Files: `GameScreensUI.cs`, `HeroSelectUI.cs`. Gate: `-menuprobe` (menu shows MOBA copy, hero select shows 2 heroes with descriptions, 0 exceptions), 14/14 visual gates PASS.

## Phase 27 — First minute and laning (P1, 1 pass)

Goal: a new player knows where to go and what to do in the first minute.

Tasks:
1. **Tutorial hint card**: on first match, show "Move WASD, attack auto, Q/W/E/R abilities, P shop, B recall, Esc pause" for 8 s; skip on subsequent matches via PlayerPrefs.
2. **Lane markers**: draw a small marker on the minimap for each lane midpoint; highlight the selected lane.
3. **CS feedback**: show a small "+gold" popup on last hit.

Files: `GameScreensUI.cs`, `MobaHUDController.cs`, `NetworkHeroMotor.cs`. Gate: `-laneprobe` (hint card shows, lane markers visible, CS popup fires, 0 exceptions), 14/14 visual gates PASS.

## Phase 28 — Fighting and shop (P1, 1 pass)

Goal: combat and shopping feel complete.

Tasks:
1. **Kill feedback**: "First Blood" / "Double Kill" announcement text on the HUD for 3 s; play a kill cue.
2. **Item icons**: generate simple shape sprites for the 6 items in the builder; show them in the shop and item slots.
3. **Sell button**: add a sell button in the shop panel (70 % refund, already in code).

Files: `MobaHUDController.cs`, `ShopPanelUI.cs`, `BainoviaSceneBuilder.cs`. Gate: `-fightprobe` (kill announcement shows, item icons visible, sell works, 0 exceptions), 14/14 visual gates PASS.

## Phase 29 — Timers and match flow (P0, 1 pass)

Goal: a complete match wrapper with clear timers and a real end screen.

Tasks:
1. **Wave timer**: show "Next wave in Xs" on the HUD.
2. **Inhibitor respawn timer**: show respawn countdown on the minimap for dead inhibitors.
3. **Victory/Defeat screens**: replace legacy Defeat with MOBA Victory/Defeat screens showing duration, K/D/A, CS, gold, towers; buttons Rematch and Main Menu; Rematch reloads with timeScale=1.
4. **Crystal break**: stop waves/towers, disable input, show screen.

Files: `GameScreensUI.cs`, `CrystalController.cs`, `MobaMatchState.cs`, `MobaHUDController.cs`. Gate: `-matchflowprobe` (wave timer visible, Victory screen shows on crystal break, Rematch works, 0 exceptions), 14/14 visual gates PASS.

## Phase 30 — Persistence and first-run (P2, 1 pass)

Goal: a returning player sees their history and settings are remembered.

Tasks:
1. **Match history UI**: show last 10 matches (result, duration, KDA) in the main menu.
2. **First-run overlay**: show a short tutorial on first launch; mark done in PlayerPrefs.
3. **Settings from menu**: surface volume/quality sliders in the main menu pause settings.

Files: `GameMenuUI.cs`, `GameScreensUI.cs`, `GameSaveSystem.cs`. Gate: `-persistprobe` (history shows, first-run overlay shows once, settings persist, 0 exceptions), 14/14 visual gates PASS.

## Phase 31 — Audio and music (P1, 1 pass)

Goal: a match has music and sound settings work.

Tasks:
1. **Match music**: play a looping ambient track during a match; stop on crystal break.
2. **Mute toggle**: M key toggles all audio; show icon state.
3. **Volume sliders**: wire master/sfx/ambience sliders in GameMenuUI to AudioManager.

Files: `AudioManager.cs`, `GameMenuUI.cs`, `CrystalController.cs`. Gate: `-audioprobe2` (music plays, mute works, sliders change volume, 0 exceptions), 14/14 visual gates PASS.

## Phase 32 — Performance and polish (P2, 1 pass)

Goal: stable frame rate on the full map.

Tasks:
1. **Minion pooling**: reuse minion GameObjects instead of instantiate/destroy.
2. **Camera culling**: disable renderers far from camera.
3. **Particle cleanup**: remove finished particle systems.

Files: `MinionWaveSpawner.cs`, `LaneMinionUnit.cs`, `MobaCameraRig.cs`. Gate: `-perfprobe2` (avg fps >= 45, 0 exceptions), 14/14 visual gates PASS.

## Phase 33 — Bot coordination (P2, 1 pass)

Goal: bots feel like a team.

Tasks:
1. **Lane assignment**: each bot picks a lane at match start and stays.
2. **Group push**: bots in same lane move together.
3. **Retreat**: bot retreats to base when HP < 30%.

Files: `UtilityBotBrain.cs`, `MatchBootstrap.cs`. Gate: `-botcoordprobe` (bots assigned lanes, group push visible, retreat triggers, 0 exceptions), 14/14 visual gates PASS.

## Phase 34 — Balance pass (P2, 1 pass)

Goal: a fair 20-minute match.

Tasks:
1. **Tune MobaMap**: minion gold, XP, tower damage, inhibitor respawn.
2. **Hero stats**: base HP, damage, speed for both heroes.
3. **Camp rewards**: gold/XP for jungle camps.

Files: `MobaMap.cs`. Gate: `-balanceprobe` (match length 15-25 min, no runaway, 0 exceptions), 14/14 visual gates PASS.

## Phase 35 — Final release (P3, 1 pass)

Goal: ship-ready build.

Tasks:
1. **Credits screen**: show credits on main menu.
2. **Version string**: display version number.
3. **Clean first-run**: ensure no debug logs in release.

Files: `GameScreensUI.cs`, `BainoviaSceneBuilder.cs`. Gate: `-releaseprobe2` (credits show, version shows, 0 debug spam, 0 exceptions), 14/14 visual gates PASS.

## Phase 36 — LAN multiplayer seam (P1, 1 pass)

Goal: document and verify the multiplayer seam for future LAN play.

Tasks:
1. **Seam doc**: update Docs/Multiplayer_Seam.md with current state and gaps.
2. **Host/join UI**: add placeholder host/join buttons in main menu (disabled).
3. **Networked hero sync**: verify hero positions sync over FishNet.

Files: `Docs/Multiplayer_Seam.md`, `GameScreensUI.cs`, `MatchBootstrap.cs`. Gate: `-lanprobe` (seam doc updated, UI present, 0 exceptions), 14/14 visual gates PASS.

## Phase 37 — Ranked and MMR (P2, 1 pass)

Goal: a simple ranked ladder.

Tasks:
1. **MMR storage**: store MMR in PlayerPrefs.
2. **Match result updates MMR**: win +25, loss -15.
3. **Rank display**: show rank tier on main menu.

Files: `GameSaveSystem.cs`, `GameScreensUI.cs`. Gate: `-rankedprobe` (MMR updates, rank shows, 0 exceptions), 14/14 visual gates PASS.

## Phase 38 — Chat (P2, 1 pass)

Goal: in-match chat.

Tasks:
1. **Chat panel**: toggle with Enter, send with Enter.
2. **Chat history**: show last 20 messages.
3. **Mute**: mute individual players.

Files: `MobaHUDController.cs`. Gate: `-chatprobe` (chat sends, history shows, mute works, 0 exceptions), 14/14 visual gates PASS.

## Phase 39 — Replay system (P3, 1 pass)

Goal: record and replay matches.

Tasks:
1. **Record**: save match inputs to file.
2. **Replay**: load and play back.
3. **Speed control**: 1x/2x/4x.

Files: `GameSaveSystem.cs`, `MatchBootstrap.cs`. Gate: `-replayprobe` (record works, replay plays, speed changes, 0 exceptions), 14/14 visual gates PASS.

## Phase 40 — Spectator mode (P3, 1 pass)

Goal: watch a match without playing.

Tasks:
1. **Spectator camera**: free camera with WASD.
2. **Player list**: show all players with stats.
3. **Toggle**: F1 to enter spectator.

Files: `MobaCameraRig.cs`, `MobaHUDController.cs`. Gate: `-spectatorprobe` (spectator camera works, player list shows, 0 exceptions), 14/14 visual gates PASS.

## Phase 41 — Solo core match fixes (P1, 1 pass)

Goal: fix the two worst things a solo player feels in a match.

Tasks:
1. **CharacterController warning**: guard movement simulation when the controller is inactive or the hero is dead.
2. **Bot item buying**: bots now buy items continuously instead of only one.

Files: `NetworkHeroMotor.cs`, `UtilityBotBrain.cs`. Gate: `-kitprobe` (0 exceptions), 14/14 visual gates PASS.

## Phase 42 — Solo core match fixes 2 (P2, 1 pass)

Goal: fix three more things a solo player feels in a match.

Tasks:
1. **Shop panel UX**: B toggles manually; auto-open/close only when not manually toggled.
2. **Bot tower avoidance**: bots retreat from hostile towers unless allied minions are nearby.
3. **Tutorial hint**: show key hints for 15 seconds instead of 8.

Files: `ShopPanelUI.cs`, `UtilityBotBrain.cs`, `MobaHUDController.cs`. Gate: `-kitprobe` (0 exceptions), 14/14 visual gates PASS.

## Phase 43 — Autoplay soak (P1, 1 pass)

Goal: add an autoplay test that plays a full match and logs results.

Tasks:
1. **Soak probe**: -soakprobe drives the human hero with a simple brain.
2. **Event logging**: hero spawn, wave spawn, first blood, towers, inhibitors, deaths, crystal break, match over.
3. **Summary**: match length, kills, towers, inhibitors, gold, stood-still, match-over.

Files: `MobaSelfTestProbe.cs`, `NetworkHeroMotor.cs`. Gate: `-soakprobe` (match runs, summary printed), 14/14 visual gates PASS.

## Phase 44 — Replay playback (P3, 1 pass)

Goal: play back recorded matches.

Tasks:
1. **Replay viewer**: load replay file and play.
2. **Playback controls**: pause, seek, speed.
3. **Replay list**: show saved replays.

Files: `GameSaveSystem.cs`, `MatchBootstrap.cs`. Gate: `-replayplayprobe` (viewer works, controls work, list shows, 0 exceptions), 14/14 visual gates PASS.

## Phase 45 — Spectator polish (P3, 1 pass)

Goal: improve spectator experience.

Tasks:
1. **Spectator UI**: show player stats panel.
2. **Camera follow**: click player to follow.
3. **Minimap**: show all players on minimap.

Files: `MobaCameraRig.cs`, `MobaHUDController.cs`. Gate: `-spectatorpolishprobe` (UI shows, follow works, minimap shows, 0 exceptions), 14/14 visual gates PASS.

## Phase 46 — Match ending fix (done)

- Fixed the match-ending win path. A match can only end by breaking the crystal.
- Guard turret: the inhibitor can only be damaged once the nearest lane tower (not nexus tower) on its team is dead. Nexus towers excluded by distance check (< 15 units).
- Crystal: can only be damaged once all 3 inhibitors on its team are dark.
- Match-over: only fires on crystal break via MobaMatchState.OnCrystalDestroyed. No timer or hero-kill path.
- Soak summary fixed to count towers fallen (not standing): blueTowersFallen, redTowersFallen, blueTowersStanding, redTowersStanding, blueInhFallen, redInhFallen.
- Crystal HP and inhibitor HP logged every 30s in soak probe.
- Temporary debug code removed from InhibitorController.cs.
- Three soaks at TurretHealth 2500: all ended with matchOver=True.
  - Soak 1: matchLength=1095.4s, blueTowersFallen=11, redTowersFallen=11, blueInhFallen=3, redInhFallen=3
  - Soak 2: matchLength=907.2s, blueTowersFallen=11, redTowersFallen=10, blueInhFallen=3, redInhFallen=1
  - Soak 3: matchLength=1091.6s, blueTowersFallen=11, redTowersFallen=11, blueInhFallen=2, redInhFallen=3
- FullBuild: 0 errors, "BAINOVIA BUILD SUCCEEDED".
- 14 visual gates: PASS.
- Logs saved in verify_shots/phase46/2026-12-29_p46/.

## Phase 47 — Chat, replay, spectator and new-player onboarding (planned, not started)

- Make chat, replay and spectator either fully work or remove them. No half-wired placeholders.
- Make the first five minutes of a match friendly to a new player: clear objectives, gentle pacing, readable UI.
- Do not build Phase 47 yet.

## Phase 57 — Full match to a winner, no crash (P1, 1 pass)

Goal: a full match that ends with a winner, proven by a probe.

Tasks:
1. **Bots focus one lane**: pick the lane with fewest standing enemy towers. All bots on a team go there. Only after that lane opens do they take the inhibitor and crystal. Stop splitting across three lanes.
2. **Fix long-run crash**: log memory use and object counts. Find what grows. Ten minutes must not kill the process.
3. **Short match probe**: high-speed match that prints winner, reason, match length, kills, towers, team gold, and all end-screen numbers. Fails loudly if no winner.

Files: `UtilityBotBrain.cs`, `MobaSelfTestProbe.cs`, `MobaMatchState.cs`.

Gate: `-matchprobe` prints winner + numbers, 0 exceptions, 0 errors.

## Phase 56 — Bots push to a winner (P1, 1 pass)

Goal: make bots push to a winner so a match ends.

Tasks:
1. **Bot brain**: group bots into lanes, take towers, then inhibitor and crystal. Stop wandering.
2. **Team gold**: add `BlueGold` and `RedGold` to MobaMatchState, counted when gold is awarded, shown on end screen.
3. **Prove it**: run a match to a winner, print winner, reason, end-screen numbers. Do not lower tower/inhibitor/crystal health.

Files: `BotBrain.cs`, `MobaMatchState.cs`, `GameScreensUI.cs`, `MobaSelfTestProbe.cs`.

Gate: `-soakprobe` (match ends, 0 exceptions), screenshot, 0 errors.

## Phase 55 — End screen with real match stats (P1, 1 pass)

Goal: show real match stats on the end screen.

Tasks:
1. **End screen stats**: show kills, tower kills, gold, and match length for both teams. All numbers from the same match data the HUD and replay use.
2. **Countdown placement**: move countdown so it does not sit on top of the HUD or kill feed. Check at 16:9.
3. **Full match to winner**: run one full match and verify end screen numbers match the match log.

Files: `GameScreensUI.cs`, `MobaHUDController.cs`, `MobaMatchState.cs`.

Gate: `-soakprobe` (match ends, 0 exceptions), screenshot of end screen, 0 errors.

## Phase 54 — Match start countdown, end screen, music (P1, 1 pass)

Goal: make match start and match end clear to the player.

Tasks:
1. **Match start countdown**: a short countdown (3, 2, 1, GO) before gates open. Show a clear line on screen. Player should know when they can move.
2. **Match end screen**: a victory/defeat screen showing who won and why (crystal destroyed, surrender, time). Must match what the replay viewer records.
3. **Music**: if the project has a music track, play it in the match and stop it at the end screen. If none, say so and leave music out.

Files: `MobaHUDController.cs`, `GameScreensUI.cs`, `MobaMatchState.cs`, `AudioManager.cs`.

Gate: `-chatprobe` (no exceptions), `-soakprobe` (match still plays), screenshot, 0 errors; 14/14 visual gates PASS.

## Phase 53 — Prove the attack swing plays (P1, 1 pass)

Goal: prove the attack animation actually plays for the player and for a bot.

Tasks:
1. **Anim probe**: write a `-animprobe` that makes the player hero attack and a bot hero attack, then prints for each: animator controller name, whether the "Attack" trigger exists, and the animator state name right after the trigger fires. It must fail if the state is not an attack clip.
2. **Fix what the probe shows**: fix whatever is broken, including the bot case where the controller is built at edit time and the bot prefab is made at runtime.
3. **Screenshot**: capture a hero mid-swing.

Files: `MobaSelfTestProbe.cs`, `NetworkHeroMotor.cs`, `BainoviaSceneBuilder.cs`.

Gate: `-animprobe` PASS for player and bot, screenshot, 0 errors, 0 exceptions.

## Phase 52 — Attack animation trigger, softer hit flash (P1, 1 pass)

Goal: wire the attack animation for real so the hero and bots show a swing.

Tasks:
1. **Attack trigger**: set the "Attack" animator trigger in NetworkHeroMotor when a basic attack starts. Make sure the animator on the hero and on the bots receives it.
2. **Softer hit flash**: change the hit flash from white wash to a short warm tint (yellow/orange) or a smaller scale pulse. Check on screen, not guessed.
3. **Attack sound**: play melee_swing on the swing (already wired in TryBasicAttack). Confirm it plays.

Files: `NetworkHeroMotor.cs`.

Gate: `-chatprobe` (no exceptions), `-spectatorprobe`, screenshot of hero mid-swing, 0 errors; 14/14 visual gates PASS.

## Phase 51 — Replay picker, mute at send, first-minute feel (P1, 1 pass)

Goal: close out replay and chat gaps, then fix the weakest first-minute experience.

Tasks:
1. **Replay picker**: list replay files in the replay folder (Application.persistentDataPath/replays/). Let the player pick one with Up/Down and load it. Add a seek control (Left/Right jumps to previous/next event, or a slider).
2. **Mute at send**: when a chat message is sent (player or bot), check AudioManager.IsMuted. If muted, do not play the chat sound. The label already hides when muted.
3. **First-minute feel**: look at what a player sees in the first minute of a match (hero attack, sounds, HUD). Fix the weakest thing for real. Candidates: hero basic attack has no sound or visual feedback; or the HUD does not show what to do first.

Files: `MobaHUDController.cs`, `GameSaveSystem.cs`, `AudioManager.cs`, `MobaMatchState.cs`.

Gate: `-replayprobe` (picker shows files, seek works), `-chatprobe` (mute stops chat sound), `-soakprobe` (match still plays), 0 exceptions; 14/14 visual gates PASS.

## Phase 50 — Replay like a video, real ring, bot chat on events (P1, 1 pass)

Goal: make replay behave like a video, make the spectator marker a real ring, and make bot chat fire on more events.

Tasks:
1. **Replay like a video**: pause freezes the shown state and the display updates while paused (show current position). Add step forward (Right arrow) and step back (Left arrow) through events. Add a replay list: show saved replays and let the user pick one (R key toggles viewer, Up/Down picks replay, Enter loads).
2. **Real ring marker**: replace the cylinder with a flat torus (or a ring made of small segments). Use a LineRenderer or a circle of small cubes. Make it visible and clearly a ring.
3. **Bot chat on more events**: bots send chat on tower falls, inhibitor falls, and first blood. Messages match what happened ("Tower down in top lane!", "First blood!").

Files: `MobaHUDController.cs`, `MobaCameraRig.cs`, `MobaMatchState.cs`, `GameSaveSystem.cs`.

Gate: `-replayprobe` (pause freezes, step works, replay list shows), `-spectatorprobe` (ring is a ring, not a cylinder), `-chatprobe` (bot messages on tower/inhibitor/first blood), 0 exceptions; 14/14 visual gates PASS.

## Phase 49 — Replay playback, spectator ring, bot chat (P1, 1 pass)

Goal: make replay, spectator, and chat real features with true behaviour, not labels.

Tasks:
1. **Replay recording**: when a match ends (crystal break), save a replay file with match events (kills, tower falls, inhibitor falls, crystal break, winner, duration) as a JSON list of timestamped events. Store in Application.persistentDataPath/replays/.
2. **Replay playback**: a replay viewer that loads a saved replay and plays events back in time order. Show a play/pause button, a seek slider, and speed control (1x/2x/4x). Display each event as it happens ("[120s] Tower fell", "[300s] First blood").
3. **Spectator highlight ring**: when following a hero in spectator mode, show a visible ring (coloured circle on the ground) under the followed hero. Click-to-follow works for both blue and red team heroes.
4. **Bot chat**: bots send chat messages at key moments (first blood, tower fall, kill, level up). Messages show sender name and team colour. Mute toggle silences all chat.

Files: `GameSaveSystem.cs`, `MobaHUDController.cs`, `MobaCameraRig.cs`, `MobaMatchState.cs`, `UtilityBotBrain.cs` (or a new `BotChat.cs`).

Gate: `-replayprobe` (replay records events, playback shows them in order, speed changes), `-spectatorprobe` (highlight ring visible, click-to-follow both teams), `-chatprobe` (bot messages appear, mute silences them), 0 exceptions; 14/14 visual gates PASS.

## Phase 48 — Chat sender names, replay viewer, spectator click-to-follow (P1, 1 pass)

Goal: make chat, replay, and spectator real features with actual behaviour, not placeholder probes.

Tasks:
1. **Chat sender names**: each chat message shows the sender name and team colour. The player's messages show in blue, bot messages show in red or grey. Store sender name with each message. Show a mute toggle that mutes individual senders (or all chat).
2. **Replay viewer**: a working replay viewer that loads a saved replay file and plays it back. Show play/pause, seek bar, and speed control (1x/2x/4x). Display match summary (winner, duration, kills) from the replay data.
3. **Spectator click-to-follow**: in spectator mode (F1), clicking a player in the player list follows that player's camera. Show a "Following: X" label. Press Escape to return to free camera.
4. **New-player onboarding**: extend the tutorial hint card to show clear objectives (push towers, destroy crystal). Show a gentle pacing hint for the first 5 minutes.

Files: `MobaHUDController.cs`, `MobaCameraRig.cs`, `GameSaveSystem.cs`, `MobaSelfTestProbe.cs`.

Gate: `-chatprobe` (sender names show, mute works), `-replayprobe` (viewer plays back, speed changes), `-spectatorprobe` (click-to-follow works, escape returns to free cam), 0 exceptions; 14/14 visual gates PASS.

---

## Art batch, 2027-01-02

The next batch of phases is art only. No gameplay numbers, no camera values, no new mechanics. Each phase builds on the last. Two rules for every art task: all sizes, counts and positions come from the real map data in one place (MobaMap.cs), and every blue thing has its red twin at (-x, -z). No prop is added just to fill space.

### Phase 95 — Art plan and ground detail (A1)
What to build: cliff edges along the map border, a few low rock groups in the jungle (not on lanes, not in camps), ice patches on the blue half and cracked dry ground on the red half. Each group sits at a point from the data table in MobaMap.cs; its red twin is computed.
What to prove: number of new objects per side and that blue/red counts match and mirror; smallest clearance to a lane centre line and to a camp centre, above 1 m; collider count before and after, unchanged; gate walk, mid checks, fog checks and KIT probe still pass; screenshots of jungle, lane and river views.
What to leave alone: gameplay numbers, camera values, item prices, lane/camp/tower positions.

### Phase 96 — Trees and bushes (A2)
What to build: low-poly tree and bush groups at data-table points in the jungle and along lane edges. Blue side only in data; red twin computed. One shared material per kind.
What to prove: counts match and mirror; clearances to lanes and camps above 1 m; collider count unchanged; gate walk and KIT probe pass; screenshots of lane and jungle.
What to leave alone: gameplay numbers, camera values, positions of lanes/camps/towers.

### Phase 97 — Rocks and cliffs (A3)
What to build: larger cliff faces along the map border and rock clusters at data-table points in the deep jungle. Shared materials.
What to prove: counts match and mirror; clearances above 1 m; collider count unchanged; gate walk and KIT probe pass; screenshots of border and jungle.
What to leave alone: gameplay numbers, camera values, lane/camp positions.

### Phase 98 — Ice and water (A4)
What to build: ice patches on the blue half and water-edge detail along the river at data-table points. Shared materials.
What to prove: counts match and mirror; clearances above 1 m; collider count unchanged; gate walk and KIT probe pass; screenshots of river and blue half.
What to leave alone: gameplay numbers, camera values, river width/position.

### Phase 99 — Ember and ash (A5)
What to build: ember glow patches and ash scatter on the red half at data-table points. Shared materials.
What to prove: counts match and mirror; clearances above 1 m; collider count unchanged; gate walk and KIT probe pass; screenshots of red half and lane.
What to leave alone: gameplay numbers, camera values, lane/camp positions.

### Phase 100 — Camps and pits (A6)
What to build: ground detail around camp centres and pit edges (rocks, dirt patches, small props) at data-table points. Shared materials.
What to prove: counts match and mirror; clearances above 1 m; collider count unchanged; gate walk and KIT probe pass; screenshots of camp and pit.
What to leave alone: gameplay numbers, camp/boss stats and positions.

### Phase 101 — Towers and inhibitors (A7)
What to build: ground scorch marks, rubble and small props around tower and inhibitor bases at data-table points. Shared materials.
What to prove: counts match and mirror; clearances above 1 m; collider count unchanged; gate walk and KIT probe pass; screenshots of tower and inhibitor.
What to leave alone: gameplay numbers, tower/inhibitor stats and positions.

### Phase 102 — Minions (A8)
What to build: visual polish on minion silhouettes (shape, colour, size) using existing primitives. No new models.
What to prove: minion counts unchanged; gate walk and KIT probe pass; screenshots of lane with minions.
What to leave alone: minion stats, spawn cadence, AI.

### Phase 103 — Heroes (A9)
What to build: visual polish on hero silhouettes (shape, colour, size) using existing primitives. No new models.
What to prove: hero counts unchanged; gate walk and KIT probe pass; screenshots of hero in lane.
What to leave alone: hero stats, abilities, input.

### Phase 104 — Skill effects part 1 (A10)
What to build: visual polish on projectile and line-skillshot effects (Q Storm Lance) using existing particle/quad patterns.
What to prove: effect counts and lifetimes unchanged; KIT probe pass; screenshots of Q cast.
What to leave alone: ability numbers, cooldowns, damage.

### Phase 105 — Skill effects part 2 (A11)
What to build: visual polish on AoE and self-buff effects (W Frost Bloom, E Wind Surge, R Spirit Verdict) using existing patterns.
What to prove: effect counts and lifetimes unchanged; KIT probe pass; screenshots of W/E/R casts.
What to leave alone: ability numbers, cooldowns, damage.

### Phase 106 — Day light colour, blue half (A12)
What to build: adjust the sun colour and ambient light on the blue half to a cooler tone. Data in one place (MobaMap or lighting constants).
What to prove: visual gates still pass; screenshots of blue half.
What to leave alone: gameplay numbers, camera values, shadow distance.

### Phase 107 — Day light colour, red half and verify (A13)
What to build: adjust the sun colour and ambient light on the red half to a warmer tone. Red twin of blue settings.
What to prove: visual gates still pass; screenshots of red half and overview.
What to leave alone: gameplay numbers, camera values, shadow distance.

### Phase 108 — Final look pass, blue base (A14)
What to build: polish the blue base (keep, towers, ground, dressing) for a cohesive look. No new objects beyond data-table points.
What to prove: visual gates still pass; screenshots of blue base.
What to leave alone: gameplay numbers, camera values, base positions.

### Phase 109 — Final look pass, red base and verify (A15)
What to build: polish the red base (keep, towers, ground, dressing) as the mirror of blue. No new objects beyond data-table points.
What to prove: visual gates still pass; screenshots of red base and overview.
What to leave alone: gameplay numbers, camera values, base positions.

### Phase 110 — Hero silhouettes (A16)
What to build: adjust hero scale and colour so each hero reads clearly at match distance. Existing models only.
What to prove: heroes distinct at 30 m; KIT probe pass; screenshots of hero in lane.
What to leave alone: hero stats, abilities, input.

### Phase 111 — UI polish (A17)
What to build: tighten HUD layout, minimap icons, scoreboard rows using existing Text/Image components. No new textures.
What to prove: HUD checks pass; screenshots of HUD.
What to leave alone: HUD logic, data bindings.

### Phase 112 — Final art verification (A18)
What to build: run all art probes, verify every visual gate, confirm no temporary debug code remains.
What to prove: 14/14 visual gates PASS; all art probe PASS; 0 exceptions; FullBuild SUCCEEDED 0 errors.
What to leave alone: everything (verification only).
