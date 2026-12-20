# Spirit Bear - Hunyuan 3D generation input

Goal: build a real model for the Spirit Bear (corrupted spirit beast, heavy bruiser) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 5.

## Files here

| File | What it is |
|---|---|
| `spirit_bear_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `spirit_bear_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `spirit_bear_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `spirit_bear_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the rune collar or spirit cracks come out soft.
5. Download as **GLB**.
6. Save as `spirit_bear_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 14k tris (range 12k-16k), bake 2K albedo + normal + roughness.
- Scale to 1.6 m at the shoulder, 2.8 m long, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Swipe, Slam, Roar, Hit, Stun, Death, Enrage.
- Add to prototype: heavy bruiser attacks, plus health bar, tint and palette fit.

## Notes

- Budget: 14k tris, 2K atlas, one material.
- Palette: dark slate-blue coat, silver-tipped guard hairs, pale frost-grey muzzle and chest, cyan spirit cracks, cyan/milky eyes. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 5 (Option A, Spirit-Riven Brown Bear).
