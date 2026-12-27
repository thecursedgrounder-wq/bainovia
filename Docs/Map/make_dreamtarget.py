"""
Bainovia Night-Map Dreamtarget v2 builder (free tooling only: Pillow + numpy).

Takes the new 5v5 map picture (Docs/Map/images/map_final.png) and grades it to
the Dreamloop storm-night mood (dreamloop_target_small.jpg): steel-blue moonlit
snow on the blue half, dusky amber sand on the red half, glowing cyan crystals,
warm ember pools, mint-teal + violet aurora ribbons over the top band, snowfall,
storm-blue vignette. Output: .dream-loop/target.png (1536x1536).

Usage:  python Docs/Map/make_dreamtarget.py
"""
import os
import math
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Docs", "Map", "images", "map_final.png")
OUT = os.path.join(ROOT, ".dream-loop", "target.png")
OUT_SIZE = 1536
SEED = 20261226


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0 + 1e-8), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def blur(arr, radius):
    """Gaussian blur of a float HxW or HxWx3 array in 0..1 via Pillow."""
    u8 = np.clip(arr * 255.0, 0, 255).astype(np.uint8)
    if u8.ndim == 2:
        im = Image.fromarray(u8, "L").filter(ImageFilter.GaussianBlur(radius))
        return np.asarray(im).astype(np.float32) / 255.0
    im = Image.fromarray(u8, "RGB").filter(ImageFilter.GaussianBlur(radius))
    return np.asarray(im).astype(np.float32) / 255.0


def value_noise_1d(n, cells, rng):
    """Smooth 1D value noise in 0..1, n samples."""
    g = rng.random(cells + 2).astype(np.float32)
    x = np.linspace(0, cells, n, endpoint=False, dtype=np.float32)
    i = x.astype(np.int32)
    f = x - i
    f = f * f * (3 - 2 * f)
    return g[i] * (1 - f) + g[i + 1] * f


