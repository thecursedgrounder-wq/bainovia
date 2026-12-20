# Alpha Loup-Tonnerre - Hunyuan 3D generation input

Goal: build a real model for the Alpha Loup-Tonnerre boss (Alpha Storm Wolf) from the Option A concept in `ENEMY_CONCEPT_PROMPTS.md` section 4.

## Files here

| File | What it is |
|---|---|
| `alpha_wolf_front.png` | Clean front view (split from storm reference). **Use this one.** |
| `alpha_wolf_side.png` | Clean side profile (split from storm reference). Extra view if Hunyuan asks. |
| `alpha_wolf_front_side_storm.png` | Combined front+side reference (storm style). |

## Steps on the Tencent Hunyuan 3D site

1. Open the Hunyuan 3D page and log in.
2. Pick **Image to 3D** (single image). Upload `alpha_wolf_front.png`. Do not add a text prompt.
3. Settings: newest model; Texture on (PBR if offered); Low-poly/retopo on if available; Auto-rig off.
4. Generate. Run again if the spike ridge or bracers come out soft.
5. Download as **GLB**.
6. Save as `alpha_wolf_hunyuan.glb` in this folder.

## Follow-up

- Retopo to 28k tris (range 24k-32k), bake 2K albedo + normal + roughness.
- Scale to 2.2 m at the shoulder, 3.7 m long, root at feet, forward +Z, build a quadruped rig.
- Clips: Idle, Walk, Run, Swipe, Pounce, Roar, Hit, Stun, Death, Enrage.
- Add to prototype: storm crystal spikes, rune bracers, lightning attacks, phase-3 rage, plus health bar, tint and palette fit.

## Notes

- Budget: 28k tris, 2K atlas, one material.
- Palette: near-black blue-grey coat, silver-frost mane, storm crystal spikes, electric blue-violet glow, hot white-violet in rage. No warm colours.
- Source reference: `ENEMY_CONCEPT_PROMPTS.md` section 4 (Option A, Spine-Spike Storm Alpha).
