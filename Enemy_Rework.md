# Bainovia - Enemy 3D Rework Brief

Status: working document for the prototype rework.
Scope: every enemy that the prototype scene shows today.
Related files: `Enemy_Bestiary.md` (lore and full roster), `HANDOFF.md` (build and verification), `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs` (scene and placement).

---

## 1. Why the enemies need a rework

The prototype uses small cartoon-style sample models as placeholders. They do not belong to the dark-fantasy look of Bainovia.

Current problems:

1. **Style clash.** The hero is a dark, textured werebear. The enemies are bright, smooth, pastel toy models (blue-grey brute, cream wolf, purple skeleton). All enemies in one fight look like they come from different games.
2. **Weak silhouette.** From the game camera (distance 15.5, pitch 46, FOV 45) the enemies read as small blobs. The hero and the enemies are hard to tell apart in a crowd.
3. **No animation.** The enemies have an Animator with an empty state machine. They slide, turn and hit with no attack, hit, death or ability animation.
4. **No ability tells.** The boss moves and deals damage with no windup pose. The player cannot read a roar, a lightning cast or a charge before it hits.
5. **Flat materials.** The models have no rim light, no emissive accents and no ice, fur or rune detail. They do not react to the storm-night light (cold moon, warm campfire, electric-blue hero ring).
6. **Broken boss identity.** The boss `Alpha Loup-Tonnerre` is the same wolf model as the small Thunder Wolf, only scaled up and tinted. The pack leader must look like a different tier of creature.

Target look (same direction as the current scene): **stylized realism, cold storm night, deep blue and slate palette, steel-silver highlights, electric-blue rune light, one warm amber accent from the campfire.** Enemies use dark bodies with **crimson, violet or icy-cyan accents** so the player can read threat fast.

---

## 2. Enemies shown in the prototype now

From `BainoviaSceneBuilder.CreateEnemies()` and `CreateBoss()`:

| Enemy | Count | Placeholder model | Height | HP | Damage | Speed | Script |
|---|---|---|---|---|---|---|---|
| Thunder Wolf | 2 | `kenney/wolf.glb` | 1.1 m | 60 | 8 | 5 | `EnemyAI` |
| Frost Brute | 1 | `kaykit/barbarian.glb` | 2.2 m | 120 | 14 | 5 | `EnemyAI` |
| Rune Stalker | 1 | `kaykit/skeleton_rogue.glb` | 1.9 m | 80 | 12 | 5 | `EnemyAI` |
| Alpha Loup-Tonnerre (boss) | 1 | `kenney/wolf.glb` | 2.4 m | 1500 | 18 / 25 / 30 / 35 | 6 | `BossAI` |

Engine facts that the new models must fit:

- Collider: `AddColliderFromBounds()` builds one box collider from the renderer bounds. No manual collider work is needed.
- Health bar: `EnemyHealthBar` puts the bar above the highest renderer bound. Bar size is 2.2 m x 0.24 m with 0.50 m clearance. A taller model moves its bar up automatically.
- Tint: `CreateEnemy()` calls `TintModel(model, color, 0.12f)`. The colour argument in `CreateEnemies()` is a **multiply tint**, not a flat paint. A neutral grey or near-white source texture tints best.
- Boss: `TintModel(model, cold blue tint, 0.10f)`, plus children `StormGlow` (rune ring quad under the boss) and `TempestAura` (hidden until phase 2).
- NavMesh agent: radius from the default bake, speed 5 (enemies) or 6 (boss), stopping distance 2.
- Available humanoid clips today (`Assets/Animations/RPG`): idle, run, jump, fall, get hit, 2H sword attack 1 and 2, unarmed attack left and right, death. No wolf, brute or boss clips exist yet.
- `BossAI` calls `animator.SetTrigger("Roar")`. `EnemyAnimator.controller` has no `Roar` parameter, so the trigger is silently ignored. The rework animator must add it.
- `EnemyAnimator.controller` parameters now: `IsWalking`, `IsRunning`, `IsAttacking`, `IsStunned`, `IsDead`, `Attack`.

---

## 3. Shared 3D art rules for all enemies

Use these rules for every enemy so the roster looks like one family.

**Palette (multiply-tint safe, mid values around 0.5-0.75 grey):**

