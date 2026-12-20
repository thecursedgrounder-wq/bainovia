# Thunder Wolf - Hunyuan 3D generation input

Goal: build the first real enemy model (Thunder Wolf, pack hunter, spawns x2) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 1.

## Files here

| File | What it is |
|---|---|
| `thunder_wolf_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `thunder_wolf_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `thunder_wolf_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page (Tencent Hunyuan 3D web experience / Tencent Cloud 3D studio) and log in.
2. Pick **Image to 3D** (single image). Upload `thunder_wolf_front.png`. Do not add a text prompt; the picture carries all the detail.
3. Settings that fit this task:
   - Model: newest available (3.0 / 3.1 / 3.5 or later).
   - Texture: **on** (PBR if offered).
   - Low-poly / retopology option: **on** if it exists. Otherwise leave default; I will retopologise.
   - Auto-rig / animation: **off**. The project rigs enemies in a fixed layout.
   - No background removal needed. The background is already clean.
4. Generate. If the first result is soft or misses the collar, run it again; a second try is often better.
5. Download the result as **GLB** (with textures embedded, or as a zip with the texture PNG).
6. Save it here as:
   `02_Art_Assets/Characters/thunder_wolf/hunyuan_input/thunder_wolf_hunyuan.glb`
   If the download is a zip or separate .obj + .mtl + .png files, put all of them in this same folder.
7. Tell me the file is in place.

## What I do next (do not do these by hand)

1. Inspect the new mesh (triangles, bounds, UVs, textures).
2. Retopologise to 8k triangles (range 6k-10k) and bake a 1K albedo + normal + roughness set.
3. Scale to 1.1 m at the shoulder, 2.0 m long, root at the feet, forward +Z, build a quadruped rig with skin weights.
4. Wire clips per `Enemy_Rework.md` section A.3: Idle, Walk, Run, Bite, Pounce, Howl, Hit, Stun, Death, Enrage.
5. Add the enemy to the prototype: Lightning Bite, pack behaviour, plus the health bar, tint and palette fit.
6. Run `FullBuild` and check the game log and screenshots.

## Notes

- Target size in game: 1.1 m at the shoulder, 2.0 m long (pack hunter, spawns x2).
- Budget: 8k tris, 1K atlas, one material.
- Palette: dark slate-blue coat, pale frost-grey throat and belly, frost crystals pale cyan, rune glow storm electric blue. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 1 (Option A, Frost-Runed Winter Wolf).
