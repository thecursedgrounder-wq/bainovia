# Spiks Lion-Warrior - Hunyuan 3D generation input

Goal: rebuild the Spikslian lion-warrior with Tencent Hunyuan 3D instead of retopologising the old raw GLB.

## Files here

| File | What it is |
|---|---|
| `spiks_front_1024.png` | Clean front view, full body, A-pose, plain near-white background, centered, 1024 x 1024. **Use this one.** |
| `spiks_back_1024.png` | Back view, same format. The source picture has no head on the back view, so use it only as an extra view if the tool asks for one, and expect a weak result. Front only is safer. |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page (Tencent Hunyuan 3D web experience / Tencent Cloud 3D studio) and log in.
2. Pick **Image to 3D** (single image). Upload `spiks_front_1024.png`. Do not add a text prompt; the picture carries all the detail.
3. Settings that fit this task:
   - Model: newest available (3.0 / 3.1 / 3.5 or later).
   - Texture: **on** (PBR if offered).
   - Low-poly / retopology option: **on** if it exists. Otherwise leave default; I will retopologise.
   - Auto-rig / animation: **off**. The project rigs enemies in a fixed humanoid layout.
   - No background removal needed. The background is already clean.
4. Generate. If the first result is soft or misses the harness, run it again; a second try is often better.
5. Download the result as **GLB** (with textures embedded, or as a zip with the texture PNG).
6. Save it here as:
   `02_Art_Assets/Characters/spiks/hunyuan_input/spiks_lion_hunyuan.glb`
   If the download is a zip or separate .obj + .mtl + .png files, put all of them in this same folder.
7. Tell me the file is in place.

## What I do next (do not do these by hand)

1. Inspect the new mesh (triangles, bounds, UVs, textures).
2. Retopologise to 12k-18k triangles and bake a 2K albedo + normal + roughness set.
3. Scale to about 2.4 m tall, root at the feet, forward +Z, build a humanoid rig with skin weights.
4. Wire clips per `Enemy_Rework.md` section A.3: Idle, Walk, Run, Swipe, Pounce, Roar, Hit, Stun, Death, Enrage.
5. Add the kit to the prototype: Maul Swipe, Pounce, Champion's Roar, Sand Stomp, Lion's Mane (enrage under 40% HP), plus the health bar, tint and palette fit.
6. Run `FullBuild` and check the game log and screenshots.

## Notes

- Target size in game: 2.4 m tall (brute class).
- Keep the bronze and crimson tones but push them slightly darker so he fits the cold night scene.
- Source reference and old raw GLB stay where they are: `../` (do not delete).

## Completed (2026-12-20)

- Input GLB used: `../912572f487a0f77acc9f00edaec37505.glb` (1,489,154 tris, 3 x 4K, no rig).
- Retopo'd to 16,000 tris, baked 2K maps, rigged with 26 bones, 10 clips, exported to `bainovia-unity/Assets/Models/enemies/spiks_lion.fbx`.
- Status: integrated into the prototype scene via `BainoviaSceneBuilder.FullBuild` (Spiks Champion spawn).