- Base hide, fur, cloth: dark slate blue `#2A3242` to `#4A5568`.
- Metal (steel, iron): cold blue-grey `#7C8CA6`, low gloss so it does not mirror the sky.
- Ice and frost: pale cyan `#A9D8EA`, darker core `#5E93B0`.
- Rune and magic accents (emissive): storm electric blue `#3FA9FF`, corrupted violet `#7A4BD6`, dried-blood crimson `#A8202A`.
- Warm accent only on fire and torch props. Keep enemies cold.

**Rendering:**

- One material per enemy where possible (texture atlas). Built-in RP Standard or glTFast PBR. No new packages.
- Roughness medium-high (0.65-0.9). Metallic 0 on cloth and fur, 0.4-0.8 on metal.
- Soft normal/bump detail on fur and cloth is welcome. Keep the low-poly faceted look mild: stylized realism, not flat-shaded toys.
- Emissive parts (eyes, runes, cracks) must use emission so they glow in the night grade.
- Vertex colours or texture. No shader that needs URP/HDRP.

**Silhouette and readability:**

- Strong outline at 17-25 m from the camera: large head, shoulders or horns; clear front/back (so the turn reads).
- Each enemy needs a distinct shape, not just a distinct colour:
  - Thunder Wolf: low, long, narrow, pointed ears and tail.
  - Frost Brute: wide, top-heavy block, big forearms and shoulders.
  - Rune Stalker: tall, thin, bent forward, long limbs, hood and blade.
  - Alpha Loup-Tonnerre: massive chest and mane, long legs, back-mounted storm spikes or rune mane.
- Enemy colour must not match the hero aura ring. The hero is dark fur with an electric-blue ground ring. Enemies get crimson/violet accents (ordinary) and blue-violet lightning only for the boss.

**Poly and texture budget:**

Per-character targets (agreed numbers). The target is the number to aim for. The range is the allowed window.

| Character | Target tris | Range | Texture | Notes |
|---|---|---|---|---|
| Thunder Wolf (x2 in the pack) | 8k | 6k-10k | 1 x 1K atlas | Spawns in pairs, so keep it cheap |
| Rune Stalker | 10k | 8k-12k | 1 x 1K atlas | Thin shape, low surface area |
| Frost Brute | 12k | 10k-14k | 1 x 2K atlas | Big body and ice armour |
| Spiks (Spikslian Champion) | 16k | 12k-18k | 1 x 2K atlas | Elite; see A.3 |
| Alpha Loup-Tonnerre (boss) | 28k | 20k-30k | 1 x 2K atlas (4K only if the storm spikes need it) | One unit, must read as a higher tier |
| URSIAN (hero) | about 30k | 25k-35k | 1 material, 2K atlas | Always on screen; see A.1 |

Budget rules:

- One material per character (one texture atlas). Draw calls cost more than triangles at this scale.
- Put small detail (claws, beads, embroidery, fur strands, rune lines) in the normal map, not in the mesh.
- One fight (2 wolves + stalker + brute + Spiks + boss) is about 82k tris, plus the hero: about 112k tris in view. That is light for the target PC.
- Optional LODs only if a model is seen far away: LOD1 at about 50%, LOD2 at about 20% past about 25 m.
- URSIAN clan-champion variants can stay at 25k-30k. If several variants fight at once, drop them to 18k-22k each.
- Do not push detail past the range. From the game camera (distance 15.5 m) it reads as noise, not as a better silhouette.

**Rigs:**

- Humanoids (Frost Brute, Rune Stalker): humanoid or generic rig with root at the feet, forward +Z, scale 1 unit = 1 m. Humanoid lets the existing RPG clips drive locomotion, hit and death.
- Quadrupeds (Thunder Wolf, Alpha): four-leg rig with spine, neck, head, jaw, tail (3+ bones) and ears. Needs new clips.
- Export FBX or GLB to `Assets/Models/enemies/`. Keep the old placeholder files until the swap is verified.

---

## 4. Thunder Wolf (pack hunter)

**Role:** fast melee pressure in a group. Two spawn at start. The pack is the first enemy the player meets.

**Lore fit (from `Enemy_Bestiary.md`):** corrupted spirit beast of Bainovia. Pack hunter with lightning attacks. Weak to frost and spirit abilities. Drops wolf pelt, spirit essence, lightning rune shard (rare).

