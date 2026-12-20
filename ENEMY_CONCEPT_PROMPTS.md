# Enemy concept options and ready prompts (for ChatGPT image generation)

Status: concept stage. Companion to `Enemy_Rework.md` (sections 4-7 hold the full 3D design, kit and animation lists).

Concepts that already exist:

- **Spiks** (Spikslian Lion Champion): full reference sheet in `02_Art_Assets/Characters/spiks/` (`Spiks_Character_Turnaround.png`, `Spiks_Expressions_and_Details.png`) plus 6 cut-out poses in `spiks/poses/`.
- **URSIAN** (hero werebear): art in `02_Art_Assets/Characters/URSIAN/` (in game).
- **pheomage** (Pyroclast / Ur-Valen, expansion boss): 3 concept sheets in `02_Art_Assets/Characters/pheomage/`.

This file now gives **3 design options** and **one ready prompt** for every enemy in `Enemy_Bestiary.md`, plus the prototype-only Frost Brute and Rune Stalker from `Enemy_Rework.md`. Already-concepted characters (Spiks, URSIAN, pheomage) keep their existing art folders and are listed for completeness.

Concept coverage:

| Enemy | Category | Status |
|---|---|---|
| Thunder Wolf | Corrupted Spirit Beast | Prompt in section 1 |
| Spirit Bear | Corrupted Spirit Beast | Prompt in section 5 |
| Ghost Stalker | Corrupted Spirit Beast | Prompt in section 6 |
| Rune Beast | Rune-Mutated Creature | Prompt in section 7 |
| Crystal Golem | Rune-Mutated Creature | Prompt in section 8 |
| Ice Giant | Frost Giant | Prompt in section 9 |
| Snow Wraith | Frost Giant | Prompt in section 10 |
| Desert Phantom | Sand Wraith | Prompt in section 11 |
| Tomb Guardian | Sand Wraith | Prompt in section 12 |
| Bainovian Warrior | Human Mercenary | Prompt in section 13 |
| Spikslian Soldier | Human Mercenary | Prompt in section 14 |
| Rune Sentinel | Ancient Guardian | Prompt in section 15 |
| Spirit Statue | Ancient Guardian | Prompt in section 16 |
| Thunder Hawk | Wild Monster | Prompt in section 17 |
| Sand Scorpion | Wild Monster | Prompt in section 18 |
| Alpha Storm Wolf (Alpha Loup-Tonnerre) | Boss | Prompt in section 4 |
| Ancient Spirit | Boss | Prompt in section 19 |
| Desert King | Boss | Prompt in section 20 |
| Frost Brute | Prototype enemy | Prompt in section 2 |
| Rune Stalker | Prototype enemy | Prompt in section 3 |
| Spiks | Expansion (Spikslian champion) | Existing art in `02_Art_Assets/Characters/spiks/` |
| URSIAN | Hero / expansion | Existing art in `02_Art_Assets/Characters/URSIAN/` |
| pheomage (Pyroclast) | Expansion boss | Existing art in `02_Art_Assets/Characters/pheomage/` |

---

## How to use

1. Pick one option (A, B or C) for each enemy. Option A is the default from `Enemy_Rework.md`.
2. Copy the full prompt of that enemy into ChatGPT. If you picked B or C, add one line at the top: "Use Option B/C for this character: <copy the Idea text of that option>". ChatGPT then keeps the style, palette and views but changes the character.
3. Ask for the views in the prompt: turnaround (6 views), close-ups, in-game camera view, action poses, details.
4. Save the sheets in `02_Art_Assets/Characters/<enemy>/` (for example `thunder_wolf/`, `frost_brute/`, `rune_stalker/`, `alpha_wolf/`).
5. Later, for Hunyuan 3D, cut the clean front (quadrupeds: clean side or 3/4) view from the sheet and keep it at 1024 x 1024 on a near-white background.

Shared rules for every enemy concept:

- **Style:** Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, battle damage, strong readable silhouettes, cinematic colour grading.
- **World:** Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon, one warm amber accent from the campfire.
- **Enemy palette:** dark slate-blue hides and cloth `#2A3242` to `#4A5568`; cold steel `#7C8CA6`; frost pale cyan `#A9D8EA` / `#5E93B0`; magic accents storm electric blue `#3FA9FF`, corrupted violet `#7A4BD6`, dried-blood crimson `#A8202A`. Enemies stay cold; warm light only on the campfire.
- **Readability:** the enemy is seen from a 15.5 m follow camera (45 degrees down). The outline must be clear at small size. Each enemy needs a different shape, not only a different colour.
- **Budget reminder:** Thunder Wolf 8k tris / 1K atlas; Rune Stalker 10k / 1K; Frost Brute 12k / 2K; Alpha boss 28k / 2K. Keep shapes bold and simple so they survive retopology.

---

## 1. Thunder Wolf (pack hunter, spawns x2)

Size: 1.05-1.15 m at the shoulder, 2.0 m long. Cold accent: electric-blue rune glow (cyan when charged).

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Frost-Runed Winter Wolf** | Lean, long-legged slate-blue winter wolf. Darker back, pale frost-grey throat and belly. Frost crystals on ears, back and tail tip. Faint electric-blue eyes. A broken rune collar or rune-stone shard in one shoulder; it glows cyan before a Lightning Bite. | Closest to the brief; reads as a real winter predator; rune collar gives a strong "corrupted spirit beast" hook. |
| **B** | **Storm-Bristle Wolf** | Shorter, wiry wolf with a stiff crest of static-charged fur along the neck and spine. Old lightning scars in branching patterns on the flank. One rusted iron shoulder plate holds a glowing cyan rune shard. Eyes are white-blue sparks. | Most aggressive shape; crest separates it from the boss at a glance. |
| **C** | **Rime-Fang Wolf** | Compact, heavier-built hound with pale ice plates growing along the spine and forelegs. Frosted muzzle, icicles hanging from the jaw like fangs. Deep chest, thick ruff, bobbed tail with frozen tuft. Eyes pale cyan. | Strong contrast against the dark snow; "ice armour" makes it a clear frost/lightning hybrid. |

