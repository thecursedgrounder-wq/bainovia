# Tomb Guardian - Hunyuan 3D generation input

Goal: build a real model for the Tomb Guardian (sand wraith, tomb protector) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 12, reworked as a skeletal hyena (no human form).

## Files here

| File | What it is |
|---|---|
| `tomb_guardian_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `tomb_guardian_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `tomb_guardian_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `tomb_guardian_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the bandages or blade come out soft.
5. Download as **GLB**.
6. Save as `tomb_guardian_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 13k tris (range 11k-15k), bake 1K albedo + normal + roughness.
- Scale to 2.3 m tall at the shoulder, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Slash, Guard, Curse, Hit, Stun, Death.
- Add to prototype: tomb protector, curse, plus health bar, tint and palette fit.

## Notes

- Budget: 13k tris, 1K atlas, one material.
- Palette: dark slate-blue bones, ancient bandages, glowing sand-gold chest rune and eyes, curved blade. No bright warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 12 (Option A, Bandaged Tomb Guardian), reworked as a skeletal hyena.