def grade():
    rng = np.random.default_rng(SEED)
    src = Image.open(SRC).convert("RGB").resize((OUT_SIZE, OUT_SIZE), Image.Resampling.LANCZOS)
    a = np.asarray(src).astype(np.float32) / 255.0
    h, w, _ = a.shape
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / (w - 1)
    v = yy / (h - 1)

    # ---- classification -------------------------------------------------
    # warm side: sand, terracotta ridges, fire; everything else = snow/ice/
    # water/pines (cool). Soft mask keeps the river bank transition smooth.
    warm = smoothstep(0.02, 0.12, r - b)
    fire = (
        smoothstep(0.80, 0.97, r)
        * smoothstep(0.50, 0.22, b)
        * smoothstep(0.06, 0.22, r - g)
    )
    fire = np.clip(fire * 1.6, 0.0, 1.0)

    # ---- cold grade: steel-blue moonlit snow ----------------------------
    # gradient map of luminance: deep blue shadow -> steel mid -> cool high.
    c_shadow = np.array([0.085, 0.115, 0.180], np.float32)
    c_mid = np.array([0.335, 0.405, 0.545], np.float32)
    c_high = np.array([0.640, 0.730, 0.880], np.float32)
    t = np.clip((lum - 0.30) / 0.70, 0.0, 1.0)
    t = smoothstep(0.0, 1.0, t)
    grad = np.where(
        t[..., None] < 0.5,
        c_shadow + (c_mid - c_shadow) * (t[..., None] * 2.0),
        c_mid + (c_high - c_mid) * ((t[..., None] - 0.5) * 2.0),
    )
    # keep local hue detail (water blue, pine teal, crystal cyan) as a tint
    hue_keep = a * (0.30 / np.maximum(lum[..., None], 0.08))
    hue_keep = hue_keep * (np.array([0.62, 0.74, 0.96], np.float32) * 1.0)
    cool = grad * 0.78 + hue_keep * 0.30

    # ---- warm grade: dusky amber-night sand -----------------------------
    warm_base = a * np.array([0.68, 0.54, 0.44], np.float32)
    amber = np.array([0.95, 0.76, 0.52], np.float32)
    warm_hi = grad.sum(axis=-1, keepdims=True) * 0.20  # little lift in high sunlit sand
    warmg = warm_base + amber * warm_hi
    out = cool * (1.0 - warm[..., None]) + warmg * warm[..., None]

    # ---- ember pools: campfires, braziers, fire pit cracks --------------
    ember_core = fire[..., None] * np.array([1.25, 0.72, 0.30], np.float32) * 0.95
    ember_halo = blur(fire, 9.0)[..., None] * np.array([1.00, 0.55, 0.22], np.float32) * 0.85
    ember_halo2 = blur(fire, 34.0)[..., None] * np.array([0.85, 0.42, 0.16], np.float32) * 0.75
    out = out + ember_halo2 + ember_halo + ember_core

    # ---- cyan crystals / ice shards / hot springs ------------------------
    cyan = (
        smoothstep(0.22, 0.48, b - r)
        * smoothstep(0.42, 0.72, lum)
        * smoothstep(0.03, 0.16, g - r * 0.72)
    )
    cyan = np.clip(cyan, 0.0, 1.0)
    crys_core = cyan[..., None] * np.array([0.42, 0.80, 1.00], np.float32) * 0.30
    crys_halo = blur(cyan, 7.0)[..., None] * np.array([0.25, 0.62, 0.95], np.float32) * 0.40
    out = out + crys_core + crys_halo

    # ---- storm-night sky wash over the top band -------------------------
    top = 1.0 - smoothstep(0.02, 0.30, v)
    out = out * (1.0 - 0.30 * top[..., None]) + np.array([0.050, 0.105, 0.150], np.float32) * (0.45 * top[..., None])

    # ---- aurora ribbons (mint-teal + violet), clumpy, not barcode --------
    # Curtains: a few large clumps per colour (6-9 noise cells), each clump
    # made of 2-3 soft folds that lean with height (no regular vertical bars).
    x = np.arange(w, dtype=np.float32)
    ucol = u.mean(axis=0)
    clump_teal = smoothstep(0.08, 0.50, value_noise_1d(w, 5, rng)) * (0.22 + 0.78 * (1.0 - smoothstep(0.62, 0.80, ucol)))
    clump_violet = smoothstep(0.12, 0.55, value_noise_1d(w, 4, rng)) * (0.30 + 0.70 * (1.0 - smoothstep(0.78, 0.97, ucol)))
    sway = (value_noise_1d(w, 4, rng) - 0.5) * 0.050 + 0.016 * np.sin(x / w * math.tau * 1.5 + 0.4)
    lean = 0.055 * np.sin(v * math.tau * 0.85 + 1.1) + 0.025 * np.sin(v * math.tau * 1.9 + 0.3)
    xs = (u * w + lean * w) % w
    fold_t = 0.68 + 0.32 * np.sin(xs / w * math.tau * 11.0 + 5.5 * np.sin(v * math.tau * 0.7 + 0.5) + value_noise_1d(w, 4, rng)[None, :])
    fold_v = 0.68 + 0.32 * np.sin(xs / w * math.tau * 8.0 - 4.5 * np.sin(v * math.tau * 0.8 + 1.9) + 2.4)
    # teal curtain hugging the top; sharper upper edge, feathered lower tail
    yc = 0.034 + sway + 0.010 * np.sin(x / w * math.tau * 3.0)
    dv = v - yc[None, :]
    band = np.exp(-(dv / np.where(dv > 0, 0.070, 0.022)) ** 2)
    band2 = np.exp(-((v - 0.108 - sway[None, :] * 1.8) / 0.052) ** 2) * 0.55
    it = (band * fold_t + band2 * fold_v) * clump_teal[None, :] * (1.0 - smoothstep(0.24, 0.44, v))
    it = np.clip(it, 0.0, 1.6)
    teal = np.array([0.18, 0.90, 0.69], np.float32)
    violet = np.array([0.54, 0.40, 1.00], np.float32)
    yv = 0.100 + 0.6 * sway - 0.020 * np.sin(x / w * math.tau * 2.0 + 1.7) + 0.028 * (clump_violet - 0.5)
    band_v = np.exp(-((v - yv[None, :]) / 0.046) ** 2)
    iv = (band_v * fold_v + 0.35 * np.exp(-((v - 0.150 - 0.5 * sway[None, :]) / 0.050) ** 2) * fold_t) * clump_violet[None, :] * (1.0 - smoothstep(0.26, 0.45, v)) * 0.72
    iv = np.clip(iv, 0.0, 1.2)

    # faint teal wash across the whole top band so the far edge reads as sky glow
    wash = (1.0 - smoothstep(0.0, 0.30, v)) * 0.085
    aur = teal * (it[..., None] * 0.62 + wash[..., None]) + violet * (iv[..., None] * 0.52)
    hot = np.clip(it * 1.32 - 0.80, 0.0, 1.0)[..., None] * np.array([0.55, 0.92, 0.86], np.float32) * 0.9
    aur = aur + hot
    # screen blend so the aurora lifts the far map without erasing it
    out = 1.0 - (1.0 - np.clip(out, 0.0, 1.0)) * (1.0 - np.clip(aur, 0.0, 0.92))

    # ---- snowfall --------------------------------------------------------
    snow = np.zeros((h, w), np.float32)
    n = 1100
    sx = rng.uniform(0, w - 1, n)
    sy = rng.uniform(0, h - 1, n)
    for i in range(n):
        rad = int(rng.integers(1, 4))
        cx, cy = int(sx[i]), int(sy[i])
        stretch = int(rng.integers(0, 4))
        amp = float(rng.uniform(0.18, 0.58))
        x0, x1 = max(0, cx - rad - stretch), min(w, cx + rad + stretch + 1)
        y0, y1 = max(0, cy - rad), min(h, cy + rad + 1)
        if x0 >= x1 or y0 >= y1:
            continue
        gy, gx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        d2 = ((gx - cx) / (rad + stretch * 0.9 + 0.01)) ** 2 + ((gy - cy) / rad) ** 2
        snow[y0:y1, x0:x1] = np.maximum(snow[y0:y1, x0:x1], np.exp(-d2 * 1.8) * amp)
    out = 1.0 - (1.0 - np.clip(out, 0.0, 1.0)) * (1.0 - snow[..., None] * np.array([0.86, 0.92, 1.0], np.float32) * 0.85)

    # ---- storm-blue vignette --------------------------------------------
    dx = (u - 0.5) * 2.0
    dy = (v - 0.5) * 2.0
    rad = np.sqrt(dx * dx + dy * dy) / 1.414
    vig = smoothstep(0.55, 1.02, rad)
    sky = np.array([0.060, 0.090, 0.150], np.float32)
    out = out * (1.0 - 0.42 * vig[..., None]) + sky * (0.42 * vig[..., None])

    # ---- calibrate to the night-target frame mean ------------------------
    target = np.array([100.5, 119.5, 140.0], np.float32) / 255.0
    out = np.clip(out, 0.0, 1.0)
    for _ in range(6):
        m = out.reshape(-1, 3).mean(axis=0)
        out = np.clip(out * (target / m), 0.0, 1.0)
    return out