### Ready prompt - Thunder Wolf (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Thunder Wolf", a corrupted spirit beast of the frozen north.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, scars, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold; the only warm light in the world comes from a campfire, not from the creature.
- Palette for this creature: dark slate-blue winter coat (#2A3242 to #4A5568), darker along the back, pale frost-grey throat, belly and paws, frost crystals pale cyan (#A9D8EA), rune glow storm electric blue (#3FA9FF). No warm colours on the wolf.
- He is a small pack enemy seen from an angled action-RPG follow camera at mid distance, so the outline (ears, ruff, back, tail) must stay clear at small size. He appears in pairs, so keep the shapes bold and simple.

The character: a lean, long-legged winter wolf, 1.1 m at the shoulder and 2.0 m long, with a narrow waist, a deep chest, a large head with a long snout, pointed ears, a heavy bushy tail and thick fur clumps on the neck and shoulders. Ribs and hip bones show slightly under the coat. Dark slate-blue coat with a darker back and pale frost-grey throat, chest and belly. Small sharp frost crystals grow on the ears, along the spine and at the tail tip. The eyes glow faint electric blue. Around one shoulder there is a broken iron rune collar with a shard of rune-stone set in it; the rune glows icy cyan. No armour beyond the collar, no saddle, no harness, no blood. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full side profile (left), standing, head slightly low - the most important view for a quadruped.
2. Full front view, standing.
3. Full back view, showing the tail, spine crystals and hind legs.
4. 3/4 front-left view.
5. 3/4 front-right view.
6. 3/4 back-right view.
7. Head and shoulders close-ups: calm (blue eyes), snarling with bared fangs, and the charged state with fur sparks between the neck fur and the shoulder rune glowing bright cyan.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): low crouch before a pounce, mid-bite lunge, head up howling, and lying on the side (death).
10. Detail panels: head, paws and claws, frost crystal tail tip, rune shoulder shard.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the wolf identical in all of them.
```

---

## 2. Frost Brute (armoured front-liner)

Size: 2.4-2.6 m tall, 1.5 m wide at the shoulders. Cold accent: pale cyan frost cracks on the ice arm, violet storm rune on the chest plate.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Glacier-Arm Maul Brute** | Top-heavy block: small waist, huge ribcage and shoulders, very long thick forearms, short thick legs. Head sunk between the shoulders with a tusked jaw. One shoulder carries a slab of glacier ice; ice shards grow from the left forearm and back. Dark leather wraps, pitted cold iron plates with rime, a heavy two-handed ice maul. | Best silhouette; the maul gives a long readable attack shape; fits the "frozen northern clan warrior" lore. |
| **B** | **Rimebound Horned Berserker** | Same heavy body, but no weapon: bare frozen fists and forearms wrapped in frost-cracked iron bands. A horned iron helm with a carved storm rune sits sunk between the shoulders. Long frost beard, bone charms, violet rune glowing through the frost on his chest. | More brutal and clean for animation (no maul prop); horns stand out in silhouette. |
| **C** | **Frozen Clan Jarl** | Tall armoured champion with a heavy fur mantle covered in white rime, a jagged ice crown, and an anchor chain of frozen rune-iron hanging from one wrist. Vivid teal-grey cloth strips under the plates; large shield-like ice slab on the back. | Most "boss-like" elite look; good if you later want a Frost Brute captain. |

### Ready prompt - Frost Brute (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Frost Brute", a corrupted northern clan warrior frozen into his own frost-bound armour.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, battle damage, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold; warm light comes only from the campfire, not from the creature.
- Palette for this creature: dark grey-blue leather and fur wraps (#2A3242 to #4A5568), pitted cold iron plates (#7C8CA6), white rime and frost on shoulders, forearms and beard, glacier-ice shards, pale cyan frost cracks (#A9D8EA, #5E93B0), and a storm rune on the chest plate that glows faint violet (#7A4BD6) when he winds up a slam. No bright colours.
- He is a heavy enemy seen from an angled action-RPG follow camera at mid distance, so the outline (shoulders, ice slab, maul, helm) must stay clear at small size.

The character: a huge, top-heavy warrior, 2.5 m tall and 1.5 m wide at the shoulders, with a small waist, a massive ribcage, huge shoulders, very long thick forearms and big hands, and short thick legs. His head is sunk between his shoulders under a horned iron helm, with a heavy tusked jaw and a frost-rimed beard. A slab of glacier ice is frozen onto his right shoulder; ice shards grow from his left forearm and from his back. He wears dark grey-blue leather and fur wraps under pitted cold iron plates with carved clan runes, leather straps and bone charms. White rime covers the shoulders, forearms and helm. Frost cracks on the ice arm glow pale cyan. A round storm rune on the chest plate glows faint violet. In his hands: a heavy two-handed ice maul with a block of frozen stone as the head, held in both hands. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose (maul held low at his side, one hand on the haft).
2. Full back view, showing the ice shards on the back, the straps and the fur mantle.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture and the ice shoulder slab.
7. Head and shoulders close-ups: calm/neutral with frost breath, roaring with open tusked jaw, and the enraged state with red eyes.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): two-handed maul raised overhead, both arms up for a frost slam, low shoulder-first ice charge, and on one knee stunned.
10. Detail panels: maul head, frost-cracked left forearm, horned helm, chest rune, foot wraps.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the character identical in all of them.
```

---

## 3. Rune Stalker (rune assassin / caster)

Size: 1.95-2.05 m tall, very thin (about 0.5 m at the shoulders), hunched forward so the head sits at 1.7 m. Cold accent: corrupted violet `#7A4BD6` rune light.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Hollow Rune Assassin** | Emaciated humanoid hollowed out by a forbidden rune: long thin limbs, big hands with long fingers, narrow chest with visible ribs, elongated skull-like head wrapped in a torn hood. Tar-black ragged cloth wraps, ash-grey skin, violet rune lines crawling up the arms, spine and jaw. Carries a curved rune dagger. | Best match for the brief; the dagger gives a fast, readable melee shape. |
| **B** | **Spine-Crystal Wraith** | Same thin body, but a shard of violet rune crystal grows out of the spine hump like a broken fin. No weapon: the long fingers end in rune-lit claws. The head is a bare elongated skull with a jaw that hangs open; a bright violet rune burns in the chest. | Most monstrous and unique silhouette; good if you want him to look less human. |
| **C** | **Ragged Rune Caster** | Tall and thin caster with a tattered hood whose inside is a black void with two violet eyes. Ragged layered cloth wraps trail to the ground. Carries a thin rune staff with a floating violet shard; rune lines run down the staff and up both arms. | Clear "caster" read at range; staff is a strong line in silhouette. |

### Ready prompt - Rune Stalker (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Rune Stalker", a rune-mutated creature from the Rune Canyons, hollowed out by a forbidden rune and held together by violet rune light.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: tar-black ragged cloth wraps, ash-grey dried skin and bone, cold slate highlights, and corrupted violet rune glow (#7A4BD6) on the eyes and rune lines. NO blue glow (the hero owns electric blue) and no bright purple paint.
- He is an agile skirmisher seen from an angled action-RPG follow camera at mid distance, so his outline (tall, thin, hunched, hood, dagger) must stay clear at small size and never look like the bulky hero or the brute.

