# Bainovia 3D Placeholders

Comprehensive list of every placeholder 3D object in the playable prototype.
Source of truth for the scene is `bainovia-unity/Assets/Editor/BainoviaSceneBuilder.cs`
(`FullBuild`). Entries are grouped by kind. "Fallback" entries only appear when
the real model file is missing; "primitive geometry" entries are always built
from Unity primitives; "sample models" are third-party placeholder assets.

## 1. Fallback primitives (model file missing)

These are created inside the `if (model == null)` branch of each builder.
They only show up when `AttachModel` cannot load the GLB/FBX.

| Object | Primitive | Size | Color | Parent builder | Trigger |
|---|---|---|---|---|---|
| HumanModel (hero human form) | Capsule | 0.65 x 0.9 x 0.65 | blue (0.25,0.4,0.75) tinted to 0.6,0.64,0.8 | CreatePlayer ~1565 | `kaykit/knight.glb` missing |
| Werebear Model (hero bear form) | Capsule | 1.1 x 0.95 x 1.1 | brown (0.45,0.28,0.16) | CreatePlayer ~1590 | `ursian/UNITY CHAR.fbx` missing |
| Enemy Model (any enemy) | Capsule | 1 x modelHeight/2 x 1 | enemy tint color | CreateEnemy ~2211 | enemy modelFile missing |
| Boss Model (Alpha Loup-Tonnerre) | Capsule | 1.8 x 1.2 x 1.8 | grey (0.55,0.5,0.6) | CreateBoss ~2265 | `kenney/wolf.glb` missing |
| NPC Model (Rune Scholar) | Capsule | 0.8 x 0.9 x 0.8 | green (0.2,0.55,0.35) | CreateNPC ~2440 | `kaykit/mage.glb` missing |
| Pickup Model (any pickup/fragment) | Sphere | targetSize cube | gold (1,0.8,0.2) | CreatePickup ~2499 | pickup modelFile missing |

## 2. Primitive geometry (always built from Unity primitives)

These are intentional scene objects, not fallbacks. They stand in for real art.

### Ground and floor
| Object | Type | Notes | Builder |
|---|---|---|---|
| Ground | Terrain | flat 140 m snow terrain, snow TerrainLayer | CreateGround ~640 |

### Paths
| Object | Type | Notes | Builder |
|---|---|---|---|
| TrailCamp0..13 | Quad decal | 14 flat packed-snow decals, camp to shrine | BuildSnowPath ~685 |
| TrailShrine0..6 | Quad decal | 7 flat packed-snow decals, shrine approach | BuildSnowPath ~685 |

### Sanctuary (Spirit Sanctuary, -3.5,0,7)
| Object | Type | Notes | Builder |
|---|---|---|---|
| Altar | `kaykit/pillar.glb` (fallback Cylinder) | target 1.1 m | CreateSanctuary ~2377 |
| Brazier | `decor/campfire_stones.glb` (fallback Sphere) | target 0.9 m | CreateSanctuary ~2386 |
| FlameGlow (Flame child) | Sprite quad glow | 0.5 x 0.5, orange, hidden until lit | CreateSanctuary ~2399 |

### Boss (Alpha Loup-Tonnerre, 30,0,-26)
| Object | Type | Notes | Builder |
|---|---|---|---|
| StormGlow | Quad | 8.2 x 8.2 rune ring under boss | CreateBoss ~2316 |
| AuraRing (TempestAura child) | Quad | 7.5 x 7.5, hidden until phase | CreateTempestAura ~2338 |
| LightningWarning (template) | Quad disc (root + disc) | rune disc, hidden, cloned by BossAI | CreateLightningWarning ~2356 |

### Hero effects
| Object | Primitive | Notes | Builder |
|---|---|---|---|
| StormAuraRing (hero aura) | Sprite quad | 5.2 x 5.2 rune ring under player | CreateHeroAura ~1281 |
| HeroRuneLight | (light only) | point light, no mesh | CreateHeroAura |

### Boss VFX (runtime, BossAI.cs)
| Object | Primitive | Notes |
|---|---|---|
| Phase transition burst | Sphere | scaled up and faded by RuneBurstFX |
| Death burst | Sphere | destroyed with boss |

### Rune magic (runtime, RuneMagicSystem.cs)
| Object | Primitive | Notes |
|---|---|---|
| RuneBurst | Sphere | spawned per cast, scaled/faded |

