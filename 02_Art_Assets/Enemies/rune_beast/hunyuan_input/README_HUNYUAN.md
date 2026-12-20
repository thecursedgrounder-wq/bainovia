# Rune Beast - Hunyuan 3D generation input

Goal: build a real model for the Rune Beast (rune-mutated creature, aggressive brawler) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 7, reworked as a rune-mutated boar (no dog/wolf).

## Files here

| File | What it is |
|---|---|
| `rune_beast_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `rune_beast_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `rune_beast_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `rune_beast_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the tusks or shoulder crystal come out soft.
5. Download as **GLB**.
6. Save as `rune_beast_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 24k tris (range 20k-28k), bake 2K albedo + normal + roughness.
- Scale to 1.2 m at the shoulder, 2.2 m long, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Charge, Bite, Roar, Hit, Stun, Death.
- Add to prototype: rune charge, shoulder crystal, plus health bar, tint and palette fit.

## Notes

- Boss-tier enemy. Budget: 24k tris, 2K atlas, one material.
- Palette: dark slate-blue hide, pale frost-grey underbelly, glowing violet rune scars and crystal. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 7 (Option A, Rune-Scarred Beast), reworked as a boar.
