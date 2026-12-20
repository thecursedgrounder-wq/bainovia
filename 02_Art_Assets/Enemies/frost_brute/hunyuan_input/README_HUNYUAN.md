# Frost Brute - Hunyuan 3D generation input

Goal: build a real model for the Frost Brute (armoured front-liner) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 2, reworked as a frost minotaur: bull head with horns, hooves, three thick fingers, no weapon.

## Files here

| File | What it is |
|---|---|
| `frost_brute_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `frost_brute_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `frost_brute_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `frost_brute_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the horns or hooves come out soft.
5. Download as **GLB**.
6. Save as `frost_brute_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 18k tris (range 16k-20k), bake 2K albedo + normal + roughness.
- Scale to 2.5 m tall, root at feet, forward +Z, build a humanoid rig (minotaur proportions, three fingers, hooves).
- Clips: Idle, Walk, Run, Charge, Slam, Roar, Hit, Stun, Death, Enrage.
- Add to prototype: ice slam, frost charge, plus health bar, tint and palette fit.

## Notes

- Budget: 18k tris, 2K atlas, one material.
- Palette: dark slate-blue leather and iron, pitted cold iron, white rime, pale cyan frost cracks, faint violet chest rune. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 2 (Option A, Glacier-Arm Maul Brute), reworked as minotaur with no hammer.
