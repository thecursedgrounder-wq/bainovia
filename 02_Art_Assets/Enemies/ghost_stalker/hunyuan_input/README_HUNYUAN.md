# Ghost Stalker - Hunyuan 3D generation input

Goal: build a real model for the Ghost Stalker (corrupted spirit beast, stealth ambush) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 6.

## Files here

| File | What it is |
|---|---|
| `ghost_stalker_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `ghost_stalker_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `ghost_stalker_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `ghost_stalker_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the veil or tail come out soft.
5. Download as **GLB**.
6. Save as `ghost_stalker_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 9k tris (range 7k-11k), bake 1K albedo + normal + roughness.
- Scale to 0.9 m at the shoulder, 1.8 m long, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Bite, Pounce, Phase Shift, Summon, Hit, Stun, Death.
- Add to prototype: stealth ambush, phase shift, summons, plus health bar, tint and palette fit.

## Notes

- Budget: 9k tris, 1K atlas, one material.
- Palette: dark slate-blue body fading to pale spirit blue-white, translucent veil, glowing pale blue-white eyes, faint violet forehead rune. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 6 (Option A, Veil-Wrapped Ghost Stalker).
