# Desert King - Hunyuan 3D generation input

Goal: build a real model for the Desert King (boss, sand wraith lord) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md`, reworked as an animal skeleton (no human form).

## Files here

| File | What it is |
|---|---|
| `desert_king_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `desert_king_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `desert_king_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `desert_king_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the result is soft.
5. Download as **GLB**.
6. Save as `desert_king_hunyuan.glb` in this folder.

## Follow-up

- Retopo to boss budget (range 20k-30k), bake 2K albedo + normal + roughness.
- Scale to boss size, root at feet, forward +Z, build a rig (animal proportions).
- Clips: Idle, Walk, Run, Attack, Cast, Hit, Stun, Death, Phase.
- Add to prototype: boss fight, plus health bar, tint and palette fit.

## Notes

- Palette: dark slate-blue bones, sand tones, glowing runes. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` (Desert King), reworked as an animal skeleton.
