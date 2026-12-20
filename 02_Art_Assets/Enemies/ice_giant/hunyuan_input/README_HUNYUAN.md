# Ice Giant - Hunyuan 3D generation input

Goal: build a real model for the Ice Giant (frost giant, boss-tier brute) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 9.

## Files here

| File | What it is |
|---|---|
| `ice_giant_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `ice_giant_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `ice_giant_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `ice_giant_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the helm or ice shoulder come out soft.
5. Download as **GLB**.
6. Save as `ice_giant_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 24k tris (range 20k-28k), bake 2K albedo + normal + roughness.
- Scale to 4.8 m tall, root at feet, forward +Z, build a humanoid rig (giant proportions).
- Clips: Idle, Walk, Run, Slam, Frost Slam, Charge, Roar, Hit, Stun, Death.
- Add to prototype: frost giant attacks, plus health bar, tint and palette fit.

## Notes

- Budget: 24k tris, 2K atlas, one material.
- Palette: dark slate-blue leather and iron, pitted cold iron, white rime, pale cyan frost cracks. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 9 (Option A, Glacier-Armoured Ice Giant).