### 3D design

- **Budget:** 8k tris target (range 6k-10k), one material, 1K atlas.
- **Size:** shoulder height 1.05-1.15 m, body length 2.0 m. Current placeholder is 1.1 m tall and reads as a plush toy.
- **Shape:** lean, long-legged winter wolf. Narrow waist, deep chest, large head with a long snout, pointed ears, heavy tail. Fur clumps on the neck and shoulders. Ribs and hip bones show slightly.
- **Surface:** dark slate-blue winter coat, darker back, pale frost-grey throat and belly. Frost crystals on ears, back and tail tip. Faint electric-blue glow in eyes and between the neck fur (charged state).
- **Accent:** a broken rune collar or shard of rune-stone in the shoulder. It glows cyan when the wolf is about to use a lightning bite and violet when it is slowed by frost.
- **Readable states:** normal (blue eyes), charged (fur sparks), slowed (ice-blue tint), dead (lying on the side).
- **Tint in builder:** neutral cold grey texture. Current multiply tint `(0.36, 0.42, 0.62)` can be replaced by white once the texture is authored in the palette.

### Kit

Prototype now: only chase and one melee hit (8 damage). Bestiary: Lightning Bite 30, Pack Howl, Spirit Dash.

| Ability | Range | Damage | Cooldown | Tell | Notes |
|---|---|---|---|---|---|
| Bite | 2.5 m | 8 | 2.0 s | Head low, lunge | Current prototype attack |
| Lightning Bite | 2.5 m | +8 shock, 1.5 s stun risk | 8 s | Fur sparks, ears back, 0.45 s crouch | Needs a charge VFX on jaw |
| Spirit Dash | 6-8 m | 0 | 9 s | Body fades to smoke, eyes streak | Short dash to flank or retreat |
| Pack Howl | 10 m aura | 0 | 20 s | Head up, howl pose, ring pulse | Gives nearby wolves +20% speed for 6 s. One wolf per pack |

**Behaviour:** circle the hero at 3-5 m, bite from the side, dash out after two hits. Keep the pack limit at 3 alive.

### Animations

| Clip | Loop | Length | Notes |
|---|---|---|---|
| Idle | yes | 2.0-3.0 s | Breathing, ear twitch, tail sway |
| Walk | yes | 1.0 s | Slow prowl, used when far |
| Run | yes | 0.6 s | Gallop, root motion off (NavMesh drives movement) |
| Bite | no | 0.6 s | 0.15 s windup, hit frame at 0.25 s |
| Lightning Bite | no | 0.9 s | 0.45 s charge, snap at 0.55 s |
| Spirit Dash | no | 0.5 s | Crouch, stretch, dissolve |
| Howl | no | 1.6 s | Head raised, chest out |
| Hit | no | 0.35 s | Flinch, two variants if possible |
| Stunned | yes | 1.2 s | Head shake, stagger loop |
| Death | no | 1.0 s | Collapse, stay as corpse for 2 s |

---

## 5. Frost Brute (armoured front-liner)

**Role:** slow heavy hitter. Soaks damage and breaks the player's position. One spawns near the camp.

**Lore fit:** not named in `Enemy_Bestiary.md` yet. It fits the Bainovian clan lore. A corrupted northern clan warrior or berserker frozen into his own frost-bound armour. Fits the bestiary "Bainovian Warrior" entry. Add a bestiary entry later.

### 3D design

- **Budget:** 12k tris target (range 10k-14k), one material, 2K atlas.
- **Size:** 2.4-2.6 m tall, 1.5 m wide at the shoulders. Current placeholder is 2.2 m. Make him clearly taller than the hero (2.3 m werebear) and much wider.
- **Shape:** top-heavy block. Small waist, huge ribcage and shoulders, very long thick forearms and big hands, short thick legs. Head sunk between shoulders with a tusked jaw or a horned iron helm. One shoulder carries a slab of frozen stone or glacier ice.
- **Surface:** dark grey-blue leather and fur wraps under pitted cold iron plates. Rime of white frost on shoulders, forearms and beard. Ice shards grow from the left forearm and the back. Leather straps, bone charms and clan runes carved into the plates.
- **Accent:** frost cracks glow pale cyan `#A9D8EA` on the ice arm. A storm rune on the chest plate glows faint violet when he winds up a slam.
- **Readable states:** normal, frost armour cracked (below 50% HP, plates break off), enraged (red eyes, breath fog).
- **Weapon:** heavy two-handed ice maul or bare frozen fists. A maul gives a clear long attack silhouette.

