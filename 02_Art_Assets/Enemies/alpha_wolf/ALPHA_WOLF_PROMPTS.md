# Alpha Loup-Tonnerre - guided image prompts (for Luna)

Goal: build the concept art for the boss **Alpha Loup-Tonnerre** (Option A, *Spine-Spike Storm Alpha*) and a clean single-view image for Hunyuan 3D.
Based on `ENEMY_CONCEPT_PROMPTS.md` section 4 and `Enemy_Rework.md` section 7. Target in game: 28k tris (range 20k-30k), one material, 2K atlas, 2.2 m at the shoulder, 3.7 m long.

## How to use (in order)

1. Run **Step 1** first (turnaround sheet). Save as `Alpha_Loup_Tonnerre_Turnaround.png` in this folder. If a view is wrong or the wolf looks like a puppy or a different breed, regenerate Step 1 until it is right - every later step uses it as the reference.
2. Run **Step 2** with the Step 1 image attached as the character reference. Save as `Alpha_Loup_Tonnerre_Closeups_Details.png`.
3. Run **Step 3** with the Step 1 image attached. Save as `Alpha_Loup_Tonnerre_Action_Poses.png`.
4. Run **Step 4** with the Step 1 image attached. Save into `hunyuan_input/alpha_wolf_side_1024.png` (1024 x 1024, near-white background). This is the only image Hunyuan 3D needs.
5. Tell me the files are in place. I will inspect them, cut the 1024 input if the size is off, and prepare the Hunyuan 3D settings.

Notes for every step:
- Do **not** let the generator write text, labels, captions or borders on the image. If it does, regenerate or crop them out.
- Keep the light neutral studio grey/white. The scene atmosphere is cold storm night, but the reference sheet itself should not be tinted dark blue or orange.
- Preferred aspect ratios: Step 1 = 3:2 (or 16:9), Step 2 = 16:9, Step 3 = 16:9, Step 4 = 1:1. Use the highest resolution available; 1024 x 1024 is enough for Step 4.

---

## Step 1 - Turnaround sheet (do this one first)

Copy everything in the block:

```
Create a complete, consistent character reference sheet (turnaround), page 1 of a set, for the dark-fantasy action RPG Bainovia.

Style: Stylized Realism - realistic wolf anatomy with exaggerated heroic forms, painterly hand-painted textures, weathered detail, old scars, strong instantly readable silhouette, cinematic colour grading. Neutral, even, soft studio lighting on a plain light-grey studio background with a soft contact shadow under the paws.

Character: "Alpha Loup-Tonnerre", the Alpha Storm Wolf, pack leader of the frozen peaks and first boss. A huge alpha wolf, 2.2 metres at the shoulder and 3.7 metres long, with an oversized deep chest, a thick neck and heavy shoulders, long powerful front legs, big paws, and a massive head with a broad jaw and long fangs. Ears swept back. Near-black blue-grey coat (#2A3242) with a darker back. A thick silver-frost mane around the neck and shoulders runs back into a ridge of storm crystal spikes along the spine. Metal rune bracers on both front legs. Glowing rune plates are set into the shoulder and the spine. Scarred muzzle, old battle wounds on the flank, frost crystals on the shoulders. Eyes glow storm electric blue-violet (#3FA9FF). A long thick tail ends in a lightning-shaped tuft of pale fur. He must look about twice the mass of an ordinary pack wolf - a clearly separate, higher-tier boss creature, imposing and feral, never cute, never a plush toy, never a husky or domestic dog.

Layout: six full-body views of the SAME wolf, same design, same proportions, same markings, same size, standing on one shared ground line, with clear space between them.
Top row, left to right: (1) full left side profile standing in a low prowl, head slightly low; (2) full front view standing, facing the viewer; (3) full back view showing the spine spike ridge, rune plates and tail.
Bottom row, left to right: (4) three-quarter front-left view; (5) three-quarter front-right view; (6) three-quarter back-left view.

Cold storm-night palette on the creature only: near-black blue-grey, silver-frost mane, pale cyan frost crystals, storm electric blue-violet glow. No warm colours, no fire, no armour beyond the rune bracers and rune plates, no saddle, no rider, no leash, no background scenery. No text, no labels, no border, no watermark.
```

Tip: if the six views are cramped or the wolf shrinks, ask for only the **top row (side, front, back)** at 3:2 and generate the 3/4 views as a second sheet using the result as reference.

Optional direction swap (only if you prefer a different design; add this line at the top of the Step 1 prompt and use the same wolf in all later steps):
- Option B - Thunder-Maned Storm God Wolf: huge cloud-like frosted mane, two lightning-shaped crystal "antlers" on the brow, forked lightning tail, shoulder crystal growths instead of bracers.
- Option C - Rune-Bound Pack Titan: massive storm rune plates of dark iron on shoulder and spine with glowing blue rune lines, glowing core rune in the chest showing between the fur, broken chains around the collar.

---

## Step 2 - Head close-ups and detail panels

Attach `Alpha_Loup_Tonnerre_Turnaround.png` as the character reference. Copy:

