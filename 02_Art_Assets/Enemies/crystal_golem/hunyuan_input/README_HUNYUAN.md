# Crystal Golem - Hunyuan 3D generation input

Goal: build a real model for the Crystal Golem (rune-mutated creature, tank) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 8.

## Files here

| File | What it is |
|---|---|
| `crystal_golem_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `crystal_golem_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `crystal_golem_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `crystal_golem_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the crystals or runes come out soft.
5. Download as **GLB**.
6. Save as `crystal_golem_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 16k tris (range 14k-18k), bake 2K albedo + normal + roughness.
- Scale to 3.2 m tall, root at feet, forward +Z, build a humanoid rig (golem proportions).
- Clips: Idle, Walk, Run, Slam, Crystal Spikes, Shield, Hit, Stun, Death.
- Add to prototype: tank behaviour, crystal weak points, plus health bar, tint and palette fit.

## Notes

- Budget: 16k tris, 2K atlas, one material.
- Palette: dark slate-blue stone, pale cyan crystals, violet rune glow between crystals. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 8 (Option A, Rune-Crystal Golem).