The character: a tall, very thin, emaciated humanoid, 2.0 m tall but hunched forward so the head sits at 1.7 m, about 0.5 m wide at the shoulders. Long thin limbs, big hands with long fingers, a narrow chest with visible ribs, an elongated skull-like head mostly hidden inside a torn ragged hood with a black void and two glowing violet eyes. An uneven hump on his back holds a shard of violet rune crystal. Tar-black ragged cloth wraps, ash-grey dried skin and bone with cold slate highlights. Thin violet rune lines crawl up his arms, spine and jaw, and a bright violet chest rune glows through the cloth. He holds one curved rune dagger in his right hand, its blade etched with a violet rune. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, standing in a low ready crouch, dagger low in the right hand.
2. Full back view, showing the ragged hood, the spine crystal shard and the trailing cloth wraps.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture and the spine shard.
7. Head and shoulders close-ups: calm/neutral with dim violet eyes, snarling with the hood pulled back, and the casting state with the chest rune burning bright violet.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): dagger slash lunge, both arms out casting a rune bolt, crouched shadow-step pose dissolving into thin smoke with two violet eye trails, and collapsed into a pile of cloth (death).
10. Detail panels: dagger, long-fingered hand, spine rune crystal, wrapped foot, chest rune.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the character identical in all of them.
```

---

## 4. Alpha Loup-Tonnerre (boss - Alpha Storm Wolf)

Size: 2.2 m at the shoulder, 3.6-3.8 m long (about twice the mass of a Thunder Wolf). Cold accent: electric blue-violet `#3FA9FF` in phases 1-2, hot storm white-violet `#B9A8FF` in the rage phase.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Spine-Spike Storm Alpha** | Massive wolf with an oversized chest, thick neck and shoulders, long powerful front legs, big paws, massive head with broad jaw and long fangs, ears swept back. A thick mane with a ridge of storm crystal spikes along the spine, a long tail ending in a lightning-shaped tuft, metal rune bracers on the front legs, scars and frost. Eyes and rune plates glow electric blue-violet. | Best match for the brief; clearly twice the size of a pack wolf; the spike ridge reads from the game camera. |
| **B** | **Thunder-Maned Storm God Wolf** | Huge cloud-like frosted mane around the neck and shoulders, two lightning-shaped crystal "antlers" on the brow, a forked lightning tail. Coat near-black blue-grey with silver-frost mane, glowing eyes. No bracers; raw crystal growths on the shoulder. | Most mythic, "storm god" presence; antlers separate him instantly from every wolf. |
| **C** | **Rune-Bound Pack Titan** | Massive wolf bound in storm rune plates: heavy shoulder and spine plates of dark iron with glowing blue rune lines, a glowing core rune in the chest visible between the fur, frost-cracked hide. Broken chains hang from the collar. Eyes hot blue. | Most "armoured boss" look; strong contrast between dark iron and blue glow. |

### Ready prompt - Alpha Loup-Tonnerre (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for the first boss: "Alpha Loup-Tonnerre", the Alpha Storm Wolf, pack leader of the frozen peaks.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, scars, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: near-black blue-grey coat (#2A3242), silver-frost mane, scarred muzzle, old wounds on the flank. Frost crystals and storm rune plates on the shoulder and spine. Eyes and rune plates glow storm electric blue-violet (#3FA9FF). In the rage phase they shift to hot storm white-violet (#B9A8FF) with small arcing sparks. No warm colours.
- He is the biggest shape on screen, seen from an angled action-RPG follow camera at mid distance. He must NEVER be confused with the small pack wolves: he is about twice their mass, with a thicker neck, bigger head and the spike ridge.

The character: a huge alpha wolf, 2.2 m at the shoulder and 3.7 m long, with an oversized chest, a thick neck and shoulders, long powerful front legs, big paws, and a massive head with a broad jaw and long fangs. Ears are swept back. His near-black blue-grey coat carries a thick silver-frost mane around the neck and shoulders that runs into a ridge of storm crystal spikes along the spine. A long tail ends in a lightning-shaped tuft of pale fur. Metal rune bracers sit on both front legs. He has a scarred muzzle, old battle wounds on the flank, frost crystals on the shoulder plates and heavy glowing electric blue-violet eyes. Glowing rune plates are set into the shoulder and spine. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full side profile (left), standing in a low prowl - the most important view for a quadruped.
2. Full front view, standing.
3. Full back view, showing the spine spike ridge and the tail.
4. 3/4 front-left view.
5. 3/4 front-right view.
6. 3/4 back-left view.
7. Head and shoulders close-ups: calm growl with glowing eyes, roaring with open jaw and bared fangs, and the phase-3 enraged state with white-violet eyes, a flame-like storm mane and arcing lightning.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): mid-claw swipe, reared-up roar, crouched charge with head low, and collapsed on the side (death).
10. Detail panels: head and fangs, front paw bracer, spine storm spikes, lightning tail tuft, flank scars.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the wolf identical in all of them.
```


---

## 5. Spirit Bear (corrupted spirit beast, heavy bruiser)

Size: 2.6-2.9 m tall when standing, 1.6 m at the shoulder on all fours, 2.8 m long. Cold accent: cyan spirit cracks, one glowing eye.

Budget: 14k tris target (range 12k-16k), one material, 2K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Spirit-Riven Brown Bear** | Massive dark slate-blue bear with silver-tipped guard hairs and a pale frost-grey muzzle and chest. Cyan spirit cracks glow along the shoulders, spine and jaw. Broken rune collar around the neck. One cyan glowing eye, one milky eye. | Strong heavy beast; spirit cracks give a clear corrupted hook. |
| **B** | **Frost-Bear Titan** | Bulkier, shorter-legged bear with a thick ruff of white rime on the neck and shoulders and ice plates along the spine and forelegs. Frost crystals on the paws. Pale blue eyes. | More frost-giant flavour; ice plates read at range. |
| **C** | **Ghost-Eyed Spirit Bear** | Leaner, more upright bear with a tattered spirit-cloth over one shoulder and a skull-like face with hollow glowing eyes. Dark blue-black fur, cyan spirit wisps trailing from mouth and paws. | More ghostly and eerie; good for a spirit-focused enemy. |

### Ready prompt - Spirit Bear (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Spirit Bear", a corrupted spirit beast of the frozen north.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, scars, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue coat (#2A3242 to #4A5568), silver-tipped guard hairs, pale frost-grey muzzle, chest and paws, spirit cracks glowing cyan (#A9D8EA, #3FA9FF). No warm colours.
- He is a heavy enemy seen from an angled action-RPG follow camera at mid distance, so the outline (massive head, broad shoulders, hump, big paws) must stay clear at small size.

The character: a huge corrupted bear, 2.7 m tall when standing and 1.6 m at the shoulder on all fours, 2.8 m long. Broad shoulders, a heavy muscle hump over the neck, a large head with a long muzzle, small round ears, and big paws with long claws. Dark slate-blue coat with silver-tipped guard hairs, a pale frost-grey muzzle, chest and paws. Cyan spirit cracks glow along the shoulders, spine and jaw. A broken iron rune collar sits around the neck with a cracked cyan rune stone. One eye glows cyan, the other is milky white. Old battle scars on the flank. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full side profile (left), standing on all fours - the most important view for a quadruped.
2. Full front view, standing on all fours.
3. Full back view, showing the hump, spine cracks and hind legs.
4. 3/4 front-left view.
5. 3/4 front-right view.
6. 3/4 back-right view.
7. Head and shoulders close-ups: calm (one cyan eye, one milky eye), roaring with open jaw, and the spirit-charged state with cracks glowing bright cyan.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): reared up on hind legs, mid-slam with both paws, charging on all fours, and lying on the side (death).
10. Detail panels: head and muzzle, front paw and claws, spirit crack on the shoulder, rune collar, flank scars.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the bear identical in all of them.
```