### Kit

Prototype now: chase and one melee hit (14 damage).

| Ability | Range | Damage | Cooldown | Tell | Notes |
|---|---|---|---|---|---|
| Maul / Hammer Fist | 2.8 m | 14 | 2.4 s | Slow overhead raise, 0.5 s | Slow, easy to dodge |
| Frost Slam | 4.0 m circle | 20 + 40% slow for 4 s | 9 s | Both arms up, ice ring on ground, 0.8 s | Ground cracks, frost VFX |
| Ice Charge | straight 7 m | 16 | 12 s | Low shoulder, stomp, 0.5 s | Short, slower version of the boss charge |
| Frozen Roar | 5 m cone | 0 + fear 1 s | 18 s | Chest out, arms wide | Optional. Use only if time allows |

**Behaviour:** walks straight at the player, no flanking. Attacks when the player is in range. Below 50% HP the armour cracks and his speed rises by 15%. Weak to fire and heavy attacks (per bestiary). A stun from the player interrupts the Frost Slam windup.

### Animations

| Clip | Loop | Length | Notes |
|---|---|---|---|
| Idle | yes | 2.5 s | Heavy breathing, weight shift |
| Walk | yes | 1.4 s | Stomping, arms swing low |
| Run | yes | 0.9 s | Short lumbering jog, used only on Ice Charge |
| Attack | no | 1.1 s | Overhead maul, 0.5 s windup, slam at 0.6 s |
| Frost Slam | no | 1.4 s | Both arms up, hard slam, ground shake |
| Ice Charge | no | 1.0 s | Crouch, shoulder-first dash |
| Hit | no | 0.4 s | Small stagger. Armour plates rattle |
| Stunned | yes | 1.5 s | On one knee, head down |
| Death | no | 1.4 s | Falls forward, ice shatters |
| Armour Break | no | 0.8 s | Optional phase-flinch at 50% HP |

---

## 6. Rune Stalker (rune assassin / caster)

**Role:** agile skirmisher that punishes players who stand still or ignore the back line. One spawns south of the camp.

**Lore fit:** a rune-mutated creature from the Rune Canyons, close to the bestiary "Rune Beast" / "Ghost Stalker". An emaciated humanoid hollowed out by a forbidden rune and held together by violet rune light.

### 3D design

- **Budget:** 10k tris target (range 8k-12k), one material, 1K atlas.
- **Size:** 1.95-2.05 m tall, very thin (about 0.5 m at the shoulders), hunched forward so the head sits at 1.7 m. Current placeholder is 1.9 m.
- **Shape:** long thin limbs, big hands with long fingers, narrow chest with visible ribs, elongated skull-like head or a torn hood with a void inside. An uneven back hump or a shard of rune crystal growing out of the spine. Carries a curved rune dagger or a thin rune staff.
- **Surface:** tar-black ragged cloth wraps, ash-grey dried skin or bone, cold slate highlights. Violet rune lines crawl up the arms, spine and jaw. No bright purple paint like the placeholder skeleton.
- **Accent:** eyes and rune lines glow corrupted violet `#7A4BD6`. The chest rune glows bright before a Rune Bolt or a Life Drain. When it teleports, the body turns to a thin smoke streak with two violet eye trails.
- **Readable states:** normal (violet glow), casting (chest rune bright, arms raised), faded/blinked, dead (collapses into cloth pile and dust).
- **Contrast:** must read as a thin, tall, dark shape with violet glow. Do not use blue glow (the hero owns electric blue).

### Kit

Prototype now: chase and one melee hit (12 damage).

| Ability | Range | Damage | Cooldown | Tell | Notes |
|---|---|---|---|---|---|
| Rune Dagger | 2.2 m | 12 | 1.8 s | Quick arm pull, 0.25 s | Fast light hit |
| Rune Bolt | 8-12 m | 16 | 5 s | Chest rune bright, arm out, 0.5 s | Straight projectile with trail |
| Shadow Step | 6 m | 0 | 10 s | Body dissolves to smoke, 0.4 s | Teleports behind the player, then Dagger |
| Life Drain | 5 m cone | 8 + heals 8 HP | 14 s | Both hands forward, violet link, 0.6 s | Only when under 50% HP |

