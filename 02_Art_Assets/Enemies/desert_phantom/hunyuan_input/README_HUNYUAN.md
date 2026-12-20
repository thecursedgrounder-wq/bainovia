# Desert Phantom - Hunyuan 3D generation input

Goal: build a real model for the Desert Phantom (sand wraith, roamer) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 11, reworked as a skeletal jackal wraith (no human form).

## Files here

| File | What it is |
|---|---|
| `desert_phantom_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `desert_phantom_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `desert_phantom_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `desert_phantom_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the cloth or skull come out soft.
5. Download as **GLB**.
6. Save as `desert_phantom_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 9k tris (range 7k-11k), bake 1K albedo + normal + roughness.
- Scale to 2.0 m tall at the shoulder, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Sandstorm, Sand Form, Hit, Stun, Death.
- Add to prototype: roamer, sand form dissolve, plus health bar, tint and palette fit.

## Notes

- Budget: 9k tris, 1K atlas, one material.
- Palette: dark slate-blue bones, tattered sand-coloured cloth, pale sand-gold glow, faint violet chest rune. No bright warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 11 (Option A, Sand-Veil Phantom), reworked as a skeletal jackal.