---

## 6. Ghost Stalker (corrupted spirit beast, stealth ambush)

Size: 1.7-1.9 m long, 0.9 m at the shoulder, hunched. Cold accent: pale spirit blue-white glow, faint violet forehead mark.

Budget: 9k tris target (range 7k-11k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Veil-Wrapped Ghost Stalker** | Emaciated wolf-like spirit beast with a translucent veil of spirit cloth hanging from the neck and shoulders. Dark slate-blue body fading to pale spirit blue at the edges. Glowing pale blue eyes. A faint violet rune mark on the forehead. | Strong ghost read; veil gives a clear silhouette hook. |
| **B** | **Phase-Shift Wraith Hound** | Lean hound with a body that fades to smoke at the legs and tail. Smooth ghostly surface. Bright blue-white eyes and a glowing violet chest rune. Long pointed ears. | Most phase-shift readable; smoke edges sell the teleport. |
| **C** | **Spirit-Wolf Revenant** | Skeletal wolf spirit with ribcage visible through a thin veil of dark cloth. Pale blue-white glow from inside the ribcage. Torn spirit chains around the neck. Empty glowing sockets. | Most monstrous; good for a spirit-cave enemy. |

### Ready prompt - Ghost Stalker (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Ghost Stalker", a corrupted spirit beast of the Spirit Caves.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue body (#2A3242 to #4A5568) fading to pale spirit blue-white at the edges, faint violet rune glow (#7A4BD6) on the forehead mark. No warm colours.
- He is a stealth enemy seen from an angled action-RPG follow camera at mid distance, so the outline (long body, veil, pointed ears, tail) must stay clear at small size.

The character: a lean, ghostly wolf-like beast, 1.8 m long and 0.9 m at the shoulder, hunched forward. Long legs, a narrow chest, a long snout, large pointed ears, a long thin tail. Dark slate-blue body that fades to pale spirit blue-white at the edges and limbs. A translucent veil of spirit cloth hangs from the neck and shoulders and trails behind. Glowing pale blue-white eyes. A faint violet rune mark on the forehead. The body has a faint transparent, smoky quality. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full side profile (left), standing, head low - the most important view for a quadruped.
2. Full front view, standing.
3. Full back view, showing the veil, tail and hind legs.
4. 3/4 front-left view.
5. 3/4 front-right view.
6. 3/4 back-right view.
7. Head and shoulders close-ups: calm with glowing eyes, snarling with bared fangs, and the phase-shift state with the body dissolving into smoke and two violet eye trails.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): low crouch before a pounce, mid-bite lunge, standing with veil flared, and collapsed into a pile of cloth and dust (death).
10. Detail panels: head and muzzle, paw, veil edge, forehead rune mark, tail tip.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the stalker identical in all of them.
```

---

## 7. Rune Beast (rune-mutated creature, aggressive brawler)

Size: 2.0-2.3 m long, 1.1-1.3 m at the shoulder, quadruped. Cold accent: corrupted violet rune glow.

Budget: 10k tris target (range 8k-12k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Rune-Scarred Beast** | Heavy, low-slung quadruped (boar-wolf hybrid) with dark slate-blue hide covered in glowing violet rune scars. A rune crystal grows out of the shoulder. Pale frost-grey underbelly. Violet eyes. | Clear rune-mutated read; scars glow before attacks. |
| **B** | **Crystal-Spine Brute** | Same body, but a row of violet rune crystals grows along the spine like a ridge. Darker, smoother, stone-like hide. Violet eyes. | Strong silhouette from the spine ridge; reads as a tougher variant. |
| **C** | **Rune-Hound Mutant** | Leaner, faster hound with rune lines crawling across the body like veins. A single large rune crystal sits in the chest, glowing bright violet. Pale grey claws. | More agile, caster-leaning look; good for a skirmisher variant. |

### Ready prompt - Rune Beast (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Rune Beast", a rune-mutated creature of the Rune Canyons.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue hide (#2A3242 to #4A5568), pale frost-grey underbelly, corrupted violet rune glow (#7A4BD6) on scars and crystal. No warm colours.
- He is a mid-size enemy seen from an angled action-RPG follow camera at mid distance, so the outline (low body, broad head, shoulder crystal) must stay clear at small size.

The character: a heavy, low-slung quadruped, 2.2 m long and 1.2 m at the shoulder, a boar-wolf hybrid. Broad head with a short muzzle, small pointed ears, a thick neck, a deep chest, strong legs, a short tail. Dark slate-blue hide with pale frost-grey underbelly. Glowing violet rune scars crawl across the body like veins. A single violet rune crystal grows out of the left shoulder. Violet eyes. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full side profile (left), standing - the most important view for a quadruped.
2. Full front view, standing.
3. Full back view, showing the shoulder crystal and hind legs.
4. 3/4 front-left view.
5. 3/4 front-right view.
6. 3/4 back-right view.
7. Head and shoulders close-ups: calm with violet eyes, snarling with bared fangs, and the casting state with the chest rune burning bright violet.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): low charge, mid-bite, rearing up, and collapsed (death).
10. Detail panels: head, paw, shoulder crystal, rune scar, tail.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the beast identical in all of them.
```

---

## 8. Crystal Golem (rune-mutated creature, tank)

Size: 3.0-3.3 m tall, 2.0 m wide at the shoulders. Cold accent: pale cyan crystals, violet rune lines.

Budget: 16k tris target (range 14k-18k), one material, 2K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Rune-Crystal Golem** | Massive humanoid golem of dark slate-blue stone with large pale cyan crystal growths on the shoulders, back, arms and head. Violet rune lines glow between the crystals. Small glowing cyan eyes. | Strong tank silhouette; crystals read as weak points. |
| **B** | **Obsidian Rune Colossus** | Darker, smoother stone body with sharp black crystal shards embedded in the shoulders and forearms. Glowing violet rune lines run across the body like cracks. Bright violet slit eyes. | More menacing and dark; good for a late-game variant. |
| **C** | **Frost-Crystal Sentinel** | Lighter stone body with large pale blue-white ice crystals growing from the back and arms. Frost rime covers the body. Cyan glowing eyes. Pure frost theme. | Pure frost theme; good for a Frost Peaks variant. |

### Ready prompt - Crystal Golem (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Crystal Golem", a rune-mutated creature of the Ancient Ruins.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue stone (#2A3242 to #4A5568), pale cyan crystals (#A9D8EA, #5E93B0), violet rune glow (#7A4BD6) between crystals. No warm colours.
- He is a tank enemy seen from an angled action-RPG follow camera at mid distance, so the outline (massive body, crystal shoulders, big arms) must stay clear at small size.