```
Using the attached reference sheet as the exact character, keep the same wolf identical in every way: near-black blue-grey coat, thick silver-frost mane, storm crystal spike ridge along the spine, metal rune bracers on the front legs, glowing shoulder and spine rune plates, electric blue-violet eyes, scarred muzzle, flank scars, lightning-shaped pale tail tuft. Stylized Realism, painterly hand-painted texture, soft even studio light, plain light-grey studio background.

Create a connected reference sheet for this boss with the following panels, arranged in a neat grid with clear spacing:

Row 1 - head and shoulders close-ups, three identical heads:
1. Calm low growl: lips slightly curled, brows lowered, eyes glowing steady electric blue-violet.
2. Full roar: jaw wide open showing long fangs, ears flat, mane bristling, slight frost mist on the breath.
3. Phase 3 enraged: eyes blazing hot white-violet, the silver mane flaring like storm-lit fur with small electric arcs, glowing rune lines brighter.

Row 2 - detail panels:
4. Front paw close-up wearing the metal rune bracer, big claws gripping snow.
5. Spine storm crystal spikes and glowing rune plates, three-quarter back view of the shoulder area.
6. Tail tip: lightning-shaped tuft of pale fur with a faint blue-violet spark at the end.
7. Flank detail: old battle scars and patchy frost on the near-black hide.

No text, no labels, no border, no watermark, no background scenery.
```

Save as `Alpha_Loup_Tonnerre_Closeups_Details.png`.

---

## Step 3 - Action poses and in-game camera check

Attach `Alpha_Loup_Tonnerre_Turnaround.png` as the character reference. Copy:

```
Using the attached reference sheet as the exact character, keep the same wolf identical in every way: near-black blue-grey coat, thick silver-frost mane, storm crystal spike ridge along the spine, metal rune bracers on the front legs, glowing shoulder and spine rune plates, electric blue-violet eyes, scarred muzzle, flank scars, lightning-shaped pale tail tuft. Stylized Realism, painterly hand-painted texture, dramatic cold night lighting.

Create an action and in-game readability sheet with five panels:

1. In-game camera view: the full wolf at rest in a low prowl on dark snow, seen from a 45-degree high action-RPG follow camera at mid distance, low blue moon light and a distant warm campfire glow at the edge of the frame. The whole body must stay readable at small size.
2. Claw swipe: front body twisted, one huge forepaw sweeping sideways at full extension, mane flaring.
3. Reared-up roar: front legs off the ground, head thrown back, chest out, jaws wide, shock ring of frost and dust bursting from the paws.
4. Thunder charge: crouched low, head down and forward, shoulders bunched, about to spring, a thin blue lightning streak along the spine.
5. Phase 3 enraged stance: legs braced, head low, eyes blazing white-violet, mane and spine spikes flaring with electric arcs, small lightning bolts crackling around the paws.
6. Collapsed on his side after death, eyes dark, mane dull.

No text, no labels, no border, no watermark. Keep the design identical to the reference in every panel.
```

Save as `Alpha_Loup_Tonnerre_Action_Poses.png`.

---

## Step 4 - Clean single view for Hunyuan 3D (input image)

Attach `Alpha_Loup_Tonnerre_Turnaround.png` as the character reference. Copy:

```
Using the attached reference sheet as the exact character, create ONE clean full-body image of this wolf for 3D generation. Full left side profile, standing in a natural neutral prowl on flat ground, head held level looking straight ahead (not turned to the viewer), all four legs fully visible and separated, tail extended behind, entire body from nose to tail tip and ears to paws fully inside the frame with a small margin. Near-black blue-grey coat, thick silver-frost mane, storm crystal spike ridge along the spine, metal rune bracer on the visible front leg, glowing shoulder and spine rune plates, glowing electric blue-violet eye, lightning-shaped pale tail tuft. Stylized Realism, clean readable shapes, soft even neutral studio lighting, plain near-white (#F5F5F5) seamless background, very faint soft shadow under the paws only. Square 1024 x 1024 composition, the wolf centered and filling about 85% of the frame width. No text, no labels, no watermark, no scenery, no other views, no cropping of ears, tail or paws.
```

Save as `hunyuan_input/alpha_wolf_side_1024.png` at 1024 x 1024. (If the generator only gives another size, save it as-is and I will crop/downscale it.)

Why side profile: Hunyuan 3D works best on quadrupeds from a clean full side view or a clean 3/4 front view. Side view shows the long body, spine spikes, legs and tail in one read.

---

## Negative prompt (use if the tool has a field)

```
text, labels, captions, letters, watermark, logo, border, frame, multiple animals, two heads, extra legs, extra tails, deformed paws, cropped ears, cropped tail, cut-off paws, human rider, saddle, harness on head, armor covering head, wings, horns like a dragon, cute, plush toy, cartoon, chibi, husky, domestic dog, glowing red eyes, fire, warm orange fur, bright saturated colours, background scenery, forest, buildings, snowstorm whiteout, motion blur, low detail
```

## Check before you tell me the files are ready

- [ ] Wolf reads as a huge boss wolf (~2.2 m shoulder), not a scaled-up pet. Twice the mass of the Thunder Wolf.
- [ ] Spine crystal spikes + glowing shoulder/spine rune plates + silver-frost mane are clearly visible in the side view.
- [ ] Eyes glow electric blue-violet (not red, not warm).
- [ ] Six views in Step 1 match each other (same scar side, same bracer legs, same spike count).
- [ ] No text or watermark burned into any saved image.
- [ ] `hunyuan_input/alpha_wolf_side_1024.png` has the whole wolf in frame, clean near-white background, side profile.

## What happens after

1. I review the sheets and prepare the Hunyuan 3D prompt/input notes for the boss (same flow as `spiks/hunyuan_input/README_HUNYUAN.md`).
2. You run Hunyuan 3D image-to-3D on `alpha_wolf_side_1024.png` (texture/PBR on, auto-rig off) and save the GLB in `hunyuan_input/`.
3. I retopo to 28k tris, bake 2K maps, rig the quadruped skeleton, add the 10 boss clips, build `AlphaWolfAnimator.controller`, wire the new model into `CreateBoss()` and run `FullBuild`.