**Behaviour:** stays at 5-7 m, fires Rune Bolt, Shadow Steps behind the player, one or two Dagger hits, then backs off. Never stands in the hero's melee range for long. Weak to spirit and light (bestiary). Stun locks it out of Shadow Step.

### Animations

| Clip | Loop | Length | Notes |
|---|---|---|---|
| Idle | yes | 2.0 s | Twitchy, head tilts, fingers flex |
| Walk | yes | 0.9 s | Slow stalking step, hunched |
| Run | yes | 0.55 s | Quick scuttle, long strides |
| Dagger | no | 0.55 s | 0.2 s windup, slash at 0.3 s |
| Rune Bolt | no | 0.8 s | Arms out, chest thrusts, 0.5 s release |
| Shadow Step | no | 0.6 s | Crouch, dissolve, reappear pose |
| Life Drain | no | 1.2 s | Hands reach forward, hold channel |
| Hit | no | 0.3 s | Sharp flinch, quick recovery |
| Stunned | yes | 1.0 s | Bent over, runes flicker |
| Death | no | 1.1 s | Collapses, cloth and rune dust |

---

## 7. Alpha Loup-Tonnerre (boss - Alpha Storm Wolf)

**Role:** the pack leader and the first boss. Arrives about 10 seconds after start from `(30, 0, -26)`.

**Lore fit (bestiary "Alpha Storm Wolf"):** boss of Frost Peaks, 3 phases. Alpha Howl calls the pack, Storm Call strikes the arena with lightning, Spirit Form gives invulnerability and area damage, Pack Leader buffs nearby wolves. Weak to frost and spirit abilities. Drops alpha pelt, storm essence, alpha rune shard.

### 3D design

- **Budget:** 28k tris target (range 20k-30k), one material, 2K atlas (4K only if the storm spikes need it).
- **Size:** 2.2 m at the shoulder, 3.6-3.8 m long. Current placeholder is the small wolf scaled to 2.4 m and reads as a big puppy. He must be about twice the Thunder Wolf in mass.
- **Shape:** a huge wolf with an oversized chest, thick neck and shoulders, long powerful front legs, big paws, a massive head with a broad jaw and long fangs. Ears swept back. Thick mane that runs into a ridge of storm spikes or crystal shards along the spine. A long tail that ends in a lightning-shaped tuft.
- **Surface:** near-black blue-grey coat with a silver-frost mane, scarred muzzle, old battle wounds on the flank. Metal or rune bracers on the front legs. Frost crystals and storm rune plates on the shoulder and spine. Heavy brow and glowing eyes.
- **Accent:** eyes and rune plates glow electric blue-violet `#3FA9FF` in phases 1-2, then shift to hot storm white-violet `#B9A8FF` with arcing sparks in phase 3 (enraged). Room for a violet-blue flame mane in phase 3.
- **Phase visuals:**
  - Phase 1 (100-66% HP): normal coat, faint blue rune glow, storm ring (StormGlow) under him.
  - Phase 2 (66-33% HP): storm aura active (TempestAura ring grows around him), sparks on the mane, blue lightning crackle on the tail.
  - Phase 3 (under 33% HP): enraged. Aura at 1.5x scale, eyes bright, flame-like storm mane, heavier breath fog and lightning arcs. Damage x1.5.
- **Boss tell readability:** he is the biggest shape on screen. The mane and spikes must separate him from the wolves at a glance. The player must never confuse him with a pack wolf.
- **Part split:** keep the body as one skinned mesh. Add a parented jaw bone for the roar and bite. Add two optional particle anchors on the spine and tail.

### Kit (as coded in `BossAI.cs`)