The character: a huge humanoid golem, 3.2 m tall and 2.0 m wide at the shoulders. Massive blocky body, very wide shoulders, thick arms, short thick legs, a small head sunk between the shoulders. Dark slate-blue stone body with large pale cyan crystal growths on the shoulders, back, arms and head. Glowing violet rune lines run between the crystals. Small glowing cyan eyes. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose.
2. Full back view, showing the crystal growths on the back and shoulders.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture and crystal shoulders.
7. Head and shoulders close-ups: calm with glowing eyes, roaring with open jaw, and the shielded state with crystals glowing bright.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): two-handed crystal slam, both arms up for crystal spikes, standing with shield raised, and collapsed into rubble (death).
10. Detail panels: head and eyes, crystal shoulder, crystal forearm, foot, rune line.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the golem identical in all of them.
```

---

## 9. Ice Giant (frost giant, boss-tier brute)

Size: 4.5-5.0 m tall, 2.5 m wide at the shoulders. Cold accent: pale cyan frost cracks, white rime.

Budget: 24k tris target (range 20k-28k), one material, 2K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Glacier-Armoured Ice Giant** | Massive humanoid giant with dark slate-blue frozen leather and pitted iron plates covered in white rime. A slab of glacier ice on one shoulder. Big fists. Frost cracks glow pale cyan. Heavy brow, tusked jaw, frost-rimed beard. | Strong frost-giant silhouette; reads as a huge threat. |
| **B** | **Frost-Crowned Mountain Giant** | Taller, leaner giant with a jagged ice crown growing from the skull and ice shards along the forearms. Dark blue-grey hide with white rime. Pale blue eyes. No armour; pure frost creature. | More "creature" than "warrior"; good for a wild giant. |
| **C** | **Rune-Bound Frost Titan** | Massive giant bound in storm rune plates of dark iron with glowing blue rune lines. A glowing core rune in the chest. Broken chains on the wrists. Frost cracks glow cyan. | More boss-like; strong iron-and-glow contrast. |

### Ready prompt - Ice Giant (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Ice Giant", a frost giant of the Frost Peaks.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue leather and iron (#2A3242 to #4A5568), pitted cold iron plates (#7C8CA6), white rime and frost, glacier-ice shards, pale cyan frost cracks (#A9D8EA, #5E93B0). No warm colours.
- He is a huge enemy seen from an angled action-RPG follow camera at mid distance, so the outline (massive body, ice shoulder slab, big fists, helm) must stay clear at small size.

The character: a massive frost giant, 4.8 m tall and 2.5 m wide at the shoulders. Huge blocky body, very wide shoulders, thick arms, short thick legs, a small head sunk between the shoulders under a horned iron helm with a tusked jaw and a frost-rimed beard. A slab of glacier ice is frozen onto his right shoulder; ice shards grow from his left forearm and back. Dark slate-blue leather and fur wraps under pitted cold iron plates with carved clan runes. White rime covers the shoulders, forearms and helm. Frost cracks glow pale cyan. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose.
2. Full back view, showing the ice shards on the back and the fur mantle.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture and ice shoulder slab.
7. Head and shoulders close-ups: calm with frost breath, roaring with open tusked jaw, and the enraged state with red eyes.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): two-handed overhead slam, both arms up for frost slam, low shoulder-first charge, and on one knee stunned.
10. Detail panels: helm, frost-cracked forearm, ice shoulder slab, foot wraps, chest rune.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the giant identical in all of them.
```

---

## 10. Snow Wraith (frost giant, ambush spirit)

Size: 2.0-2.3 m tall, thin and hunched. Cold accent: pale blue-white glow, frost crystals.

Budget: 11k tris target (range 9k-13k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Blizzard Wraith** | Tall, thin humanoid wrapped in tattered white rime cloth, with a skull-like face and hollow glowing blue eyes. Ice crystals grow along the arms and spine. A faint blizzard swirls around the feet. | Strong "snow ambush" read; rime cloth gives a clear silhouette. |
| **B** | **Ice-Spike Wraith** | Leaner wraith with sharp ice spikes growing from the back, shoulders and forearms. Pale blue-white body, dark hollow eye sockets. No cloth; pure ice spirit. | More monstrous; spikes read as weapons. |
| **C** | **Frost Veil Wraith** | Wraith wrapped in a translucent veil of frost that trails behind. Pale blue-white glow from within. Small glowing eyes. Ice shards on the shoulders. | More ethereal; veil gives a ghostly silhouette. |

### Ready prompt - Snow Wraith (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Snow Wraith", a frost giant of the Frozen Forest.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: pale blue-white body (#A9D8EA, #5E93B0), dark slate-blue rime cloth (#2A3242 to #4A5568), frost crystals, glowing pale blue-white eyes. No warm colours.
- He is an ambush enemy seen from an angled action-RPG follow camera at mid distance, so the outline (tall thin body, rime cloth, ice spikes) must stay clear at small size.

The character: a tall, thin humanoid wraith, 2.1 m tall, hunched forward so the head sits at 1.9 m. Long thin arms, narrow chest, elongated skull-like head wrapped in tattered white rime cloth. Ice crystals grow along the arms, spine and shoulders. Pale blue-white body with dark slate-blue rime cloth wraps. Hollow glowing pale blue-white eyes. A faint blizzard swirls around the feet. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, standing.
2. Full back view, showing the ice spikes on the back and the trailing cloth.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm with glowing eyes, snarling with open jaw, and the blizzard state with ice crystals glowing bright.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): arms raised for blizzard, ice spike summon, standing with cloth flared, and collapsed into snow (death).
10. Detail panels: head and eyes, hand and ice spike, shoulder crystal, foot, cloth edge.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the wraith identical in all of them.
```

---

## 11. Desert Phantom (sand wraith, roamer)

Size: 1.9-2.1 m tall, thin and floating. Cold accent: pale sand-gold glow, faint violet edges.

Budget: 9k tris target (range 7k-11k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Sand-Veil Phantom** | Tall, thin humanoid wrapped in tattered sand-coloured cloth that trails to the ground. A skull-like face with glowing pale sand-gold eyes. Sand wisps drift around the feet. Faint violet rune mark on the chest. | Strong desert-wraith read; sand veil gives a clear silhouette. |
| **B** | **Dune Stalker** | Leaner, more animal-like wraith with a hunched back and long limbs. Sand clings to the body like armour. Glowing sand-gold eyes. No cloth; pure sand spirit. | More monstrous; good for a wild desert enemy. |
| **C** | **Tomb-Wrapped Phantom** | Phantom wrapped in ancient bandages with a glowing sand-gold chest rune. Pale sand-gold body, dark hollow eye sockets. Trailing bandages. | More "mummy" flavour; good for a tomb guardian variant. |

### Ready prompt - Desert Phantom (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Desert Phantom", a sand wraith of the Spikslia Desert.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold; warm light comes only from the campfire, not from the creature.
- Palette for this creature: dark slate-blue wraps (#2A3242 to #4A5568), pale sand-gold glow (#A9D8EA tinted warm), faint violet rune mark (#7A4BD6). No bright warm colours.
- He is a roamer enemy seen from an angled action-RPG follow camera at mid distance, so the outline (tall thin body, trailing cloth, skull face) must stay clear at small size.

The character: a tall, thin humanoid phantom, 2.0 m tall, hunched forward. Long thin arms, narrow chest, a skull-like face wrapped in tattered sand-coloured cloth that trails to the ground. Pale sand-gold body with dark slate-blue wraps. Glowing pale sand-gold eyes. A faint violet rune mark on the chest. Sand wisps drift around the feet. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, standing.
2. Full back view, showing the trailing cloth and sand wisps.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm with glowing eyes, snarling with open jaw, and the sand-form state with the body turning to sand.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark sand, to check silhouette readability.
9. Action poses (roughs allowed, same design): arms raised for sandstorm, sand form dissolve, standing with cloth flared, and collapsed into sand (death).
10. Detail panels: head and eyes, hand, cloth edge, chest rune, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the phantom identical in all of them.
```

