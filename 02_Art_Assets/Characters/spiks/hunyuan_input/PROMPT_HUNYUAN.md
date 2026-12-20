# Hunyuan 3D prompt - Spikslian Lion Champion ("Spiks")

Use with `spiks_front_1024.png`. If the page has an image-to-3D mode with an optional prompt field, paste **Prompt A** (or leave it empty; the image is the main guide). If you use text-to-3D (no image), paste **Prompt B**. The Tencent API rejects a prompt together with an image, so do not send both there.

---

## Prompt A - short (image-to-3D, optional guide)

```
Full-body lion-headed beastman warrior in a neutral A-pose, dark-fantasy stylized realism, game character. Muscular 2.4 m brute, golden-brown lion head with a thick braided mane, battle scars on the chest and shoulders, clawed hands and feet, crimson and antique-gold war harness with leather bracers, a wide armored belt with a lion emblem, a long red-and-gold kilt, lamellar shin guards, and a tufted lion tail. Warm bronze skin, weathered leather, matte metal. Clean silhouette, feet on the ground, arms slightly out from the body, neutral studio light.
```

---

## Prompt B - full (text-to-3D, no image)

```
Full-body 3D game character of a Spikslian lion champion: a huge muscular lion-headed beastman standing upright in a relaxed A-pose, 2.4 metres tall, broad V-shaped torso, heavy shoulders and long powerful arms. His head is a realistic golden-brown lion with a broad muzzle, amber eyes, small round ears and a thick braided mane with gold rings and red gem beads hanging over the shoulders. The body is covered in short golden-tan fur with scars and old claw marks across the chest, back and arms. He wears a war harness of dark leather and antique gold: a wide engraved belt with a round lion-face buckle, layered lamellar arm guards with crimson cloth strips, a long crimson and gold embroidered battle kilt hanging to the knees, and wrapped leather-and-iron shin guards. Clawed hands and clawed feet, a long tail with a dark tuft. Dark-fantasy stylized realism, game-ready proportions, clean readable silhouette, matte PBR materials, neutral white background, front view, neutral studio lighting, no weapon, no text.
```

---

## Negative prompt (if the site has one)

```
weapon, sword, armor helmet, human face, clothes covering the head, cape, wings, extra limbs, extra fingers, two heads, text, watermark, logo, background scenery, blurry, low detail, toy, cartoon, plastic, glossy, cut off legs, sitting, walking pose
```

---

## Optional Chinese prompt (text-to-3D)

```
全身狮头兽人战士，斯皮克西亚狮族冠军，2.4米高，肌肉发达，站姿自然A-pose。金棕色写实狮子头，浓密编辫鬃毛，带金环和红宝石珠饰，琥珀色眼睛，小圆耳。全身金棕色短毛，胸口背部和手臂有旧伤疤。身穿暗色皮革和古金色战争束带：宽雕花腰带配圆形狮面扣，层叠甲片护臂配深红布条，深红与金色刺绣长战裙及膝，皮革铁片绑腿，利爪手脚，长尾巴带深色尾簇。暗黑奇幻写实风格，游戏角色比例，轮廓清晰，哑光PBR材质，纯白背景，正面视图，棚拍中性光，无武器，无文字。
```

---

## Generation tips

- Generate 2-3 times and keep the best one. Look for: both arms fully in frame, clean tail, harness present, no weapon in hand.
- Best input is the front picture only. A second view is allowed, but the back source picture has no head.
- Settings: texture / PBR **on**, low-poly **on** if offered, auto-rig **off**.
- Save the GLB to this folder as `spiks_lion_hunyuan.glb`.