### Other primitive effects
| Object | Primitive | Notes | Builder |
|---|---|---|---|
| Ground mist / aurora / snowfall / campfire flames / embers | Particle systems | not solid 3D placeholders | CreateAtmosphere, CreateCampfireVfx, CreateGroundMist |

## 3. Sample / placeholder models (third-party, not final art)

These are the "placeholder" assets named in `Enemy_Rework.md` and `Bainovia_Enemy_Codex.md`.
They are real imported models but do not match the Bainovia art style.

### Characters
| File | Used for | Status |
|---|---|---|
| `ursian/UNITY CHAR.fbx` | in-game hero (werebear form) | 50k tris, 4K diffuse/normal; retopo 30k + 2K bake done in temp, not yet in Unity |
| `kaykit/knight.glb` | hero human form (HumanModel) | placeholder |
| `kaykit/mage.glb` | Rune Scholar NPC | placeholder |

### Enemies
| File | Used for | Status |
|---|---|---|
| `kaykit/barbarian.glb` | Frost Brute (1 enemy) | placeholder; target 18k tris, 2K |
| `kenney/wolf.glb` | Thunder Wolf (2 enemies) + Alpha Loup-Tonnerre boss | placeholder; reads as plush toy / big puppy |
| `kaykit/skeleton_rogue.glb` | Rune Stalker (1 enemy) | placeholder; too bright purple |

### Environment (decor)
| File | Used for |
|---|---|
| `decor/campfire_stones.glb`, `tent.glb`, `log_stack.glb`, `barrel.glb`, `torch_lit.glb` | rest camp props |
| `decor/shrine.glb`, `shrine_candles.glb`, `statue_obelisk.glb`, `arch_gothic.glb` | shrine area |
| `decor/column_broken.glb`, `statue_column_damaged.glb`, `pillar.glb` (kaykit) | ruined columns |
| `decor/rock_large_c.glb`, `rock_small_b.glb` | rocks + crag skyline |
| `decor/tree_pine_round_a.glb`, `tree_default_dark.glb`, `tree_blocks.glb` | treeline |
| `decor/grass.glb`, `flower_yellow_a.glb`, `flower_purple_a.glb` | scatter |
| `local/well.gltf`, `local/medieval_houses.gltf` | well + distant villages |

### Pickups / items
| File | Used for |
|---|---|
| `kaykit/coin.glb` | Ancient Token pickup |
| `quaternius/crystal_small.glb` | Rune Fragment pickups |

### Spirit companion
| File | Used for |
|---|---|
| `kenney/wolf.glb` (scaled 0.9) | wolf spirit companion (WireStarterSpirit) |

## 4. Missing characters (concept only, no asset or spawn)

| Character | Status |
|---|---|
| Spiks (lion champion boss) | Concept + Hunyuan GLB + retopo 16k + 2K bake in temp; no rig, no FBX in Unity, no controller, no spawn in builder. `SPIKS_CHATGPT_PROMPT.md` calls him a placeholder boss-tier enemy but nothing exists in `Assets`. |
| URSIAN hero (retopo'd version) | 30k retopo + 2K bake in temp; not imported into Unity; in-game hero still uses original 50k mesh. |

## 5. Notes

- `AttachModel` logs a warning and returns null when a model is missing; the
  fallback primitive is then created. So any fallback primitive appearing in a
  built scene means that model file was absent at build time.
- Ground, trails, sanctuary props, boss glow and aura rings are deliberate
  primitive geometry, not fallbacks. They are candidates for real art if a
  higher fidelity pass is wanted.
- Runtime VFX spheres (BossAI bursts, RuneBurst) are gameplay effects, not
  environment placeholders.
- This list is for planning art replacement. It does not change any code.
## 6. Collectable and environment concept boards

Concept boards are stored under `02_Art_Assets/Collectables/` and `02_Art_Assets/Environment/`.

- `Bainovia_Collectables_Concepts.png` covers the Ancient Token, rune and frost fragments, spirit essence, pelt trophy, and spirit bone.
- `Bainovia_Environment_Concepts.png` covers the sanctuary altar, brazier, ruined arch, rune obelisk, camp tent, and shrine well.
- These are design references. The current prototype still uses the pickup, decor, and primitive objects listed above.