| Ability | Code | Range | Damage | Timing | Tell |
|---|---|---|---|---|---|
| Claw Combo | `RunCombo`, `comboHits` 3, `comboDelay` 0.35 | 4.5 m | 18 x 3 | 3 quick hits | Short snarl, low head, claw swipe chain |
| Pack Roar | `RunRoar`, radius 6 | 6 m circle | 25 | 0.4 s to hit | Rear up, chest out, shock ring, 0.4 s |
| Storm Call | `RunLightning`, radius 2.5 | 2.5 m circle at player | 30 | 0.9 s windup | Warning circle on ground (replace the flat yellow cylinder with a rune circle), tail raised, eyes flash |
| Thunder Charge | `RunCharge`, speed 18, 0.8 s, reach 1.8 m | straight line | 35 | 0.35 s windup | Head low, paw scrape, lightning trail |
| Phase shift | `EnterNextPhase` at 66% and 33% | 5 m burst | 0 | 1.5 s | Roar pose + aura burst text "The Pack Leader Calls the Storm!" / "ALPHA LOUP-TONNERRE ENRAGED!" |

Bestiary extras for later (not coded yet): **Alpha Howl** (summon 2 Thunder Wolves once per phase), **Spirit Form** phase 3 (short invulnerable window with area pulses).

Attack picking (`PickAttack`): close range favors combo (45) and roar (20); ranged favors lightning (45+) and charge (10-20). Phase 2+ raises lightning weight by 5 and charge weight by 10. Phase cooldowns shrink by phase.

### Animations

| Clip | Loop | Length | Trigger / use |
|---|---|---|---|
| Idle | yes | 2.5 s | Low growl breathing, mane subtle, tail sway |
| Walk | yes | 1.1 s | Heavy prowl |
| Run | yes | 0.65 s | Long bounding gallop |
| Claw Combo | no | 1.2 s | Three swipes at 0.3 s, 0.6 s, 0.9 s; `Attack` trigger |
| Roar | no | 1.4 s | Rear up, head back, slam down; `Roar` trigger (add to controller) |
| Storm Call | no | 1.2 s | Sit back, tail up, head to sky, call burst at 0.9 s |
| Thunder Charge | no | 1.0 s | Crouch, paw scrape 0.35 s, then low headlong dash loop if needed |
| Hit | no | 0.3 s | Short flinch, no stagger |
| Stunned | yes | 1.2 s | Head low, shake |
| Death | no | 2.0 s | Stagger, collapse on the side, 4 s fade (boss corpse stays) |
| Phase Shift | no | 1.5 s | Rage crouch, mane flare, full-body shake |

---

## 8. Animation controller changes

`EnemyAnimator.controller` needs real states. Suggested parameters:

- Existing: `IsWalking`, `IsRunning`, `IsAttacking`, `IsStunned`, `IsDead`, `Attack`.
- Add: `Roar` (trigger), `Cast` (trigger), `Howl` (trigger), `Charge` (trigger), `Phase` (trigger), `Hit` (trigger).
- Optional: `EnemyType` (int) or one controller per family (`WolfAnimator`, `BruteAnimator`, `StalkerAnimator`, `BossAnimator`). One controller per family is simpler and safer.

State graph per family: Idle <-> Walk/Run (speed), Any -> Attack / Cast / Roar / Charge / Phase -> Idle, Any -> Hit -> Idle, Any -> Stunned (loop) -> Idle, Any -> Death (no exit).

Notes:

- `BossAI` checks nothing about animation length. Hit timings are fixed (`WaitForSecondsRealtime`). Match the clip timing in the tables above to the code timings, or move the damage moment to an animation event if the code may change.
- `EnemyAI` has only one `Attack` trigger and one `damage`. New abilities need small hooks in `EnemyAI` (cooldowns, range checks, VFX spawn) or a new small ability component.
- `EnemyStatus` handles the frost slow. Its tint uses `material.color`, which does not exist on glTFast PBR materials (`baseColorFactor`). Fix this when the new models land so the slow visual works on every enemy. Better: spawn a frost overlay or change emission instead of the base colour.

---

## 9. VFX and sound notes (small, fit the current pipeline)

- Lightning Bite: 3-4 short cyan sparks at the jaw, 0.3 s.
- Frost Slam: flat rune ring decal on the ground (reuse `ProceduralRuneRingTexture`), then a white-cyan shock ring and snow puffs.
- Rune Bolt: small violet orb with a trail, 12 m/s.
- Shadow Step: dark smoke puff at start, violet flash at the end point.
- Storm Call warning: replace the flat yellow cylinder with a ground rune circle (pulsing blue-white) that fills over 0.9 s.
- Boss charge: a faint blue streak and small snow kick particles at the paws.
- Slow (frost): pale cyan crystal overlay or rim, not a pink/grey base-colour lerp.
- Keep the existing `CombatFX` damage numbers and floating combat text.
- Sound: one bite/hit set per family, one roar, one thunder crack, one ice shatter, one teleport whoosh.

