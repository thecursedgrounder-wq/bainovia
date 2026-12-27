# BAINOVIA — Enemy Codex

**Every enemy we know in the game — the four you can fight today, the full bestiary roster, the world's fauna, the hostile factions, and the concept-stage fighters waiting behind them.**

Compiled: 2026-12-20
Scope: playable prototype (`bainovia-unity`, Unity 6000.5.6f1) + all design/lore documents in the repo.
Companion docs: `Enemy_Bestiary.md` (design roster), `Enemy_Rework.md` (3D rework brief), `ENEMY_CONCEPT_PROMPTS.md` (art prompts), `HANDOFF.md` (build state).

---

## Contents

1. [How to read this codex](#1-how-to-read-this-codex)
2. [Roster at a glance](#2-roster-at-a-glance)
3. [Part I — Live prototype enemies](#part-i--live-prototype-enemies)
4. [Part II — The bestiary roster (designed, not spawned)](#part-ii--the-bestiary-roster-designed-not-spawned)
5. [Part III — Fauna and spirit-class entities (lore)](#part-iii--fauna-and-spirit-class-entities-lore)
6. [Part IV — Faction forces and human enemies](#part-iv--faction-forces-and-human-enemies)
7. [Part V — Concept-stage and expansion enemies](#part-v--concept-stage-and-expansion-enemies)
8. [Enemy systems reference](#enemy-systems-reference)
9. [Appendix A — Stat cross-check (bestiary vs live)](#appendix-a--stat-cross-check-bestiary-vs-live)
10. [Appendix B — Gaps, conflicts and open questions](#appendix-b--gaps-conflicts-and-open-questions)
11. [Appendix C — How to add a new enemy](#appendix-c--how-to-add-a-new-enemy)
12. [Appendix D — Source map](#appendix-d--source-map)

---

## 1. How to read this codex

### Status legend

| Badge | Meaning | Where the data comes from |
|---|---|---|
| 🟢 **LIVE** | Spawned by `BainoviaSceneBuilder.FullBuild`, fightable in the current `Bainovia.exe`. | `BainoviaSceneBuilder.cs`, `EnemyAI.cs`, `BossAI.cs` |
| 🟡 **DESIGNED** | Full bestiary entry with HP, damage, abilities, loot and tactics, but **not in the scene**. Numbers are design targets. | `Enemy_Bestiary.md` v1.0 (May 2026) |
| 🔵 **LORE** | Named in worldbuilding or faction docs. No combat stat block exists yet. | `Worldbuilding.md`, `Faction_System.md` |
| 🟣 **CONCEPT** | Art, an asset, or a design brief exists. No gameplay data, no rig, not in Unity. | `Enemy_Rework.md` Appendix A, `02_Art_Assets/` |

### The one rule that matters

**Live numbers are the only numbers the game currently uses.** Bestiary numbers (e.g. Thunder Wolf 150 HP) are *not* in the build; the live wolf has 60 HP. Every stat block below states which source it comes from. Never balance the prototype against a bestiary number without checking the cross-check table in [Appendix A](#appendix-a--stat-cross-check-bestiary-vs-live).

### What "live" means mechanically

All live enemies share the same skeleton of systems:

- `Health` component with `maxHealth`, `targetId`, `destroyOnDeath`, `destroyDelay`.
- `EnemyAI` (or `BossAI` for the boss) driving a NavMeshAgent.
- `EnemyStatus` for frost slow / stun tint.
- `EnemyHealthBar` — world-space canvas above the model, label `Name NN%`.
- `Animator` on `Assets/Animators/EnemyAnimator.controller`.
- On death: quest callback via `targetId`, **+6 spirit essence**, object destroyed after a delay.

---

## 2. Roster at a glance

### 2.1 Live roster (4 entries, 5 spawns)

| Enemy | Family | HP | Damage | Height | Spawn | Quest target |
|---|---|---:|---:|---:|---|---|
| **Frost Brute** | Corrupted clan brute | 120 | 14 | 2.2 m | `(6, 0, 8)` | `frost_brute` → `protect_camp` |
| **Thunder Wolf** ×2 | Corrupted spirit beast | 60 | 8 | 1.1 m | `(-8, 0, 10)`, `(-10, 0, 6)` | `thunder_wolf` |
| **Rune Stalker** | Rune-mutated stalker | 80 | 12 | 1.9 m | `(8, 0, -6)` | `rune_stalker` |
| **Alpha Loup-Tonnerre** | Boss — alpha storm wolf | 1500 | 18–35 / hit | 2.4 m | `(30, 0, -26)`, arrives ~10 s | `alpha_loup_tonnerre` |

### 2.2 Designed roster (18 bestiary entries, 3 of them bosses)

| Enemy | Category | Region | HP | Damage |
|---|---|---|---:|---:|
| Thunder Wolf | Corrupted Spirit Beast | Bainovia | 150 | 15–25 (bite 30) |
| Spirit Bear | Corrupted Spirit Beast | Bainovia | 400 | 40–60 |
| Ghost Stalker | Corrupted Spirit Beast | Spirit Caves | 100 | 20–30 |
| Rune Beast | Rune-Mutated Creature | Rune Canyons | 250 | 30–40 (blast 35, death 50) |
| Crystal Golem | Rune-Mutated Creature | Ancient Ruins | 600 | 50–70 (slam 80) |
| Ice Giant | Frost Giant | Frost Peaks | 800 | 60–80 (club 100, throw 70) |
| Snow Wraith | Frost Giant | Frozen Forest | 500 | 40–50 |
| Desert Phantom | Sand Wraith | Spikslia Desert | 200 | 25–35 |
| Tomb Guardian | Sand Wraith | Ancient Tombs | 350 | 35–45 |
| Bainovian Warrior | Human Mercenary | Border Region | 120 | 20–30 |
| Spikslian Soldier | Human Mercenary | Spikslia Cities | 100 | 15–25 |
| Rune Sentinel | Ancient Guardian | Rune Shrines | 700 | 55–65 (beam 80) |
| Spirit Statue | Ancient Guardian | Spirit Wells | 500 | 45–55 |
| Thunder Hawk | Wild Monster | Bainovia | 80 | 15–20 (dive 25) |
| Sand Scorpion | Wild Monster | Spikslia Desert | 60 | 20–30 |
| **Alpha Storm Wolf** | Boss | Frost Peaks | 2000 | 80–100 |
| **Ancient Spirit** | Boss | Spirit Caves | 2500 | 90–110 |
| **Desert King** | Boss | Spikslia Desert | 3000 | 100–120 |

### 2.3 Everything else (lore + concept)

| Group | Entries | Status |
|---|---|---|
| Bainovian fauna | Frost Bear, Spirit Hawk, Stone Crab, Storm Whale | 🔵 LORE |
| Spikslian fauna | Sand Lion, Desert Hawk, Scorpion, Sand Fish, Camel | 🔵 LORE |
| Spirit classes | Ancestral, Ancient, Nature, Storm, Corrupted | 🔵 LORE |
| Hostile factions | Storm Cultists, Rune-Clan, Shadow-Clan, House Taroudant | 🔵 LORE (named leaders exist) |
| Expansion fighters | Spiks (lion champion), Pyroclast / Ur-Valen (Ash Lord), Elder Werebear variants | 🟣 CONCEPT |

---

# Part I — Live prototype enemies

The prototype encounter is a small camp assault: a brute pressing the front, two wolves circling, a stalker working the flank, and the pack leader arriving late as the boss. Everything below is what the build actually does.

## 3. Frost Brute 🟢 LIVE

> **The wall that walks at you.** A corrupted northern clan warrior frozen into his own frost-bound armour, carrying the front line while the wolves flank.

### Identity

| Field | Value |
|---|---|
| Name | Frost Brute |
| Family | Corrupted Bainovian clan brute (fills the bestiary's *Bainovian Warrior* slot) |
| Role | Slow heavy front-liner / damage sponge |
| Region | Bainovia — camp approach |
| Model | `kaykit/barbarian.glb` (placeholder) |
| Height | 2.2 m (design target 2.4–2.6 m) |
| Tint | Cold steel-blue `(0.55, 0.70, 0.92)` |
| Spawn | `(6, 0, 8)` — east of camp |
| Target ID | `frost_brute` |

### Live combat data

| Stat | Value |
|---|---|
| Health | **120** |
| Melee damage | **14** per hit |
| Attack range | 2.5 m (`EnemyAI` default) |
| Attack cooldown | 2.0 s |
| Chase speed | 5 m/s (agent), `EnemyAI` chase 5 |
| Patrol speed | 2 m/s |
| Detection range | 20 m (leash at 30 m) |
| Behaviour | Straight pursuit, single melee attack, no flanking, no abilities |
| On death | Quest credit `frost_brute`, +6 spirit essence, destroyed after 2 s |

### Quest tie-in

The camp quest **`protect_camp`** has one objective:

- `kill_brute` — *"Kill the Frost Brute"* — `Kill` type, target count 1, `targetId = frost_brute`.

Dialogue option: *"I will hunt it."* → accepts `protect_camp`. This is the only enemy in the build wired to a quest objective.

### Designed kit (not implemented)

From `Enemy_Rework.md` §5. These are the moves the brute *should* have once he stops being a capsule-with-a-sword:

| Ability | Range | Damage | Cooldown | Tell |
|---|---|---|---:|---|
| Maul / Hammer Fist | 2.8 m | 14 | 2.4 s | Slow overhead raise, 0.5 s |
| Frost Slam | 4.0 m circle | 20 + 40% slow for 4 s | 9 s | Both arms up, ice ring, 0.8 s |
| Ice Charge | straight 7 m | 16 | 12 s | Low shoulder, stomp, 0.5 s |
| Frozen Roar | 5 m cone | 0 + 1 s fear | 18 s | Chest out, arms wide |

Design behaviour: walks straight in, never flanks, speed +15% below 50% HP when the armour cracks. Weak to fire and heavy attacks; a stun interrupts the Frost Slam windup.

### Appearance target

Top-heavy block: small waist, huge ribcage and shoulders, long thick forearms, short legs, head sunk between shoulders, tusked jaw or horned iron helm. Dark grey-blue leather and fur under pitted cold iron, white rime on shoulders and beard, ice shards growing from the left forearm and back. Frost cracks glow pale cyan `#A9D8EA`; a chest storm rune glows violet on windup. Budget 12k tris, one material, 2K atlas.

### Fight read

The brute is the tutorial for *don't stand still*. At 120 HP he dies to roughly five light hits (25 damage) or two heavies plus a light, so the real threat is the 14-damage swing while a wolf bites your back. Kill order in the current build: wolves first, brute second, stalker whenever it commits.

---

## 4. Thunder Wolf 🟢 LIVE (×2)

> **The first thing that ever kills a new player.** Fast, low, and never alone.

### Identity

| Field | Value |
|---|---|
| Name | Thunder Wolf |
| Family | Corrupted Spirit Beast |
| Role | Fast melee pressure, pack harasser |
| Region | Bainovia — western approach |
| Model | `kenney/wolf.glb` (placeholder) |
| Height | 1.1 m (design target 1.05–1.15 m shoulder, 2.0 m long) |
| Tint | Slate blue `(0.36, 0.42, 0.62)` |
| Spawns | `(-8, 0, 10)` and `(-10, 0, 6)` — west of camp |
| Target ID | `thunder_wolf` (both) |

### Live combat data

| Stat | Value |
|---|---|
| Health | **60** each |
| Melee damage | **8** per bite |
| Attack range | 2.5 m |
| Attack cooldown | 2.0 s |
| Chase speed | 5 m/s |
| Detection range | 20 m |
| Behaviour | Pack pursuit, single bite, no howl, no dash, no lightning |
| On death | Quest credit `thunder_wolf`, +6 spirit essence, destroyed after 2 s |

Two wolves share the same `targetId`, so a single kill objective would need `targetCount: 2`; the current quest uses the brute instead.

### Bestiary design (not live)

| Field | Bestiary value |
|---|---|
| Health | 150 (2.5× live) |
| Damage | 15–25 per attack |
| Speed | Fast |
| Behaviour | Pack hunter, lightning attacks |

**Abilities**

- **Lightning Bite** — charged bite, 30 damage.
- **Pack Howl** — buffs nearby wolves.
- **Spirit Dash** — quick move with a spirit trail.

**Weaknesses:** frost magic (slows), spirit abilities (reveals hidden wolves).
**Loot:** wolf pelt, spirit essence 10–20, lightning rune shard (rare).
**Strategy:** isolate from pack, frost to slow, parry the lightning bite, finish with spirit drain.

### Designed kit (from the rework brief)

| Ability | Range | Damage | Cooldown | Tell |
|---|---|---|---:|---|
| Bite | 2.5 m | 8 | 2.0 s | Head low, lunge |
| Lightning Bite | 2.5 m | +8 shock, 1.5 s stun risk | 8 s | Fur sparks, ears back, 0.45 s crouch |
| Spirit Dash | 6–8 m | 0 | 9 s | Body fades to smoke, eye streaks |
| Pack Howl | 10 m aura | 0 | 20 s | Head up, howl, ring pulse (+20% speed 6 s, one wolf per pack) |

Design behaviour: circle at 3–5 m, bite from the side, dash out after two hits, cap the pack at three alive.

### Appearance target

Lean, long-legged winter wolf: narrow waist, deep chest, large head, long snout, pointed ears, heavy tail, fur clumps on neck and shoulders, ribs and hips slightly visible. Dark slate-blue coat, darker back, pale frost-grey throat and belly, frost crystals on ears/back/tail tip, electric-blue eye and neck glow. A broken rune collar or rune-stone shard in the shoulder glows cyan before a lightning bite and violet when slowed. Budget 8k tris, one material, 1K atlas.

### Fight read

Two 60 HP wolves die fast individually, but 8 damage every 2 seconds from two angles out-paces the brute's 14. The current AI has no flanking logic — both wolves path straight in — so the "pack" feel is really just two bodies arriving at once. This is the enemy most improved by the planned Spirit Dash and Pack Howl.

---

## 5. Rune Stalker 🟢 LIVE

> **The reason you should not ignore the back line.** A hollowed-out humanoid held together by violet rune light.

### Identity

| Field | Value |
|---|---|
| Name | Rune Stalker |
| Family | Rune-mutated stalker (sits between bestiary *Rune Beast* and *Ghost Stalker*) |
| Role | Agile skirmisher / caster |
| Region | Bainovia — south of camp |
| Model | `kaykit/skeleton_rogue.glb` (placeholder) |
| Height | 1.9 m (design target 1.95–2.05 m, hunched to 1.7 m) |
| Tint | Corrupted violet `(0.50, 0.40, 0.72)` |
| Spawn | `(8, 0, -6)` — south-east |
| Target ID | `rune_stalker` |

### Live combat data

| Stat | Value |
|---|---|
| Health | **80** |
| Melee damage | **12** per hit |
| Attack range | 2.5 m |
| Attack cooldown | 2.0 s |
| Chase speed | 5 m/s |
| Detection range | 20 m |
| Behaviour | Pursuit, single dagger hit, no ranged attack, no teleport |
| On death | Quest credit `rune_stalker`, +6 spirit essence, destroyed after 2 s |

### Bestiary neighbours (not this enemy, but its design family)

- **Rune Beast** — 250 HP, rune blast/shield/death explosion, Rune Canyons.
- **Ghost Stalker** — 100 HP, invisibility/phase shift/life drain, Spirit Caves.

The Rune Stalker itself has **no bestiary entry yet**; `Enemy_Rework.md` explicitly flags "add Frost Brute and Rune Stalker entries" as a doc task.

### Designed kit (from the rework brief)

| Ability | Range | Damage | Cooldown | Tell |
|---|---|---|---:|---|
| Rune Dagger | 2.2 m | 12 | 1.8 s | Quick arm pull, 0.25 s |
| Rune Bolt | 8–12 m | 16 | 5 s | Chest rune bright, arm out, 0.5 s |
| Shadow Step | 6 m | 0 | 10 s | Body dissolves, 0.4 s, reappears behind player |
| Life Drain | 5 m cone | 8 + heals 8 | 14 s | Both hands forward, violet link, 0.6 s (only below 50% HP) |

Design behaviour: hold 5–7 m, fire Rune Bolt, Shadow Step behind, one or two dagger hits, disengage. Never stands in melee range long. Weak to spirit and light; stun locks out Shadow Step.

### Appearance target

Long thin limbs, big hands with long fingers, narrow ribbed chest, elongated skull head or torn hood with a void inside, uneven back hump or spine rune shard, curved rune dagger or thin staff. Tar-black ragged cloth, ash-grey skin/bone, violet rune lines up arms, spine and jaw, eyes glowing `#7A4BD6`. Must read as thin/tall/dark with violet — **never hero blue**. Budget 10k tris, one material, 1K atlas.

### Fight read

At 80 HP the stalker is the squishiest live enemy, but 12 damage is the second-highest melee hit in the encounter. Right now it behaves like a slow rogue; the intended identity (ranged pressure + teleport behind) is entirely missing, which is why the fight currently reads as "three melee enemies and a boss".

---

## 6. Alpha Loup-Tonnerre 🟢 LIVE — BOSS

> **The pack leader.** A storm-touched alpha wolf that calls lightning onto the arena and gets faster and meaner as he bleeds.

### Identity

| Field | Value |
|---|---|
| Name | Alpha Loup-Tonnerre ("Alpha Storm-Thunder") |
| Bestiary counterpart | **Alpha Storm Wolf** |
| Role | First boss, 3 phases |
| Region | Frost Peaks / camp arena |
| Model | `kenney/wolf.glb`, scaled to 2.4 m (placeholder — reads as a big puppy) |
| Tint | Dark storm hide `(0.28, 0.33, 0.62)` |
| Spawn | `(30, 0, -26)`, arrives about 10 s after start |
| Target ID | `alpha_loup_tonnerre` |
| Arena marker | `StormGlow` — 8.2 m rune-ring quad under him |

### Live combat data

| Stat | Value |
|---|---|
| Health | **1500** |
| Detection range | 25 m |
| Attack range | 3.2 m |
| Chase speed | 6 m/s (agent 6, angular 720) |
| Base attack cooldown | 1.8 s |
| Combo | 3 hits × **18** damage, 0.35 s apart |
| Pack Roar | **25** damage, 6 m radius, 0.4 s to hit |
| Storm Call | **30** damage, 2.5 m radius at player's position, 0.9 s warning |
| Thunder Charge | **35** damage, speed 18, 0.8 s, hits within 1.8 m |
| On death | +120 spirit essence, +40 rage, corpse destroyed after 3 s |

### Phase structure

| Phase | HP band | Damage multiplier | Attack cooldown | Aura | Transition |
|---|---|---:|---:|---|---|
| 1 | 100–66% | ×1.0 | 1.8 s | `StormGlow` ring | — |
| 2 | 66–33% | ×1.25 | 1.35 s (×0.75) | `TempestAura` active | 1.5 s roar + 5 m burst, text *"The Pack Leader Calls the Storm!"* |
| 3 | ≤33% | ×1.5 | 0.99 s (×0.55) | Aura at 1.5× scale | 1.5 s roar + 5 m burst, text *"ALPHA LOUP-TONNERRE ENRAGED!"* |

Phase transitions are checked from current/max health every frame; each phase only fires once. During a transition the boss stops moving and cancels its current action.

### Attack selection (`PickAttack`)

| Situation | Combo | Roar | Storm Call | Charge |
|---|---:|---:|---:|---:|
| In melee range (≤3.2 m) | 45 | 20 | 25 (+5 in P2+) | 10 |
| Out of range | 5 | 5 | 45 (+5 in P2+) | 20 in P2+, else 10 |

So phase 1 at range is mostly lightning; phase 2+ adds charge pressure; close range is mostly the 3-hit combo.

### Bestiary boss (design target, not live)

| Field | Bestiary value |
|---|---|
| Name | Alpha Storm Wolf |
| Health | 2000 (vs 1500 live) |
| Damage | 80–100 per attack |
| Phases | 3 |

- **Phase 1:** standard attacks, pack summons.
- **Phase 2:** lightning storms, enhanced damage.
- **Phase 3:** spirit form, AOE attacks.

**Abilities:** Alpha Howl (summons pack), Storm Call (arena lightning), Spirit Form (invulnerable + AOE), Pack Leader (buffs wolves).
**Weaknesses:** frost (slows all phases), spirit abilities (reveal spirit form), kill the pack first.
**Loot:** alpha pelt (legendary armour), storm essence 100–150, alpha rune shard (legendary).

**Not coded yet:** Alpha Howl (summon 2 Thunder Wolves once per phase) and Spirit Form (phase-3 invulnerable window with area pulses). These are the two biggest missing pieces of the bestiary fight.

### Appearance target

Huge wolf, 2.2 m at the shoulder and 3.6–3.8 m long — about twice a Thunder Wolf's mass. Oversized chest, thick neck and shoulders, long powerful front legs, big paws, massive head with broad jaw and long fangs, ears swept back. Thick silver-frost mane running into a ridge of storm crystal spikes along the spine; long tail with a lightning-shaped tuft; metal rune bracers on the front legs; scarred muzzle and flank wounds. Near-black blue-grey coat `#2A3242`, eyes and rune plates electric blue-violet `#3FA9FF`, shifting to hot white-violet `#B9A8FF` in phase 3 with arcing sparks. Budget 28k tris, one material, 2K atlas.

### Fight read

The boss is a readable three-beat fight: learn the 0.9 s lightning telegraph, survive the ×1.25 phase, then burst him before the ×1.5 phase out-paces healing. The `StormGlow` disc currently reads too large/bright (open item in `HANDOFF.md`). With 1500 HP against a 25-damage light attack, the fight is long enough that the phase-2 cooldown drop is felt — this is the one live encounter that already has real pacing.

---

## 7. Prototype enemy infrastructure (what every live enemy shares)

### `EnemyAI` (all non-boss enemies)

| Parameter | Value |
|---|---|
| States | `Idle`, `Patrol`, `Chase`, `Attack`, `Stunned`, `Flee` |
| Detection range | 20 m (leash/disengage at 1.5× = 30 m) |
| Attack range | 2.5 m (stops chasing within 1.2× range) |
| Chase speed | 5 m/s |
| Patrol speed | 2 m/s |
| Attack cooldown | 2.0 s |
| Flee | State + `Flee()` method exist, but **nothing triggers it automatically** (no low-HP check) |
| Stun | Public `Stun(float)` sets the `Stunned` state and `IsStunned` animator bool |

### `BossAI` (boss only)

Adds detection 25, attack range 3.2, chase 6, per-phase damage/cooldown scaling, combo/roar/lightning/charge coroutines, `HitStop.Pause()` on hits, and a non-destroying death handler that awards essence/rage.

### `EnemyStatus`

Applies frost slow (movement multiplier + duration) and tints the renderer icy. Used by the Frost rune (`RuneMagicSystem` applies 3.5 s slow at 0.4× on hit). Note from the rework brief: the tint writes `material.color`, which does not exist on glTFast PBR materials — fix before new models land.

### `EnemyHealthBar`

World-space canvas (240×32 at 0.01 scale) positioned above the highest renderer, showing `Name NN%` with a rounded dark panel, crimson fill and steel frame. Boss bar sits at `heightAbove = 3.2`.

### Death, quests and rewards

- `Health.Die()` fires `onDeath`, calls `QuestSystem.OnEnemyKilled(targetId)` when a `targetId` is set, and grants the player **+6 spirit essence**.
- `destroyOnDeath = true`, `destroyDelay = 2 s` for normal enemies.
- The boss overrides this: `destroyOnDeath = false`, then `BossAI` grants **+120 essence / +40 rage** (on top of the standard +6 from `Health`) and destroys the object after 3 s.
- There is **no loot table, no gold, no equipment drop** in the build yet. Bestiary loot lists are design only.

### Animator

`EnemyAnimator.controller` is shared. Parameters include `IsWalking`, `IsRunning`, `IsAttacking`, `IsStunned`, `IsDead`, `Attack`; the rework brief proposes adding `Roar`, `Cast`, `Howl`, `Charge`, `Phase`, `Hit` (or one controller per family).

---

# Part II — The bestiary roster (designed, not spawned)

These 18 entries come from `Enemy_Bestiary.md` v1.0 (May 2026). **None are in the build.** Treat every number as a design target, not a live stat. Entries already covered above (Thunder Wolf, Alpha Storm Wolf) are cross-referenced rather than repeated in full.

## 8. Corrupted Spirit Beasts

*Animals corrupted by ancient spirits or forbidden magic.*

### 8.1 Spirit Bear 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Corrupted Spirit Beast |
| Region | Bainovia |
| Health | 400 |
| Damage | 40–60 per attack |
| Speed | Medium |
| Behaviour | Territorial, powerful attacks |

**Abilities**

- **Spirit Roar** — AOE fear effect.
- **Spirit Slam** — ground pound carrying spirit energy.
- **Regeneration** — heals while out of combat.

**Weaknesses:** fire (burns regeneration), heavy attacks (stun).
**Loot:** bear hide (armour material), spirit essence 30–50, spirit bone (weapon material).
**Strategy:** fire to stop regen, dodge slams, punish the roar animation, berserk for damage.

**Read:** the elite "don't let it reset" fight. Regeneration plus a fear roar makes it a DPS-check rather than a dodge-check. At 400 HP it sits in the standard/elite overlap; the bestiary treats it as an elite.

### 8.2 Ghost Stalker 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Corrupted Spirit Beast |
| Region | Spirit Caves |
| Health | 100 |
| Damage | 20–30 per attack |
| Speed | Very Fast |
| Behaviour | Stealthy ambush predator |

**Abilities**

- **Invisibility** — cannot be seen without spirit sense.
- **Phase Shift** — passes through walls.
- **Life Drain** — heals on hit.

**Weaknesses:** spirit projection (reveals location), light magic (burns spirit), AOE (hard to dodge).
**Loot:** ghost essence 15–25, spirit dust (alchemy), invisibility rune shard (rare).
**Strategy:** spirit projection to locate, light magic to reveal, AOE while visible, drain its essence.

**Read:** the anti-camping enemy. Low HP but high damage and full stealth; the intended counter is the spirit toolset, not raw damage. Closest design relative of the live Rune Stalker.

### 8.3 Thunder Wolf 🟡/🟢

Designed stats 150 HP / 15–25 damage / Lightning Bite 30 / Pack Howl / Spirit Dash. Live version is 60 HP / 8 damage / bite only. See [§4](#4-thunder-wolf--live-2).

---

## 9. Rune-Mutated Creatures

*Beasts transformed by exposure to rune energy.*

### 9.1 Rune Beast 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Rune-Mutated Creature |
| Region | Rune Canyons |
| Health | 250 |
| Damage | 30–40 per attack |
| Speed | Medium |
| Behaviour | Aggressive, rune-enhanced |

**Abilities**

- **Rune Blast** — ranged rune energy, 35 damage.
- **Rune Shield** — temporary damage reduction.
- **Rune Explosion** — death AOE, 50 damage.

**Weaknesses:** spirit abilities (bypass shield), counter-attacks (interrupt blast).
**Loot:** rune crystal (crafting), mutated flesh (alchemy), rune essence 25–35.
**Strategy:** bait the blast then counter, spirit damage through the shield, back off before the death explosion, drain essence.

**Read:** a mid-tier artillery beast. The death explosion is the memorable mechanic — it punishes greedy finishers and teaches spacing. This is the natural "grown-up" version of the live Rune Stalker.

### 9.2 Crystal Golem 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Rune-Mutated Creature |
| Region | Ancient Ruins |
| Health | 600 |
| Damage | 50–70 per attack |
| Speed | Slow |
| Behaviour | Tanky, slow but powerful |

**Abilities**

- **Crystal Slam** — heavy ground attack, 80 damage.
- **Crystal Spikes** — summons spikes from the ground.
- **Crystal Shield** — reflects projectiles.

**Weaknesses:** lightning (conducts through crystal), heavy attacks (break shield), frost (slows).
**Loot:** crystal shards, rune essence 40–60, ancient rune fragment (rare).
**Strategy:** lightning to stun, heavies to break the shield, dodge spikes, attack from behind.

**Read:** the projectile-reflect puzzle. Forces a melee commitment and punishes ranged spam. 600 HP puts it firmly in elite territory.

---

## 10. Frost Giants

*Massive ice creatures native to Bainovia.*

### 10.1 Ice Giant 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Frost Giant |
| Region | Frost Peaks |
| Health | 800 |
| Damage | 60–80 per attack |
| Speed | Slow |
| Behaviour | Patrols mountain passes |

**Abilities**

- **Ice Club** — massive melee, 100 damage.
- **Ice Throw** — hurls ice boulders, 70 damage.
- **Frost Aura** — slows nearby enemies.

**Weaknesses:** fire (melts armour), lightning (stuns), leg attacks (slow movement).
**Loot:** giant bone (weapon material), ice crystal, frost essence 50–70.
**Strategy:** fire to melt armour, attack legs to slow, dodge throws, lightning for stun.

**Read:** the zone-denial elite. A persistent frost aura plus a 100-damage club means the fight is about staying mobile, not trading. Best candidate for the first "big" non-boss silhouette.

### 10.2 Snow Wraith 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Frost Giant |
| Region | Frozen Forest |
| Health | 500 |
| Damage | 40–50 per attack |
| Speed | Medium |
| Behaviour | Ambush predator |

**Abilities**

- **Blizzard** — AOE slow and damage.
- **Ice Spike Summon** — creates spike traps.
- **Snow Blind** — reduces visibility.

**Weaknesses:** fire (melts snow), spirit projection (reveals location), wind (disperses blizzard).
**Loot:** wraith essence 30–40, snow crystal (alchemy), frost rune shard (rare).
**Strategy:** fire against the blizzard, spirit projection to locate, wind to clear snow, punish the blizzard cooldown.

**Read:** the visibility-control fight. Three separate obfuscation tools (blizzard, traps, snow blind) make it the most "environmental" of the designed enemies.

---

## 11. Sand Wraiths

*Desert spirits found in Spikslia.*

### 11.1 Desert Phantom 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Sand Wraith |
| Region | Spikslia Desert |
| Health | 200 |
| Damage | 25–35 per attack |
| Speed | Fast |
| Behaviour | Roams desert, attacks travellers |

**Abilities**

- **Sand Form** — invulnerable while in sand.
- **Sandstorm** — AOE blind and damage.
- **Life Drain** — heals on hit.

**Weaknesses:** water magic (solidifies sand), spirit abilities (reveals form), frost (freezes sand).
**Loot:** sand essence 20–30, wraith dust (alchemy), desert rune shard (rare).
**Strategy:** water to solidify, spirit projection to reveal, frost to freeze, attack only while solidified.

**Read:** the terrain-dependent enemy — trivial on stone, dangerous on open sand. Needs a sand-volume system to reach its design intent.

### 11.2 Tomb Guardian 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Sand Wraith |
| Region | Ancient Tombs |
| Health | 350 |
| Damage | 35–45 per attack |
| Speed | Medium |
| Behaviour | Protects tombs |

**Abilities**

- **Curse** — reduces player stats.
- **Sand Trap** — immobilises the player.
- **Mummy Wrap** — restricts movement.

**Weaknesses:** fire (burns wraps), spirit abilities (break curse), light magic (reveals traps).
**Loot:** ancient gold (currency), guardian essence 35–45, curse rune shard (rare).
**Strategy:** fire the wraps, spirit-break the curse, light to reveal traps, avoid sand traps.

**Read:** the control-lock enemy. Curse + immobilise + wrap is a triple lockdown; dangerous in pairs, fair alone. Introduces the first real debuff enemy.

---

## 12. Human Mercenaries

*Hired soldiers and warriors.*

### 12.1 Bainovian Warrior 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Human Mercenary |
| Region | Border Region |
| Health | 120 |
| Damage | 20–30 per attack |
| Speed | Medium |
| Behaviour | Patrols border, attacks intruders |

**Abilities**

- **Shield Bash** — stuns the player.
- **Sword Combo** — multi-hit attack.
- **War Cry** — buffs nearby allies.

**Weaknesses:** parry (interrupts combo), spirit dash (avoids bash), rune magic (bypasses shield).
**Loot:** warrior armour (equipment), gold 10–50, warrior essence 10–15.
**Strategy:** parry the combo, dodge the bash, use rune magic, kill the leader first.

**Read:** the first "duel" enemy. Shield + combo + ally buff rewards parry timing. Same HP band as the live Frost Brute (120), which is a useful calibration: a human soldier and a corrupted brute should not feel equally tanky once armour exists.

### 12.2 Spikslian Soldier 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Human Mercenary |
| Region | Spikslia Cities |
| Health | 100 |
| Damage | 15–25 per attack |
| Speed | Medium |
| Behaviour | Guards cities, protects merchants |

**Abilities**

- **Spear Thrust** — long-range attack.
- **Shield Wall** — defensive formation.
- **Archer Support** — calls archers.

**Weaknesses:** close combat (negates spear), spirit dash (avoids arrows), AOE (breaks formation).
**Loot:** soldier armour (equipment), gold 20–60, soldier essence 10–15.
**Strategy:** close the distance, spirit-dash the arrows, AOE the wall, kill archers first.

**Read:** the formation enemy. Wants to be fought as a squad, not a duel — the only designed enemy whose threat scales with allies rather than solo stats.

---

## 13. Ancient Guardians

*Magical constructs protecting sacred sites.*

### 13.1 Rune Sentinel 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Ancient Guardian |
| Region | Rune Shrines |
| Health | 700 |
| Damage | 55–65 per attack |
| Speed | Slow |
| Behaviour | Protects sacred sites |

**Abilities**

- **Rune Beam** — focused energy attack, 80 damage.
- **Rune Field** — AOE damage zone.
- **Self-Repair** — heals over time.

**Weaknesses:** spirit abilities (bypass repair), heavy attacks (interrupt beam), frost (slows repair).
**Loot:** ancient rune fragment (rare), guardian essence 60–80, rune crystal.
**Strategy:** spirit damage to bypass repair, interrupt the beam, frost to slow repair, attack from behind.

**Read:** the shrine guard. Beam + field + repair is a turret that punishes slow approaches. Pairs naturally with the live shrine props already in the scene.

### 13.2 Spirit Statue 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Ancient Guardian |
| Region | Spirit Wells |
| Health | 500 |
| Damage | 45–55 per attack |
| Speed | Very Slow |
| Behaviour | Stationary defender |

**Abilities**

- **Spirit Blast** — AOE spirit damage.
- **Stone Form** — temporary invulnerability.
- **Spirit Summon** — calls spirit allies.

**Weaknesses:** spirit projection (reveals weak point), lightning (conducts through stone), wait out stone form.
**Loot:** statue fragment, spirit essence 50–70, ancient spirit shard (rare).
**Strategy:** projection to find the weak point, lightning to stun, wait out stone form, kill summons first.

**Read:** the summoner/tank hybrid. Stationary by design, so the fight is about clearing adds and timing the stone-form window.

---

## 14. Wild Monsters

*Natural creatures of the world.*

### 14.1 Thunder Hawk 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Wild Monster |
| Region | Bainovia |
| Health | 80 |
| Damage | 15–20 per attack |
| Speed | Very Fast |
| Behaviour | Aerial predator |

**Abilities**

- **Lightning Dive** — aerial attack, 25 damage.
- **Screech** — stuns nearby enemies.
- **Wind Gust** — knocks the player back.

**Weaknesses:** anti-air attacks, spirit projection (reveals flight path), frost (slows flight).
**Loot:** hawk feathers, thunder essence 10–15, lightning rune shard (rare).
**Strategy:** anti-air on the dive, projection to predict the path, frost to slow, dodge gusts.

**Read:** the only designed flying enemy. Requires anti-air rules the prototype does not have yet — a real systems dependency, not just a model.

### 14.2 Sand Scorpion 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Wild Monster |
| Region | Spikslia Desert |
| Health | 60 |
| Damage | 20–30 per attack |
| Speed | Fast |
| Behaviour | Ambush predator |

**Abilities**

- **Venom Sting** — poison damage over time.
- **Burrow** — hides underground.
- **Sand Spray** — blinds the player.

**Weaknesses:** fire (burns venom), spirit projection (reveals location), AOE (hits burrowed scorpions).
**Loot:** scorpion venom (alchemy), sand essence 10–15, poison rune shard (rare).
**Strategy:** fire to cure venom, projection to find burrowed, AOE in groups, cure poison fast.

**Read:** the attrition swarm enemy. Low HP, but poison + burrow makes it the designed counter to single-target builds.

---

## 15. Bosses

### 15.1 Alpha Storm Wolf 🟡 DESIGNED (live as Alpha Loup-Tonnerre)

See [§6](#6-alpha-loup-tonnerre--live--boss). Bestiary 2000 HP / 80–100 damage / Alpha Howl / Spirit Form; live 1500 HP / 18–35 per ability / no summons / no spirit form.

### 15.2 Ancient Spirit 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Boss |
| Region | Spirit Caves |
| Health | 2500 |
| Damage | 90–110 per attack |
| Speed | Medium |
| Phases | 2 |

**Phases**

- **Phase 1:** physical attacks, spirit summons.
- **Phase 2:** possession, reality distortion.

**Abilities**

- **Spirit Possession** — takes control of the player temporarily.
- **Reality Tear** — portals to the spirit realm.
- **Ancient Knowledge** — reveals forbidden lore.
- **Spirit Drain** — absorbs player essence.

**Weaknesses:** forbidden runes (only damage source), spirit projection (counters possession), light magic (burns spirit).
**Loot:** ancient spirit shard (legendary), forbidden rune knowledge (unique), spirit essence 150–200.
**Strategy:** phase 1 projection to counter possession; phase 2 forbidden runes and accept corruption; light to burn; avoid tears.

**Read:** the story boss. "Only forbidden runes damage it" is a hard design constraint — it turns the fight into a corruption-cost decision, which is the most interesting boss concept in the document.

### 15.3 Desert King 🟡 DESIGNED

| Field | Value |
|---|---|
| Type | Boss |
| Region | Spikslia Desert |
| Health | 3000 |
| Damage | 100–120 per attack |
| Speed | Medium |
| Phases | 3 |

**Phases**

- **Phase 1:** physical attacks, sand manipulation.
- **Phase 2:** sandstorm arena, summons minions.
- **Phase 3:** giant sand form, crushing attacks.

**Abilities**

- **Sandstorm** — blinds and damages.
- **Sand Golem** — summons golem allies.
- **Descent** — crushes from above.
- **King's Wrath** — massive AOE.

**Weaknesses:** water magic (solidifies sand), frost (freezes sand), spirit projection (reveals weak points).
**Loot:** desert crown (legendary), sand essence 200–250, king's rune shard (legendary).
**Strategy:** water in phase 1, frost the golems and avoid the storm in phase 2, projection for weak points and dodge Descent in phase 3.

**Read:** the southern mirror of the Alpha — arena control instead of pack pressure. The giant sand form is the natural "phase 3 changes the silhouette" beat.

---

# Part III — Fauna and spirit-class entities (lore)

**These have no combat stat block.** The bestiary covers "enemies"; these creatures are named in `Worldbuilding.md` as world fauna. Descriptions below separate *what the lore says* from *design proposals*.

## 16. Bainovian fauna

| Creature | Lore basis | Combat proposal (not canon) |
|---|---|---|
| **Frost Bear** | "Massive bears with ice armour." | Neutral-to-hostile wilderness elite; ice-plated hide gives flat damage reduction, breakable on the back. Natural model reuse path: the hero's werebear rig at reduced scale. |
| **Spirit Hawk** | "Birds that can see into the spirit realm." | Recon/ambush flyer; reveals stealthed enemies to its allies. Non-hostile until its nest is disturbed. |
| **Stone Crab** | "Armoured creatures living in caves." | Slow armoured scavenger; high front armour, soft underside, trivial damage but blocks corridors. |
| **Storm Whale** | "Ancient creatures in frozen lakes." | Environmental/scripted presence, not a fight; surfacing under lake ice as a hazard or a set-piece. |

## 17. Spikslian fauna

| Creature | Lore basis | Combat proposal (not canon) |
|---|---|---|
| **Sand Lion** | "Desert predators." | Pack pouncer; the southern counterpart to the Thunder Wolf. Direct design ancestor of **Spiks**. |
| **Desert Hawk** | "Birds of prey." | Harasser; dive-and-retreat, weaker cousin of the Thunder Hawk. |
| **Scorpion** | "Venomous desert creatures." | Generic version of the designed **Sand Scorpion**; use as the low-tier swarm variant. |
| **Sand Fish** | "Creatures that swim through sand." | Ambush hazard; tracks the player under sand, surfaces to bite. Needs the same sand-volume system as the Desert Phantom. |
| **Camel** | "Primary transport animals." | Neutral/civilian; pack animal for caravans, flees combat. Not an enemy. |

## 18. Spirit-class entities

`Worldbuilding.md` defines five spirit types. Only one has a stat block today (the Ancient Spirit boss).

| Spirit class | Lore | Enemy role |
|---|---|---|
| **Ancestral Spirits** | Deceased Bainovians | Neutral quest-givers / summonable allies (see `SpiritCompanionSystem` — starter `wolf_spirit`). |
| **Ancient Spirits** | Beings from before recorded history | Boss tier — see **Ancient Spirit**. |
| **Nature Spirits** | Manifestations of natural forces | Elite casters tied to biomes (blizzard, sandstorm, overgrowth). |
| **Storm Spirits** | Beings of lightning and thunder | The Alpha's phase-3 "Spirit Form" and the Storm Cult's summons. |
| **Corrupted Spirits** | Twisted by forbidden magic | The default hostile spirit family — Ghost Stalker, Snow Wraith, Desert Phantom all sit here thematically. |

**Design note:** the spirit realm is described as time-distorted with mutable physics. Any spirit-realm encounter can justify non-Euclidean arenas, possession mechanics and phase changes that would be unfair in the physical world.

---

# Part IV — Faction forces and human enemies

Hostility in Bainovia is reputation-driven, not species-driven. `Faction_System.md` sets the rule: **−4 = Hated (hostile, no trade)**, **−5 = war**. So any faction can become an enemy source without a new model.

## 19. Hostile factions

| Faction | Disposition | Forces / archetypes | Named leader |
|---|---|---|---|
| **Storm Cultists** | Hostile to everyone | Fanatic casters, storm-summoners, shrine guards; the "awaken the ancient spirits" cult | — (cult, no single leader listed) |
| **Rune-Clan** | Neutral → hostile via reputation | Rune-carvers, rune-casters, rune-bound warriors | **High Rune-Caster Vekar** (55, ambitious, ruthless) |
| **Shadow-Clan** | Neutral → hostile via reputation | Stealth assassins, poisoners, shadow-step skirmishers | **Chief Zara Shadow-Walker** (45, cunning, deceptive) |
| **House Taroudant** | Rival to other houses, hostile via reputation | Merchant enforcers, hired mercenaries, desert guards | **Merchant Lord Hassan Taroudant** (55, greedy, ruthless) |
| **Bainovian clans** | Varies per clan | Clan warriors, berserkers, storm guardians | Clan chiefs (Storm-Clan, Spirit-Clan, Iron-Clan, etc.) |
| **Spikslian houses** | Neutral → hostile via reputation | Soldiers, house guards, champion duelists | Sultan Rashid Al-Medina, Prince Karim Meknes, Scholar-Leader Fatima Chefchaouen, Captain Amina Essaouira |

### 19.1 Storm Cultists 🔵 LORE

The only faction that is hostile to both Bainovia and Spikslia by default. They seek to awaken ancient spirits — which makes them the natural source of corrupted-spirit enemy waves and the story justification for the Ancient Spirit boss. Their strongholds sit in the Border Region.

**Enemy archetypes to build from them:** cult acolyte (weak caster), storm caller (lightning artillery), shrine warden (elite), cult leader (mini-boss).

### 19.2 Rune-Clan 🔵 LORE

Rune-carvers and rune-casters. The Rune Stalker's visual language (violet rune lines, forbidden script) is drawn from this faction. High Rune-Caster Vekar is a natural nemesis encounter: a human caster who fights with the same rune vocabulary the player uses.

### 19.3 Shadow-Clan 🔵 LORE

Assassins and deceivers. Chief Zara Shadow-Walker maps directly onto a Ghost Stalker-style moveset (stealth, phase, life drain) at human scale. Cheapest faction enemy to design because the stealth kit already exists in the bestiary.

### 19.4 House Taroudant 🔵 LORE

The ruthless merchant house. Enemies are paid enforcers rather than fanatics — good for "human mercenary" encounters that are morally grey rather than evil. Pairs with the designed **Bainovian Warrior** and **Spikslian Soldier** stat blocks.

### 19.5 Border Region humans 🔵 LORE

`Worldbuilding.md` lists Border Hunters (neutral traders), Desert Nomads (neutral), Rogue Scholars (neutral outcasts) and Exiled Bainovians (clanless). These are the flexible population: neutral by default, hostile if reputation drops or a quest turns them. They give the world non-faction enemies without inventing a new culture.

---

# Part V — Concept-stage and expansion enemies

## 20. Spiks — Spikslian Lion Champion 🟣 CONCEPT

> A lion-headed beast warrior: the southern kingdom's arena champion and the physical answer to Kaelar.

| Field | Value |
|---|---|
| Role | Spikslian elite / arena boss |
| Height | 2.3–2.5 m (brute class) |
| Look | Muscular brown-gold lion head, braided mane, crimson and gold war harness, clawed hands and feet, plated bracers, long kilt |
| Palette | Warm bronze, crimson, gold — deliberately clashes with the cold north, so he reads as an intruder |
| Asset state | Raw Hunyuan GLB (1.49M tris, one material, 3×4K, no rig, no animations) |
| Prepared state | Cleaned + retopo to 16k tris, 2K PBR bake (albedo/normal/ORM/metalsmooth/emission), A-pose, 2.4 m, preview rendered — **in temp only** |
| Missing | Rig (26-bone plan), 10 clips, Unity export to `Assets/Models/enemies/spiks_lion.fbx`, `SpiksAnimator.controller`, `SpiksChampionAI.cs`, scene spawn |
| Budget | 16k tris (range 12k–18k), one material, 2K atlas |

**Kit idea:** Maul Swipe, Pounce (leap to the player), Champion's Roar (buff or fear), Sand Stomp (small AOE), Lion's Mane (enrage below 40% HP).

**Clips needed:** Idle, Walk, Run, Swipe, Pounce, Roar, Hit, Stun, Death, Enrage.

**Read:** the most complete "future enemy" in the project — mesh and textures are effectively done, only rig/animation/integration remain. He is the natural second boss or the Spikslia arc's elite.

## 21. Pyroclast / Ur-Valen, the Ash Lord 🟣 CONCEPT

> A phoenix-kin archmage bound to a demon — fire where Bainovia has ice.

| Field | Value |
|---|---|
| Role | Fire/ash boss or elite caster (Spikslia or Storm Hold arc) |
| Forms | Humanoid 6'5"; phoenix form ~9'5" with wingspan |
| Look | Obsidian black, ash grey, ember orange, molten red, ancient gold, cinder gem; ember glow on eyes, chest and hands; fire/ash runes on cloth and armour |
| Asset state | **2D concept only** — 3 PNG sheets, no mesh, no rig, no animations |
| Target spec | 20,908 tris / 44,237 verts, 4K PBR set |

**Kit idea:** Ash Bolt (ranged), Flame Wall (area denial), Phoenix Dive (air charge), Cinder Ring (area burst), Ember Rebirth (once per fight, phoenix form).

**Clips needed:** Idle (staff float), Walk, Cast, Staff Slam, Phoenix Dive, Wing Burst (phoenix only), Hit, Stun, Death.

**Read:** highest effort, highest payoff. Two forms give a built-in two-phase fight. In the cold night grade he needs a warm ember light and strong rim to read as an intentional intruder rather than a palette error.

## 22. Elder Werebear / clan champion variants 🟣 CONCEPT

The cheapest new enemy in the project: reuse the hero's URSIAN skeleton, rig and humanoid clips.

| Variant | Change | Role |
|---|---|---|
| **Elder Werebear** | Larger scale, scarred hide, silver mane, dimmer runes | Mini-boss / clan elder |
| **Rune-bound champion** | Violet emissive runes, rune plates, broken chains | Corrupted clan elite |
| **Rival clan champion** | Crimson runes, different armour pieces, war paint | Duel encounter / faction nemesis |

Budget 18k–22k tris for group variants (do not drop below 20k for a solo silhouette). Same animation set, different materials and proportions — the fastest path to a second "werebear-sized" enemy.

## 23. Unnamed fifth enemy (escape hatch) 🟣 CONCEPT

`ENEMY_CONCEPT_PROMPTS.md` reserves a slot for one brand-new enemy using the same recipe: pick a family (beast, brute, caster), give it **one** unique silhouette hook, **one** accent glow (crimson, violet or frost cyan — never hero blue unless it is a boss), one size and one triangle budget from `Enemy_Rework.md` §3, then request the same 10-view turnaround.

---

# Enemy systems reference

## 24. Tiers and HP bands (`Combat_System.md`)

| Tier | Health band | Behaviour | Weakness | Finisher |
|---|---|---|---|---|
| Standard | 100–300 | Aggressive, simple patterns | Light attacks, parries | At 25% HP |
| Elite | 500–1000 | Complex patterns, special attacks | Rune magic, timing | At 10% HP |
| Boss | 2000–5000 | Multiple phases, unique mechanics | Spirit abilities, environment | Cinematic at 0% |

**Live calibration:** the live roster sits *below* these bands (60–120 normal, 1500 boss). The prototype is tuned for a short camp fight, not the full game's scaling. The Frost Brute (120) and Rune Beast (250) bracket the standard tier; Crystal Golem (600), Ice Giant (800), Rune Sentinel (700) sit in elite; the three bestiary bosses sit at 2000–3000.

## 25. Status effects and weaknesses

| Effect | Source | Result |
|---|---|---|
| Frost | Frost rune, Ice Giant aura, Snow Wraith | Movement slow (live: 3.5 s at 0.4×) + icy tint |
| Lightning | Storm rune, Thunder Wolf/Hawk, Alpha | Brief stun |
| Wind | Wind rune, Thunder Hawk | Knockback |
| Spirit | Spirit abilities | Reveals hidden/stealthed enemies |
| Fire | Fire rune, Pyroclast | Burns regeneration, melts ice armour, burns wraps |
| Water | Desert content | Solidifies sand forms |
| Poison | Sand Scorpion | Damage over time |
| Curse | Tomb Guardian | Stat reduction |

**Live status implementation:** only frost slow exists (`EnemyStatus.ApplySlow`), applied by `RuneMagicSystem`'s Frost rune. Stun exists as an AI state (`EnemyAI.Stun`) but no live enemy ability applies it.

## 26. AI states and group behaviour

**State machine (design):** Idle → Patrol → Alert → Combat → Stunned → Fleeing → Berserk.

**Live state machine (`EnemyAI`):** Idle, Patrol, Chase, Attack, Stunned, Flee. `Alert` and `Berserk` are not implemented; `Flee` exists but is never triggered automatically.

**Group behaviour (design):** pack tactics (wolves coordinate), shield-wall formation (soldiers), support units (healers/buffers), retreat when badly damaged. **Live:** none of this — each enemy runs an independent `EnemyAI` with no communication.

## 27. Technical specs (bestiary targets)

| Field | Range |
|---|---|
| Health | 50–3000 |
| Damage | 10–120 per attack |
| Speed | Slow to Very Fast |
| Detection range | 10–50 m |
| Aggro range | 5–20 m |
| Animation set | 2–3 idle, walk/run, 3–5 attacks, 3–5 hit reactions, 2–3 deaths, unique ability clips |

## 28. Difficulty scaling (design)

Health and damage scale with player level; abilities unlock at higher levels; AI gets smarter at higher difficulties. **Not implemented** — live enemies use fixed serialized values.

---

# Appendix A — Stat cross-check (bestiary vs live)

| Enemy | Bestiary HP | Live HP | Bestiary damage | Live damage | Note |
|---|---:|---:|---|---|---|
| Thunder Wolf | 150 | **60** | 15–25 (bite 30) | **8** | Live is ~40% of design HP |
| Frost Brute | — (no entry) | **120** | — | **14** | Needs a bestiary entry |
| Rune Stalker | — (no entry) | **80** | — | **12** | Needs a bestiary entry |
| Alpha Loup-Tonnerre | 2000 (as Alpha Storm Wolf) | **1500** | 80–100 | **18–35/ability** | Name and kit differ; live has no summons/spirit form |
| Spirit Bear | 400 | — | 40–60 | — | Design only |
| Ghost Stalker | 100 | — | 20–30 | — | Design only |
| Rune Beast | 250 | — | 30–40 | — | Design only |
| Crystal Golem | 600 | — | 50–70 | — | Design only |
| Ice Giant | 800 | — | 60–80 | — | Design only |
| Snow Wraith | 500 | — | 40–50 | — | Design only |
| Desert Phantom | 200 | — | 25–35 | — | Design only |
| Tomb Guardian | 350 | — | 35–45 | — | Design only |
| Bainovian Warrior | 120 | — | 20–30 | — | Same HP as live Frost Brute |
| Spikslian Soldier | 100 | — | 15–25 | — | Design only |
| Rune Sentinel | 700 | — | 55–65 | — | Design only |
| Spirit Statue | 500 | — | 45–55 | — | Design only |
| Thunder Hawk | 80 | — | 15–20 | — | Design only |
| Sand Scorpion | 60 | — | 20–30 | — | Design only |
| Ancient Spirit | 2500 | — | 90–110 | — | Design only |
| Desert King | 3000 | — | 100–120 | — | Design only |

**Rule of thumb:** live normal enemies are roughly **40–50%** of their bestiary HP and **~30–50%** of their bestiary damage. The boss is **75%** of bestiary HP but uses a much lower per-hit damage model with three phases. Do not mix the two scales in one encounter.

---

# Appendix B — Gaps, conflicts and open questions

| # | Issue | Detail | Suggested resolution |
|---|---|---|---|
| 1 | Two names for the boss | Bestiary: **Alpha Storm Wolf**. Live: **Alpha Loup-Tonnerre**. | Pick one as the in-world name and one as the title, or treat "Loup-Tonnerre" as the Bainovian name and "Alpha Storm Wolf" as the bestiary/common name. |
| 2 | Two enemies have no bestiary entry | Frost Brute and Rune Stalker are live but undocumented. | Add entries to `Enemy_Bestiary.md` (already a checklist item in `Enemy_Rework.md` §10). |
| 3 | Bestiary numbers exceed live numbers | See Appendix A. | Keep bestiary as "full game target", live as "prototype tuning"; state this in both docs. |
| 4 | Boss kit incomplete | Alpha Howl and Spirit Form are designed but not coded. | Add summon + phase-3 invulnerability to `BossAI` after the model swap. |
| 5 | No ranged live enemy | Rune Stalker is designed as a caster but only melees. | Implement Rune Bolt + Shadow Step hooks in `EnemyAI`. |
| 6 | No automatic flee | `EnemyAI.Flee()` exists but nothing calls it. | Add a low-HP threshold check, or remove the state. |
| 7 | No loot system | Only spirit essence is granted on death. | Build a loot table before adding bestiary drop lists. |
| 8 | No anti-air | Thunder Hawk cannot exist without it. | Design anti-air before modelling the hawk. |
| 9 | No sand-volume system | Desert Phantom and Sand Fish depend on it. | Defer southern enemies until terrain volumes exist. |
| 10 | `EnemyStatus` tint breaks on glTFast | Writes `material.color`, which PBR materials ignore. | Use emission or a frost overlay before new models land. |
| 11 | Placeholder silhouettes | Kenney/KayKit models read as toys at camera distance. | Continue the `Enemy_Rework.md` model pipeline. |
| 12 | Company name | Still `DefaultCompany` in player settings. | Set the studio name when decided (unrelated to enemies, but affects build identity). |
| 13 | Spiks status wording | `SPIKS_CHATGPT_PROMPT.md` calls Spiks a "placeholder boss-tier enemy", but no Spiks object, prefab or model exists in `bainovia-unity/Assets` and the builder never spawns him. | Treat Spiks as concept-stage until the FBX, controller and `CreateEnemy`/boss spawn land; fix the prompt's wording. |

---

# Appendix C — How to add a new enemy

Everything is generated. **Never hand-edit `Assets/Scenes/BainoviaPrototype.unity`.**

1. **Model** — export FBX/GLB to `bainovia-unity/Assets/Models/enemies/` (create the folder when the first real model lands). Keep placeholders until the swap is verified.
2. **Spawn** — add a `CreateEnemy(...)` call in `CreateEnemies()`:
   `CreateEnemy(name, position, modelFile, modelHeight, tint, maxHealth, damage, targetId)`.
   The helper builds tag/layer, model, collider, NavMeshAgent (speed 5), Animator (`EnemyAnimator.controller`), `Health`, `EnemyAI`, `EnemyHealthBar`, `EnemyStatus`.
3. **Boss variant** — use `CreateBoss()` as the template: agent speed 6, `BossAI`, `TempestAura`, hidden `LightningWarning` template, `StormGlow` ring.
4. **Quest hook** — give `Health.targetId` a unique string; add a `QuestSystem.QuestObjective` with `ObjectiveType.Kill` and the same `targetId` in the builder's quest setup.
5. **Animation** — add states/parameters to `EnemyAnimator.controller` (or a family controller). Match clip timings to the code's fixed hit timings, or move damage to animation events.
6. **Status/VFX** — reuse `EnemyStatus` for slows; add ability hooks (cooldown, range check, VFX) in `EnemyAI` or a small ability component.
7. **Verify** — run `BainoviaSceneBuilder.FullBuild`, check `build.log` for `BAINOVIA BUILD SUCCEEDED`, then check `Player.log` for missing clips/materials and `Failed to create agent`.
8. **Document** — add the enemy here and in `Enemy_Bestiary.md`, with live vs design numbers clearly separated.

**Build command**

```
Unity.exe -batchmode -quit -nographics -projectPath "C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia\bainovia-unity" -executeMethod BainoviaSceneBuilder.FullBuild -logFile "C:\Users\ismai\OneDrive\Documents\ChatGPT\bainovia\build.log"
```

---

# Appendix D — Source map

| Topic | File |
|---|---|
| Live spawns, stats, models, quests, dialogue | `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs` |
| Base AI, states, detection/attack ranges | `bainovia-unity/Assets/Scripts/EnemyAI.cs` |
| Boss phases, abilities, rewards | `bainovia-unity/Assets/Scripts/BossAI.cs` |
| Slow/stun status | `bainovia-unity/Assets/Scripts/EnemyStatus.cs` |
| World-space health bars | `bainovia-unity/Assets/Scripts/EnemyHealthBar.cs` |
| Death, quest callback, essence | `bainovia-unity/Assets/Scripts/Health.cs` |
| Quest objectives and target IDs | `bainovia-unity/Assets/Scripts/QuestSystem.cs` |
| Frost rune slow application | `bainovia-unity/Assets/Scripts/RuneMagicSystem.cs` |
| Full designed roster | `Enemy_Bestiary.md` |
| 3D rework brief, budgets, kits, expansion appendix | `Enemy_Rework.md` |
| Concept art prompts | `ENEMY_CONCEPT_PROMPTS.md` |
| Regions, fauna, spirits | `Worldbuilding.md` |
| Factions, leaders, reputation | `Faction_System.md` |
| Tiers, finishers, weaknesses | `Combat_System.md` |
| Rune elements and combos | `Magic_Runes_System.md` |
| Build state and open items | `HANDOFF.md` |

---

*Codex version 1.0 — compiled 2026-12-20 from live build data and repo design docs. Live values verified against `BainoviaSceneBuilder.cs`, `EnemyAI.cs` and `BossAI.cs`; bestiary values from `Enemy_Bestiary.md` v1.0 (May 2026).*
