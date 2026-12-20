# Bainovian Warrior - Hunyuan 3D generation input

Goal: build a real model for the Bainovian Warrior (human mercenary, front-liner) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 13, reworked as a skeletal bear warrior (no human form).

## Files here

| File | What it is |
|---|---|
| `bainovian_warrior_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `bainovian_warrior_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `bainovian_warrior_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `bainovian_warrior_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the armour or blade come out soft.
5. Download as **GLB**.
6. Save as `bainovian_warrior_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 12k tris (range 10k-14k), bake 1K albedo + normal + roughness.
- Scale to 2.0 m tall, root at feet, forward +Z, build a humanoid rig (bipedal bear proportions).
- Clips: Idle, Walk, Run, Slash, Guard, Hit, Stun, Death.
- Add to prototype: front-line mercenary, plus health bar, tint and palette fit.

## Notes

- Budget: 12k tris, 1K atlas, one material.
- Palette: dark slate-blue bones, ancient armour plates, glowing pale blue-white eyes, tattered cloth. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 13 (Option A, Bainovian Warrior), reworked as a skeletal bear.
