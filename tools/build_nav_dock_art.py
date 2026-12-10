"""Bake flagship Song-dynasty gilded bottom navigation dock art kit for code_2.

Inputs (Vertex AI painted masters):
  - raw_nav_dock.png      -> Assets/Resources/Art/ui/nav_dock_bg.png      (1080x180)
  - raw_nav_pedestal.png  -> Assets/Resources/Art/ui/nav_pedestal_on.png  (300x232)

4x supersampled precision companion assets:
  - Assets/Resources/Art/ui/nav_divider.png   (16x112)
  - Assets/Resources/Art/ui/nav_shimmer.png   (160x220)
  - Assets/Resources/Art/ui/nav_diamond.png   (32x32)
"""
import os
import sys
import collections
import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCRATCH = sys.argv[1] if len(sys.argv) > 1 else os.environ.get("NAV_ART_SRC", os.path.join(ROOT, "tmp", "nav_art"))
OUT_UI = os.path.join(ROOT, "Assets", "Resources", "Art", "ui")


def cutout_white_bg(im: Image.Image, white_thresh: int = 238, soft_band: int = 28) -> Image.Image:
    """Exterior flood-fill matte + alpha-unpremultiply defringe (preserves bright gold highlights inside)."""
    rgba = im.convert("RGBA")
    arr = np.array(rgba, dtype=np.float32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    # A pixel is exterior-white candidate if very bright and nearly achromatic
    min_c = np.minimum(np.minimum(r, g), b)
    max_c = np.maximum(np.maximum(r, g), b)
    is_bg_cand = (min_c >= white_thresh) & ((max_c - min_c) <= 18)

    visited = np.zeros((h, w), dtype=bool)
    q = collections.deque()
    for x in range(w):
        if is_bg_cand[0, x]:
            visited[0, x] = True
            q.append((0, x))
        if is_bg_cand[h - 1, x]:
            visited[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if is_bg_cand[y, 0] and not visited[y, 0]:
            visited[y, 0] = True
            q.append((y, 0))
        if is_bg_cand[y, w - 1] and not visited[y, w - 1]:
            visited[y, w - 1] = True
            q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and is_bg_cand[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    # Dilate exterior mask by 2px to find the anti-aliased fringe band touching background
    bg_img = Image.fromarray((visited.astype(np.uint8) * 255), mode="L")
    fringe = (np.array(bg_img.filter(ImageFilter.MaxFilter(5))) > 0) & (~visited)

    alpha = np.where(visited, 0.0, 255.0).astype(np.float32)
    # Soft feather & color unmix ONLY on fringe pixels touching exterior white
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    sat = max_c - min_c
    # On fringe pixels, high luminance & low saturation means white background mix
    fringe_white = np.clip((lum - (white_thresh - soft_band)) / float(soft_band), 0.0, 1.0) * np.clip(1.0 - sat / 36.0, 0.0, 1.0)
    alpha = np.where(fringe, (1.0 - fringe_white) * 255.0, alpha)

    # Un-premultiply white halo on semi-transparent fringe
    a_norm = alpha / 255.0
    semi = fringe & (a_norm > 0.02) & (a_norm < 0.99)
    rgb = arr[:, :, :3].copy()
    for c in range(3):
        unmix = np.clip((rgb[:, :, c] - (1.0 - a_norm) * 255.0) / np.maximum(a_norm, 0.08), 0.0, 255.0)
        rgb[:, :, c] = np.where(semi, unmix, rgb[:, :, c])

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, :3] = np.round(rgb).astype(np.uint8)
    out[:, :, 3] = np.round(np.clip(alpha, 0.0, 255.0)).astype(np.uint8)
    return Image.fromarray(out, mode="RGBA")


def crop_alpha(im: Image.Image, pad: int = 2) -> Image.Image:
    a = np.array(im)[:, :, 3]
    ys, xs = np.where(a > 12)
    y0, y1 = max(0, int(ys.min()) - pad), min(im.height, int(ys.max()) + pad + 1)
    x0, x1 = max(0, int(xs.min()) - pad), min(im.width, int(xs.max()) + pad + 1)
    return im.crop((x0, y0, x1, y1))


def mirror_symmetry(im: Image.Image) -> Image.Image:
    """Enforce exact left-right mirror symmetry by blending/mirroring left half to right half."""
    w, h = im.size
    half = w // 2
    left = im.crop((0, 0, half, h))
    right_mir = left.transpose(Image.FLIP_LEFT_RIGHT)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(left, (0, 0))
    out.paste(right_mir, (w - half, 0))
    if w % 2 == 1:
        mid = im.crop((half, 0, half + 1, h))
        out.paste(mid, (half, 0))
    return out


def warm_gold_border(im: Image.Image) -> Image.Image:
    """Gently harmonize pale champagne gold metalwork on pedestal toward antique bronze-gold of dock."""
    arr = np.array(im, dtype=np.float32)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    # Gold pixels have R >= G > B (warm) while blue/jade enamel has B >= R or G > R + 8
    is_gold = (a > 20) & (r >= b + 12) & (g >= b + 6) & (r >= g - 6)
    # Warm shift: subtle rich amber boost without clipping highlights
    r2 = np.where(is_gold, np.clip(r * 1.03 + 4.0, 0, 255), r)
    g2 = np.where(is_gold, np.clip(g * 0.96, 0, 255), g)
    b2 = np.where(is_gold, np.clip(b * 0.78, 0, 255), b)
    out = np.stack([r2, g2, b2, a], axis=-1)
    return Image.fromarray(np.round(out).astype(np.uint8), mode="RGBA")


def bake_dock():
    raw = Image.open(os.path.join(SCRATCH, "raw_nav_dock.png"))
    cut = crop_alpha(cutout_white_bg(raw), pad=0)
    sym = mirror_symmetry(cut)
    # Target exact 1080 wide, keep sleek architectural height ~180px
    target_w, target_h = 1080, 180
    # Slight trim of bottom 2px edge if any residual shadow, resize with Lanczos
    final = sym.resize((target_w, target_h), Image.Resampling.LANCZOS)
    p = os.path.join(OUT_UI, "nav_dock_bg.png")
    final.save(p, optimize=True)
    print(f"Baked {p}: {final.size} ({os.path.getsize(p)//1024} KB)")


def bake_pedestal():
    raw = Image.open(os.path.join(SCRATCH, "raw_nav_pedestal_wide.png"))
    cut = crop_alpha(cutout_white_bg(raw), pad=2)
    sym = mirror_symmetry(cut)
    nw, nh = sym.size
    print(f"Pedestal wide cropped natural size: {nw}x{nh} (aspect={nw/nh:.3f})")
    target_w = 304
    target_h = int(round(target_w * nh / nw))
    final = sym.resize((target_w, target_h), Image.Resampling.LANCZOS)
    p = os.path.join(OUT_UI, "nav_pedestal_on.png")
    final.save(p, optimize=True)
    print(f"Baked {p}: {final.size} ({os.path.getsize(p)//1024} KB)")


def bake_divider():
    """4x supersampled sculpted antique-gold + recessed-ink vertical slot separator (16x112)."""
    ss = 4
    w, h = 16 * ss, 112 * ss
    y = np.linspace(-1.0, 1.0, h, dtype=np.float32)[:, None]
    x = np.linspace(-1.0, 1.0, w, dtype=np.float32)[None, :]
    # Vertical taper: full opacity in middle 55%, smooth cubic fade to 0 at top & bottom
    vtap = np.clip(1.0 - np.maximum(0.0, (np.abs(y) - 0.35) / 0.65) ** 2, 0.0, 1.0)
    # Left dark recessed groove + center antique-gold filament + subtle right specular catchlight
    groove = np.exp(-((x + 0.16) / 0.24) ** 2)
    gold = np.exp(-((x - 0.05) / 0.14) ** 2)
    # Tiny diamond bead at vertical midpoint
    d_mid = np.abs(x - 0.05) * 4.5 + np.abs(y) * 14.0
    bead = np.clip(1.0 - d_mid, 0.0, 1.0)

    r = np.clip(10.0 * groove + 226.0 * gold + 255.0 * bead, 0, 255)
    g = np.clip(18.0 * groove + 184.0 * gold + 236.0 * bead, 0, 255)
    b = np.clip(28.0 * groove + 102.0 * gold + 174.0 * bead, 0, 255)
    a = np.clip((0.52 * groove + 0.56 * gold + 0.85 * bead) * vtap * 255.0, 0, 255)

    out = np.stack([r, g, b, a], axis=-1).astype(np.uint8)
    im = Image.fromarray(out, mode="RGBA").resize((16, 112), Image.Resampling.LANCZOS)
    p = os.path.join(OUT_UI, "nav_divider.png")
    im.save(p, optimize=True)
    print(f"Baked {p}: {im.size} ({os.path.getsize(p)} B)")


def bake_shimmer():
    """4x supersampled diagonal warm champagne-gold specular sheen band (160x220)."""
    w, h = 160, 220
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    xn = (x / (w - 1)) * 2.0 - 1.0
    yn = (y / (h - 1)) * 2.0 - 1.0
    # 28-deg diagonal band
    d = xn * 0.88 + yn * 0.46
    core = np.exp(-((d) / 0.22) ** 2)
    sub = 0.42 * np.exp(-((d - 0.34) / 0.10) ** 2)
    # Smooth radial edge fade so shimmer never reveals a hard rectangle edge
    edge_y = np.clip(1.0 - (np.abs(yn) ** 4), 0.0, 1.0)
    edge_x = np.clip(1.0 - (np.abs(xn) ** 4), 0.0, 1.0)
    intensity = np.clip((core + sub) * edge_y * edge_x, 0.0, 1.0)

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, 0] = 255
    out[:, :, 1] = 244
    out[:, :, 2] = 204
    out[:, :, 3] = np.round(intensity * 195.0).astype(np.uint8)
    im = Image.fromarray(out, mode="RGBA")
    p = os.path.join(OUT_UI, "nav_shimmer.png")
    im.save(p, optimize=True)
    print(f"Baked {p}: {im.size} ({os.path.getsize(p)} B)")


def bake_diamond():
    """4x supersampled gleaming antique-gold + cyan-jade rhombic anchor gem (32x32)."""
    ss = 4
    n = 32 * ss
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    u = (x - (n - 1) * 0.5) / (n * 0.40)
    v = (y - (n - 1) * 0.5) / (n * 0.26)
    d = np.abs(u) + np.abs(v)

    # Crisp dark rim -> warm gold bevel -> bright champagne specular core
    out_a = np.clip((1.06 - d) * 14.0, 0.0, 1.0)
    gold_m = np.clip((0.92 - d) * 14.0, 0.0, 1.0)
    core_m = np.clip((0.52 - d) * 12.0, 0.0, 1.0)

    r = 24 * (1 - gold_m) + (235 - 35 * v) * gold_m * (1 - core_m) + 255 * core_m
    g = 16 * (1 - gold_m) + (188 - 32 * v) * gold_m * (1 - core_m) + 248 * core_m
    b = 10 * (1 - gold_m) + (92 - 20 * v) * gold_m * (1 - core_m) + 210 * core_m
    out = np.stack([np.clip(r, 0, 255), np.clip(g, 0, 255), np.clip(b, 0, 255), out_a * 255.0], axis=-1).astype(np.uint8)
    im = Image.fromarray(out, mode="RGBA").resize((32, 32), Image.Resampling.LANCZOS)
    p = os.path.join(OUT_UI, "nav_diamond.png")
    im.save(p, optimize=True)
    print(f"Baked {p}: {im.size} ({os.path.getsize(p)} B)")


if __name__ == "__main__":
    bake_dock()
    bake_pedestal()
    bake_divider()
    bake_shimmer()
    bake_diamond()
