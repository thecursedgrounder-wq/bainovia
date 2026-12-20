# Spikslian Soldier - Hunyuan 3D generation input

Goal: build a real model for the Spikslian Soldier from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md`, reworked as an animal skeleton (no human form).

## Files here

| File | What it is |
|---|---|
| `spikslian_soldier_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `spikslian_soldier_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `spikslian_soldier_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `spikslian_soldier_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the result is soft.
5. Download as **GLB**.
6. Save as `spikslian_soldier_hunyuan.glb` in this folder.

## Follow-up

- Retopo to mid budget (range 9k-13k), bake 1K albedo + normal + roughness.
- Scale to enemy size, root at feet, forward +Z, build a rig (animal proportions).
- Clips: Idle, Walk, Run, Attack, Hit, Stun, Death.
- Add to prototype: soldier enemy, plus health bar, tint and palette fit.

## Notes

- Palette: dark slate-blue bones, soldier gear, cool tones. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` (Spikslian Soldier), reworked as an animal skeleton.