---

## 10. Delivery order and checklist

**Order (impact first):**

1. Alpha Loup-Tonnerre boss model, clips, and Storm Call warning. He is the biggest visual break and the boss is a different model tier.
2. Thunder Wolf model + clips (appears twice, first fight).
3. Frost Brute model + clips.
4. Rune Stalker model + clips.
5. Ability hooks in `EnemyAI`, VFX pass, animator parameters, `EnemyStatus` fix.

**Checklist per enemy (must all pass before "done"):**

- [ ] Model height and width match the table in this document.
- [ ] Reads clearly from camera distance 15.5, pitch 46, in the night grade (dark snow, blue shadows).
- [ ] Silhouette is distinct from the hero and from the other enemies.
- [ ] Colours stay in the cold storm-night palette. No bright pastel paint.
- [ ] Tint in `CreateEnemies()` is white or a light cool tint. No need to hide source colours with a heavy multiply.
- [ ] Health bar sits above the head without overlap (check `EnemyHealthBar` clearance).
- [ ] Idle, move, attack, hit, stun and death clips exist and are wired in the controller.
- [ ] Every ability has a visible tell of at least 0.35 s before it deals damage.
- [ ] Frost slow visual works on the new material.
- [ ] `FullBuild` passes with 0 errors, and the player log has no missing animation or material warnings.

**Files to touch at integration:**

- `Assets/Models/enemies/` - new models and textures.
- `Assets/Animations/Enemies/` and `Assets/Animators/` - new clips and controllers.
- `Assets/Editor/BainoviaSceneBuilder.cs` - `CreateEnemies()`, `CreateEnemy()`, `CreateBoss()`, `CreateAnimatorControllers()`, `CreateLightningWarning()`, `CreateTempestAura()`.
- `Assets/Scripts/EnemyAI.cs`, `BossAI.cs`, `EnemyStatus.cs`, `EnemyHealthBar.cs` - ability hooks and status visuals.
- `Enemy_Bestiary.md` - add Frost Brute and Rune Stalker entries, sync Alpha kit with the coded names.

---

## Appendix A - Existing character art in `02_Art_Assets/Characters` (future expansions)

Three character folders exist outside the Unity project. Only URSIAN is used in the game today (as the hero). The other two are expansion candidates.

| Folder | Character | State | Key files | Triangles | Rig / animations | Expansion use |
|---|---|---|---|---|---|---|
| `URSIAN` | Kaelar / URSIAN werebear (hero) | In game | `end/UNITY CHAR.fbx`, `end/idle.fbx`, `object_0.glb`, `object_0(4).glb`, `object_1.glb`, OBJ sources, PBR textures, `Untitled.blend` (115 MB) | 25k-36k per GLB | Rigged FBX already used by `WerebearAnimator` | Hero; base for Bainovian clan rivals |
| `pheomage` | Pyroclast / Ur-Valen, the Ash Lord (phoenix-kin archmage) | Concept art only (2D) | 3 PNG concept sheets | Target 20,908 (44,237 verts) | None | Fire / ash boss or elite caster (Spikslia or Storm Hold arc) |
| `spiks` | Lion-headed beast warrior (Spikslian champion) | Raw 3D mesh | `7d59a52ee41f66dfed19b64cca1acbd9.glb` (83 MB), 11 reference PNGs | 1,488,048 (1 material, 3 images) | None | Spikslian elite / arena boss |

### A.1 URSIAN - hero and Bainovian variants

- **Now:** `Assets/Models/ursian/UNITY CHAR.fbx` + `idle.fbx` drive the hero. The art folder also holds three game-ready size GLBs (25k-36k tris, no rig) and a 115 MB Blender source.
- **Budget:** about 30k tris target (range 25k-35k), one material, 2K atlas. Do not drop below 20k: the werebear silhouette gets soft at the 15.5 m camera distance. Variants that fight in groups: 18k-22k each.
- **Expansion use:** a rival Bainovian clan champion or "Elder Werebear" enemy can reuse the URSIAN skeleton and all humanoid clips. Change only the armor pieces, scars and emissive rune color (for example crimson runes for a corrupted clan, violet for a rune-bound one). This is the cheapest new enemy in the whole project.
- **Rule:** keep `Untitled.blend` and raw OBJ files out of `bainovia-unity/Assets`. Export only the optimized FBX/GLB into the project.