def main():
    out = grade()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    im = Image.fromarray(np.clip(out * 255.0 + 0.5, 0, 255).astype(np.uint8), "RGB")
    im.save(OUT, optimize=True)

    # quick metric print
    s = im.resize((160, 90))
    px = list(s.get_flattened_data()) if hasattr(s, "get_flattened_data") else list(s.getdata())
    n = len(px)
    r = sum(p[0] for p in px) / n
    g = sum(p[1] for p in px) / n
    b = sum(p[2] for p in px) / n
    lum = 0.2126 * r + 0.7152 * g + 0.0722 * b
    dark = sum(1 for p in px if (0.2126 * p[0] + 0.7152 * p[1] + 0.0722 * p[2]) < 24) / n
    warm = sum(1 for p in px if p[0] >= 180 and p[0] - p[2] >= 40) / n
    cyan = sum(1 for p in px if p[1] > p[0] + 18 and p[2] > p[0] + 25) / n
    sd = (sum((0.2126 * p[0] + 0.7152 * p[1] + 0.0722 * p[2] - lum) ** 2 for p in px) / n) ** 0.5
    top = im.crop((0, 0, im.size[0], int(im.size[1] * 0.30))).resize((160, 45))
    tp = list(top.get_flattened_data()) if hasattr(top, "get_flattened_data") else list(top.getdata())
    tr = sum(p[0] for p in tp) / len(tp)
    tg = sum(p[1] for p in tp) / len(tp)
    tb = sum(p[2] for p in tp) / len(tp)
    maxg = max(p[1] for p in tp)
    print(f"saved {OUT} {im.size}")
    print(f"mean=({r:.1f},{g:.1f},{b:.1f}) lum={lum:.1f} dark<24={dark:.3f} warm={warm:.3f} cyan={cyan:.3f} sd={sd:.1f}")
    print(f"top30% band mean=({tr:.1f},{tg:.1f},{tb:.1f}) maxG={maxg}")


if __name__ == "__main__":
    main()