---

## 12. Tomb Guardian (sand wraith, tomb protector)

Size: 2.2-2.5 m tall, broad and armoured. Cold accent: pale sand-gold glow, violet curse runes.

Budget: 13k tris target (range 11k-15k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Bandaged Tomb Guardian** | Broad humanoid wrapped in ancient bandages over dark slate-blue armour. A glowing sand-gold chest rune. A curved blade in one hand. Pale sand-gold eyes behind a bandage mask. | Strong tomb-protector read; bandages give a clear silhouette. |
| **B** | **Sand-Plate Guardian** | Heavier guardian with sandstone plates fused to the body like armour. Glowing violet curse runes on the plates. A heavy stone mace. Sand-gold eyes. | More "golem" flavour; good for a tougher variant. |
| **C** | **Mummy-Warrior Guardian** | Leaner, more human mummy with a curved sword and a round shield. Ancient gold trim on the bandages. Glowing sand-gold eyes. | More "human mercenary" flavour; good for a tomb-guard variant. |

### Ready prompt - Tomb Guardian (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Tomb Guardian", a sand wraith of the Ancient Tombs.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue wraps and armour (#2A3242 to #4A5568), pale sand-gold glow (#A9D8EA tinted warm), faint violet curse runes (#7A4BD6). No bright warm colours.
- He is a tomb protector seen from an angled action-RPG follow camera at mid distance, so the outline (broad body, bandages, blade, shield) must stay clear at small size.

The character: a broad humanoid guardian, 2.3 m tall, with a heavy build. Wrapped in ancient bandages over dark slate-blue armour plates. A glowing sand-gold chest rune. A curved blade in the right hand. Pale sand-gold eyes behind a bandage mask. Ancient gold trim on the bandages. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose with blade low.
2. Full back view, showing the bandages and armour plates.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm with glowing eyes, snarling with open jaw, and the cursed state with runes glowing bright.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark sand, to check silhouette readability.
9. Action poses (roughs allowed, same design): blade slash, curse cast with both hands, sand trap summon, and collapsed (death).
10. Detail panels: head and eyes, hand and blade, chest rune, bandage edge, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the guardian identical in all of them.
```

---

## 13. Bainovian Warrior (human mercenary, front-liner)

Size: 1.8-2.0 m tall. Cold accent: faint violet rune on the shield, cold steel.

Budget: 8k tris target (range 6k-10k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Bainovian Iron Warrior** | Stocky human warrior in dark slate-blue leather and pitted cold iron plates. A round iron shield and a one-handed sword. A horned iron helm. Faint violet rune on the shield rim. | Strong front-liner read; shield and sword give a clear silhouette. |
| **B** | **Frost-Bound Berserker** | Leaner, more aggressive warrior with a two-handed axe and no shield. Frost rime on the axe and shoulders. Dark blue-grey cloth wraps. Glowing cyan eyes. | More aggressive look; good for a berserker variant. |
| **C** | **Rune-Guard Veteran** | Heavier, older warrior with a full iron helm and a heavy mace. Rune lines glow faint violet on the armour. A round shield with a clan rune. | More veteran, elite look; good for a captain. |

### Ready prompt - Bainovian Warrior (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Bainovian Warrior", a human mercenary of the Border Region.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue leather and cloth (#2A3242 to #4A5568), pitted cold iron plates (#7C8CA6), faint violet rune glow (#7A4BD6) on the shield rim. No warm colours.
- He is a front-liner enemy seen from an angled action-RPG follow camera at mid distance, so the outline (shield, sword, helm, broad shoulders) must stay clear at small size.

The character: a stocky human warrior, 1.9 m tall, with a broad build. Dark slate-blue leather and cloth under pitted cold iron plates on the chest, shoulders and forearms. A round iron shield on the left arm and a one-handed sword in the right hand. A horned iron helm with a tusked visor. Faint violet rune on the shield rim. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose with shield and sword.
2. Full back view, showing the armour plates and straps.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm, shouting war cry, and the stunned state.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): shield bash, sword combo, war cry, and collapsed (death).
10. Detail panels: head and helm, hand and sword, shield, armour plate, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the warrior identical in all of them.
```

---

## 14. Spikslian Soldier (human mercenary, skirmisher)

Size: 1.7-1.9 m tall. Cold accent: faint sand-gold trim, cold steel.

Budget: 7k tris target (range 5k-9k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Spikslian Spear Guard** | Lean human soldier in dark slate-blue leather with a short spear and a small round shield. A bronze helm with a plume. Sand-gold trim on the cloth. | Strong skirmisher read; spear gives a long silhouette. |
| **B** | **Spikslian Archer** | Lighter soldier with a short bow and a quiver. Dark blue-grey cloth wraps. A bronze helm. Sand-gold trim. | Ranged variant; bow gives a clear line in silhouette. |
| **C** | **Spikslian Shield Wall** | Heavier soldier with a large rectangular shield and a short sword. Bronze helm with a crest. Dark slate-blue leather. Sand-gold trim. | More defensive look; good for a shield-wall variant. |

### Ready prompt - Spikslian Soldier (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Spikslian Soldier", a human mercenary of the Spikslia Cities.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue leather and cloth (#2A3242 to #4A5568), bronze helm (#7C8CA6 tinted warm), faint sand-gold trim. No bright warm colours.
- He is a skirmisher enemy seen from an angled action-RPG follow camera at mid distance, so the outline (spear, shield, helm, lean body) must stay clear at small size.

The character: a lean human soldier, 1.8 m tall, with a narrow build. Dark slate-blue leather and cloth with a bronze helm and a short plume. A short spear in the right hand and a small round shield on the left arm. Sand-gold trim on the cloth edges. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose with spear and shield.
2. Full back view, showing the quiver and straps.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the lean posture.
7. Head and shoulders close-ups: calm, shouting, and the stunned state.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark sand, to check silhouette readability.
9. Action poses (roughs allowed, same design): spear thrust, shield wall, archer support call, and collapsed (death).
10. Detail panels: head and helm, hand and spear, shield, armour, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the soldier identical in all of them.
```

---

## 15. Rune Sentinel (ancient guardian, shrine protector)

Size: 2.6-2.9 m tall, broad and armoured. Cold accent: storm electric blue rune glow.

Budget: 18k tris target (range 15k-21k), one material, 2K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Rune-Plate Sentinel** | Massive humanoid construct of dark slate-blue iron plates covered in glowing storm-blue rune lines. A glowing blue core in the chest. Heavy arms, no head (a rune-etched helm). | Strong guardian read; rune lines give a clear silhouette. |
| **B** | **Crystal-Core Sentinel** | Lighter construct with a large glowing cyan crystal in the chest and smaller crystals on the shoulders. Dark stone body. Blue-white eyes. | More magical; crystals read as weak points. |
| **C** | **Ancient Rune Colossus** | Heavier, more ornate construct with carved rune patterns and a glowing violet core. Dark iron body with gold trim. Blue-violet eyes. | More ancient, ornate look; good for a late-game guardian. |

### Ready prompt - Rune Sentinel (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Rune Sentinel", an ancient guardian of the Rune Shrines.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue iron (#2A3242 to #4A5568), pitted cold iron plates (#7C8CA6), storm electric blue rune glow (#3FA9FF) on lines and core. No warm colours.
- He is a shrine protector seen from an angled action-RPG follow camera at mid distance, so the outline (massive body, rune lines, glowing core) must stay clear at small size.

The character: a massive humanoid construct, 2.7 m tall, with a broad build. Dark slate-blue iron plates covered in glowing storm-blue rune lines. A glowing blue core in the chest. Heavy arms, a rune-etched helm instead of a face. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose.
2. Full back view, showing the rune lines and armour plates.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm with dim glow, active with bright glow, and the self-repair state with core pulsing.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): rune beam cast, rune field summon, standing with shield raised, and collapsed into parts (death).
10. Detail panels: head and helm, hand, chest core, armour plate, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the sentinel identical in all of them.
```

---

## 16. Spirit Statue (ancient guardian, stationary defender)

Size: 2.4-2.7 m tall, broad and stone. Cold accent: pale spirit blue-white glow, cyan rune lines.

Budget: 12k tris target (range 10k-14k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Spirit-Stone Statue** | Humanoid stone statue with a dark slate-blue body and pale spirit blue-white glow from cracks and eyes. Rune lines glow cyan on the surface. A heavy stone sword. | Strong stationary-guardian read; glow gives a clear weak-point hook. |
| **B** | **Crystal-Heart Statue** | Statue with a glowing cyan crystal heart visible through a crack in the chest. Dark stone body. Cyan glowing eyes. A stone shield. | More magical; crystal heart reads as a weak point. |
| **C** | **Ancient Spirit Colossus** | Larger, more ornate statue with carved spirit runes and a glowing violet core. Dark stone with gold trim. Blue-violet eyes. | More ancient, ornate look; good for a late-game guardian. |

### Ready prompt - Spirit Statue (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Spirit Statue", an ancient guardian of the Spirit Wells.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue stone (#2A3242 to #4A5568), pale spirit blue-white glow (#A9D8EA), cyan rune lines (#3FA9FF). No warm colours.
- He is a stationary defender seen from an angled action-RPG follow camera at mid distance, so the outline (broad stone body, sword, glowing cracks) must stay clear at small size.

The character: a humanoid stone statue, 2.5 m tall, with a broad build. Dark slate-blue stone body with pale spirit blue-white glow from cracks and eyes. Cyan rune lines glow on the surface. A heavy stone sword in the right hand. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose with sword.
2. Full back view, showing the rune lines and stone surface.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm with dim glow, active with bright glow, and the stone-form state with glow fading.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): spirit blast cast, stone form, standing with sword raised, and collapsed into rubble (death).
10. Detail panels: head and eyes, hand and sword, chest crack, stone surface, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the statue identical in all of them.
```

---

## 17. Thunder Hawk (wild monster, aerial predator)

Size: 1.2-1.4 m tall, 2.5-3.0 m wingspan. Cold accent: storm electric blue glow in eyes and talons.

Budget: 7k tris target (range 5k-9k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Storm-Rune Thunder Hawk** | Large hawk with dark slate-blue feathers, silver-tipped wings, and storm-blue rune marks on the wings and chest. Glowing electric-blue eyes and talons. A crest of feathers on the head. | Strong aerial-predator read; rune marks glow before a dive. |
| **B** | **Frost-Feather Hawk** | Lighter hawk with pale blue-white feathers and frost crystals on the wing tips. Glowing pale blue eyes. No runes; pure frost theme. | More "frost giant" flavour; good for a Frost Peaks variant. |
| **C** | **Rune-Branded Hawk** | Darker hawk with violet rune brands on the wings and a glowing violet chest rune. Glowing violet eyes. Torn feathers on the wings. | More corrupted look; good for a rune-mutated variant. |

### Ready prompt - Thunder Hawk (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Thunder Hawk", a wild monster of Bainovia.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue feathers (#2A3242 to #4A5568), silver-tipped wings, storm electric blue rune glow (#3FA9FF) on marks, eyes and talons. No warm colours.
- He is an aerial predator seen from an angled action-RPG follow camera at mid distance, so the outline (wingspan, crest, talons, beak) must stay clear at small size.

The character: a large hawk, 1.3 m tall with a 2.7 m wingspan. Dark slate-blue feathers with silver-tipped wings, a crest of feathers on the head, a hooked beak, sharp talons. Storm-blue rune marks on the wings and chest. Glowing electric-blue eyes and talons. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full side profile (left), wings folded - the most important view for a bird.
2. Full front view, wings spread.
3. Full back view, wings spread.
4. 3/4 front-left view, wings folded.
5. 3/4 front-right view, wings folded.
6. 3/4 back-right view, wings folded.
7. Head and shoulders close-ups: calm with glowing eyes, screeching with open beak, and the charged state with rune marks glowing bright.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): diving attack, wind gust, perched, and collapsed (death).
10. Detail panels: head and beak, wing and rune mark, talon, tail feathers, crest.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the hawk identical in all of them.
```

---

## 18. Sand Scorpion (wild monster, ambush predator)

Size: 0.6-0.8 m tall, 1.5-1.8 m long. Cold accent: faint sand-gold glow in the stinger, violet venom.

Budget: 5k tris target (range 4k-6k), one material, 1K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Desert Sand Scorpion** | Large scorpion with a dark slate-blue carapace and a pale sand-gold underbelly. Glowing violet venom in the stinger tip. Sand-coloured legs. | Strong ambush-predator read; stinger glow gives a clear tell. |
| **B** | **Rune-Branded Scorpion** | Darker scorpion with violet rune brands on the carapace and a glowing violet stinger. Dark blue-grey body. Glowing violet eyes. | More corrupted look; good for a rune-mutated variant. |
| **C** | **Frost-Shell Scorpion** | Lighter scorpion with pale blue-white carapace and frost crystals on the legs and stinger. Glowing pale blue eyes. Pure frost theme. | More frost theme; good for a Frost Peaks variant. |

### Ready prompt - Sand Scorpion (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one enemy: the "Sand Scorpion", a wild monster of the Spikslia Desert.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic animal anatomy with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue carapace (#2A3242 to #4A5568), pale sand-gold underbelly, violet venom glow (#7A4BD6) in the stinger. No warm colours.
- He is an ambush predator seen from an angled action-RPG follow camera at mid distance, so the outline (pincers, tail, stinger, carapace) must stay clear at small size.

The character: a large scorpion, 0.7 m tall and 1.6 m long. Dark slate-blue carapace with a pale sand-gold underbelly. Large pincers, eight legs, a long segmented tail ending in a glowing violet stinger. Sand-coloured legs. Same design, proportions and markings in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full top view - the most important view for a scorpion.
2. Full front view.
3. Full back view.
4. 3/4 front-left view.
5. 3/4 front-right view.
6. 3/4 back-right view.
7. Head and pincers close-ups: calm, striking, and the burrowed state with legs tucked.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark sand, to check silhouette readability.
9. Action poses (roughs allowed, same design): venom sting, burrow, sand spray, and collapsed (death).
10. Detail panels: head and eyes, pincer, stinger, leg, carapace.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the scorpion identical in all of them.
```

---

## 19. Ancient Spirit (boss, spirit lord)

Size: 2.8-3.2 m tall, ethereal and floating. Cold accent: pale spirit blue-white glow, violet rune marks.

Budget: 20k tris target (range 16k-24k), one material, 2K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Spirit-Lord Wraith** | Tall, imposing spirit with a dark slate-blue body wrapped in tattered spirit cloth. A glowing pale blue-white core in the chest. Violet rune marks on the arms and face. Hollow glowing eyes. | Strong boss read; core glow gives a clear weak-point hook. |
| **B** | **Ancient Spirit Colossus** | Larger, more solid spirit with stone-like lower body and a glowing spirit upper body. Violet rune lines crawl across the body. Glowing violet eyes. | More "ancient guardian" flavour; good for a late-game boss. |
| **C** | **Possession Wraith** | Leaner, more human-like spirit with a tattered cloak and a skull-like face. Glowing violet eyes and chest rune. Spirit wisps trail from the hands. | More "possession" flavour; good for a spirit-cave boss. |

### Ready prompt - Ancient Spirit (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one boss enemy: the "Ancient Spirit", a spirit lord of the Spirit Caves.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue body (#2A3242 to #4A5568), pale spirit blue-white glow (#A9D8EA), violet rune marks (#7A4BD6). No warm colours.
- He is a boss enemy seen from an angled action-RPG follow camera at mid distance, so the outline (tall body, glowing core, tattered cloth) must stay clear at small size.

The character: a tall, imposing spirit, 3.0 m tall, with a broad build. Dark slate-blue body wrapped in tattered spirit cloth. A glowing pale blue-white core in the chest. Violet rune marks on the arms and face. Hollow glowing pale blue-white eyes. Spirit wisps trail from the hands and feet. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, standing.
2. Full back view, showing the tattered cloth and spirit wisps.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the floating posture.
7. Head and shoulders close-ups: calm with glowing eyes, roaring with open jaw, and the possession state with eyes burning violet.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark snow, to check silhouette readability.
9. Action poses (roughs allowed, same design): spirit blast, reality tear, possession cast, and collapsed into spirit dust (death).
10. Detail panels: head and eyes, hand and spirit wisp, chest core, cloth edge, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the spirit identical in all of them.
```

---

## 20. Desert King (boss, sand lord)

Size: 3.0-3.5 m tall, broad and armoured. Cold accent: pale sand-gold glow, violet curse runes.

Budget: 22k tris target (range 18k-26k), one material, 2K atlas.

| Option | Name | Idea | Why pick it |
|---|---|---|---|
| **A (default)** | **Sand-Lord King** | Massive humanoid king in dark slate-blue armour with sand-gold trim. A glowing sand-gold core in the chest. A heavy curved blade. A horned helm with a veil. | Strong boss read; core glow gives a clear weak-point hook. |
| **B** | **Desert Colossus** | Larger, more stone-like king with sandstone plates fused to the body. Glowing violet curse runes. A heavy stone mace. Sand-gold eyes. | More "golem" flavour; good for a late-game boss. |
| **C** | **Tomb-King Revenant** | Leaner, more human-like king with a tattered royal cloak and a curved sword. Glowing sand-gold eyes and chest rune. Ancient gold trim. | More "human king" flavour; good for a tomb boss. |

### Ready prompt - Desert King (Option A)

```
You are the lead concept artist on Bainovia, a dark-fantasy action RPG. Create a complete, consistent character reference sheet (turnaround) for one boss enemy: the "Desert King", a sand lord of the Spikslia Desert.

Game feel and art direction (follow the GDD):
- Style: Stylized Realism - realistic materials with exaggerated heroic forms, painterly hand-painted textures, weathering, strong instantly readable silhouettes, cinematic colour grading.
- World: Bainovia, cold storm night. Deep blues, slate greys, silver, electric-blue rune light, snow under a low blue moon. Enemies stay cold.
- Palette for this creature: dark slate-blue armour (#2A3242 to #4A5568), pale sand-gold glow (#A9D8EA tinted warm), faint violet curse runes (#7A4BD6). No bright warm colours.
- He is a boss enemy seen from an angled action-RPG follow camera at mid distance, so the outline (massive body, curved blade, horned helm, glowing core) must stay clear at small size.

The character: a massive humanoid king, 3.2 m tall, with a broad build. Dark slate-blue armour with sand-gold trim and a glowing sand-gold core in the chest. A heavy curved blade in the right hand. A horned helm with a veil. Same design, proportions and costume in every view.

Views to create (all full body unless noted, neutral light-grey studio background, no text or labels, even soft studio light):
1. Full front view, A-pose with blade.
2. Full back view, showing the armour plates and veil.
3. 3/4 front-left view.
4. 3/4 front-right view.
5. 3/4 back-left view.
6. Left side profile, showing the hunched posture.
7. Head and shoulders close-ups: calm with glowing eyes, roaring with open jaw, and the enraged state with eyes burning violet.
8. In-game camera view: full body as seen from a 45-degree high action-RPG follow camera at mid distance, on dark sand, to check silhouette readability.
9. Action poses (roughs allowed, same design): sandstorm cast, sand golem summon, descent crush, and collapsed (death).
10. Detail panels: head and helm, hand and blade, chest core, armour plate, foot.

Output high-resolution images. If a single sheet is too crowded, split the set into several consistent images (turnaround, close-ups, in-game angle, action poses) and keep the king identical in all of them.
```

---

## Optional: concept prompt for a new escape-hatch enemy

If you want a brand-new 5th enemy later, reuse the same recipe: pick a family (beast, brute, caster), give it one unique silhouette hook, one accent glow colour (crimson, violet, or frost cyan; never hero blue unless it is a boss), one size and one budget from `Enemy_Rework.md` section 3, and ask for the same 10 views.

