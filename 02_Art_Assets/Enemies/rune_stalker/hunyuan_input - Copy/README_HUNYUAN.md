# Rune Stalker - Hunyuan 3D generation input

Goal: build a real model for the Rune Stalker (rune-mutated creature) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 3, reworked as a skeletal animal (no human form).

## Files here

| File | What it is |
|---|---|
| `rune_stalker_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `rune_stalker_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `rune_stalker_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `rune_stalker_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the dagger or hood come out soft.
5. Download as **GLB**.
6. Save as `rune_stalker_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 10k tris (range 8k-12k), bake 1K albedo + normal + roughness.
- Scale to 2.0 m tall (hunched so head sits at 1.7 m), root at feet, forward +Z, build a humanoid rig.
- Clips: Idle, Walk, Run, Slash, Cast, Shadow Step, Hit, Stun, Death, Enrage.
- Add to prototype: rune dagger slash, rune bolt cast, shadow step, plus health bar, tint and palette fit.

## Notes

- Budget: 10k tris, 1K atlas, one material.
- Palette: tar-black ragged cloth, ash-grey dried skin and bone, corrupted violet rune glow. No blue glow (hero owns electric blue). No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 3 (Option A, Hollow Rune Assassin).