### A.2 pheomage - Pyroclast / Ur-Valen, the Ash Lord

- **From the concept sheets:** phoenix-kin (demon bound), pyromancer / sovereign. Humanoid form 6 ft 5 in, phoenix form about 9.5 ft with a wingspan. Palette: obsidian black, ash grey, ember orange, molten red, ancient gold, cinder gem. Emissive ember glow on the eyes, chest and hands. Fire and ash runes on the cloth and armor. Target spec on the sheet: 20,908 tris, 44,237 verts, 4K PBR set (base, normal, roughness, metallic, AO, emissive).
- **Status:** 2D only. The 3 PNGs are concept turnarounds and close-ups. There is no mesh, rig or animation.
- **Expansion role:** boss or elite caster for a fire / ash region, or a Spikslia story arc ("The Ash Lord" fire cult). Two forms fit a two-phase fight: humanoid caster, then phoenix form.
- **Palette note:** the warm orange and red will clash with the cold storm-night grade if he appears in Bainovia. Give him a warm ember point light and a strong rim, so he reads as an intentional intruder. Or save him for a warmer desert / volcanic map.
- **Kit idea:** Ash Bolt (ranged), Flame Wall (area denial), Phoenix Dive (charge from the air), Cinder Ring (area burst), Ember Rebirth (once per fight, phoenix form).
- **Animation list (humanoid rig):** Idle (staff float), Walk, Cast, Staff Slam, Phoenix Dive, Wing Burst (phoenix form only), Hit, Stun, Death.
- **To make it game ready:** build the mesh from the concept, retopo to about 21k tris, 2K PBR bake, humanoid rig with root at the feet and forward +Z, add an emissive material for the ember parts, test in the night grade.

### A.3 spiks - lion beast warrior (Spikslian champion)

- **From the reference images:** a muscular brown-gold lion-headed beastman with a braided mane, a crimson and gold war harness, clawed hands and feet, plated bracers and a long kilt. About 2.3-2.5 m tall as a brute-class fighter. The warm bronze, crimson and gold fit Spikslia (the southern desert kingdom).
- **Status:** one raw GLB (83 MB, 1,488,048 triangles, one material with three embedded images, no skeleton, no animations, no LODs) plus 11 reference and render PNGs. The triangle count is about 120 times the budget of a basic enemy. It cannot enter the build as it is.
- **Expansion role:** Spikslian champion / elite or arena boss in Spikslia. For a cameo in the cold night scene, tint the bronze darker and push crimson accents so he does not glow orange.
- **Kit idea:** Maul Swipe, Pounce (leap to the player), Champion's Roar (buff or fear), Sand Stomp (small area hit), Lion's Mane (enrage below 40% HP).
- **Animation list (heavy humanoid rig):** Idle, Walk, Run, Swipe, Pounce, Roar, Hit, Stun, Death, Enrage.
- **Budget:** 16k tris target (range 12k-18k), one material, 2K atlas (albedo, normal, roughness, optional metallic, emission for mane/eyes).
- **To make it game ready:** retopo to 16k tris (range 12k-18k), bake 2K albedo + normal, humanoid rig, remove scaffold parts, test in the night grade.

### A.4 Readiness and next steps

| Asset | Mesh | Rig | Textures | Animations | Effort to first in-game use |
|---|---|---|---|---|---|
| URSIAN variant | Yes | Yes | Yes | Yes (shared) | Low - retint and re-armor |
| spiks | Raw (needs retopo) | No | Embedded (needs bake) | No | Medium |
| pheomage | No (2D only) | No | Concept spec only | No | High - full model + rig + clips |

**Rules for all three:**

- Keep source files (Blender, raw GLB/OBJ) in `02_Art_Assets`. Only optimized FBX/GLB goes under `bainovia-unity/Assets/Models/`.
- Follow the palette and budget rules in section 3 so future enemies match the roster.
- Run `FullBuild` and check the player log after each model lands, as in the section 10 checklist.
