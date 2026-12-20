# Snow Wraith - Hunyuan 3D generation input

Goal: build a real model for the Snow Wraith (frost wraith, ambush spirit) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 10, reworked as a skeletal stag wraith (no human form).

## Files here

| File | What it is |
|---|---|
| `snow_wraith_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `snow_wraith_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `snow_wraith_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `snow_wraith_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the antlers or cloth come out soft.
5. Download as **GLB**.
6. Save as `snow_wraith_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 11k tris (range 9k-13k), bake 1K albedo + normal + roughness.
- Scale to 2.1 m tall at the shoulder, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Blizzard, Ice Spikes, Hit, Stun, Death.
- Add to prototype: ambush spirit, blizzard, plus health bar, tint and palette fit.

## Notes

- Budget: 11k tris, 1K atlas, one material.
- Palette: pale blue-white bones, tattered white rime cloth, frost crystals, glowing pale blue-white eyes. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 10 (Option A, Blizzard Wraith), reworked as a skeletal stag.
