#!/usr/bin/env python3
"""
Sprint E2 (K2 画风统一):
将主城高曝光度统领立绘「披甲金雕王 (en_goldeneagle)」与「水军统制 (en_waterchief)」
烘焙为与忠义堂主/平辽大元帅一致的细棕线厚涂 Q 版高清透明 PNG（零白边、零封闭白洞、精准脚底对齐）。
"""
import collections
import os
import sys
import numpy as np
from PIL import Image, ImageFilter

PROJ = "/Users/huyi/dk_proj/code_2"
ART_DIR = os.path.join(PROJ, "Assets/Resources/Art")
BRAIN = "/Users/huyi/.gemini/antigravity/brain/84ff084a-2e82-47f8-bb4f-b712483f69b0"


def cutout_white_with_holes(im: Image.Image, white_thresh: int = 236, hole_thresh: int = 247, soft_band: int = 32) -> Image.Image:
    """
    1) 外部泛洪去除纯白背景；
    2) 智能识别被兵器/披风/双腿围合的纯白内洞（高亮度、极低饱和、面积 >= 140px 且不贴近眼睛区域）；
    3) 对所有背景边界做 2px 抗锯齿反预乘去白边（保护甲胄金白高光）。
    """
    rgba = im.convert("RGBA")
    arr = np.array(rgba, dtype=np.float32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    min_c = np.minimum(np.minimum(r, g), b)
    max_c = np.maximum(np.maximum(r, g), b)
    sat = max_c - min_c
    is_bg = (min_c >= white_thresh) & (sat <= 22)

    visited = np.zeros((h, w), dtype=bool)
    q = collections.deque()
    for x in range(w):
        if is_bg[0, x]:
            visited[0, x] = True
            q.append((0, x))
        if is_bg[h - 1, x]:
            visited[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if is_bg[y, 0] and not visited[y, 0]:
            visited[y, 0] = True
            q.append((y, 0))
        if is_bg[y, w - 1] and not visited[y, w - 1]:
            visited[y, w - 1] = True
            q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and is_bg[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    # 检测被兵器/披风/手臂围合的纯白内洞（如三叉戟与衣袖之间、披风下摆内侧等）
    pure_white = (min_c >= hole_thresh) & (sat <= 12) & (~visited)
    hole_seen = np.zeros((h, w), dtype=bool)
    ys, xs = np.where(pure_white)
    for y0, x0 in zip(ys.tolist(), xs.tolist()):
        if hole_seen[y0, x0]:
            continue
        comp = []
        hq = collections.deque([(y0, x0)])
        hole_seen[y0, x0] = True
        while hq:
            cy, cx = hq.popleft()
            comp.append((cy, cx))
            for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
                if 0 <= ny < h and 0 <= nx < w and not hole_seen[ny, nx] and pure_white[ny, nx]:
                    hole_seen[ny, nx] = True
                    hq.append((ny, nx))
        # 只移除面积足够大的纯白围合区（>= 160 px），保护眼睛高光/甲片反光
        if len(comp) >= 160:
            for cy, cx in comp:
                visited[cy, cx] = True

    bg_img = Image.fromarray((visited.astype(np.uint8) * 255), mode="L")
    fringe = (np.array(bg_img.filter(ImageFilter.MaxFilter(5))) > 0) & (~visited)

    alpha = np.where(visited, 0.0, 255.0).astype(np.float32)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    fringe_white = np.clip((lum - (white_thresh - soft_band)) / float(soft_band), 0.0, 1.0) * np.clip(1.0 - sat / 38.0, 0.0, 1.0)
    alpha = np.where(fringe, (1.0 - fringe_white) * 255.0, alpha)

    a_norm = alpha / 255.0
    semi = fringe & (a_norm > 0.02) & (a_norm < 0.99)
    rgb = arr[:, :, :3].copy()
    for c in range(3):
        unmix = np.clip((rgb[:, :, c] - (1.0 - a_norm) * 255.0) / np.maximum(a_norm, 0.12), 0.0, 255.0)
        rgb[:, :, c] = np.where(semi, unmix, rgb[:, :, c])

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, :3] = np.round(rgb).astype(np.uint8)
    out[:, :, 3] = np.round(np.clip(alpha, 0.0, 255.0)).astype(np.uint8)
    return Image.fromarray(out, mode="RGBA")


def bake_boss(raw_path: str, out_name: str, target_max_h: int = 680, bottom_pad: int = 8) -> Image.Image:
    im = Image.open(raw_path)
    cut = cutout_white_with_holes(im)
    a = np.array(cut)[:, :, 3]
    ys, xs = np.where(a > 18)
    x0, x1 = max(0, int(xs.min()) - 4), min(cut.width, int(xs.max()) + 5)
    y0, y1 = max(0, int(ys.min()) - 4), min(cut.height, int(ys.max()) + 5)
    tight = cut.crop((x0, y0, x1, y1))

    scale = min(1.0, target_max_h / float(tight.height))
    nw = max(1, int(round(tight.width * scale)))
    nh = max(1, int(round(tight.height * scale)))
    resized = tight.resize((nw, nh), Image.Resampling.LANCZOS)

    pad_x = 12
    pad_top = 12
    cw = nw + pad_x * 2
    ch = nh + pad_top + bottom_pad
    canvas = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    canvas.paste(resized, (pad_x, pad_top), resized)

    out_path = os.path.join(ART_DIR, out_name)
    canvas.save(out_path, "PNG", optimize=True)
    print(f"[baked K2 boss] {out_name} -> {canvas.size} (tight={tight.size})")
    return canvas


def main():
    eagle_src = os.path.join(BRAIN, "armored_golden_war_eagle_boss_1797038269650.jpg")
    water_src = os.path.join(BRAIN, "song_naval_commander_boss_1797038278587.jpg")

    eagle = bake_boss(eagle_src, "en_goldeneagle.png", target_max_h=660, bottom_pad=8)
    water = bake_boss(water_src, "en_waterchief.png", target_max_h=680, bottom_pad=8)

    # 生成双底色（深靛夜色 + 晴空蓝）抠图质检图供肉眼验收
    preview = Image.new("RGB", (1440, 740), (24, 38, 56))
    for i, (spr, bg) in enumerate([
        (eagle, (24, 38, 56)),
        (eagle, (152, 206, 224)),
        (water, (24, 38, 56)),
        (water, (152, 206, 224)),
    ]):
        cell = Image.new("RGBA", (360, 740), bg + (255,))
        sc = min(330 / spr.width, 660 / spr.height)
        sp = spr.resize((int(spr.width * sc), int(spr.height * sc)), Image.Resampling.LANCZOS)
        cell.alpha_composite(sp, ((360 - sp.width) // 2, (740 - sp.height) // 2))
        preview.paste(cell.convert("RGB"), (i * 360, 0))

    prev_path = os.path.join(BRAIN, "scratch/e2_k2_cutout_check.png")
    os.makedirs(os.path.dirname(prev_path), exist_ok=True)
    preview.save(prev_path, "PNG")
    print(f"[check sheet] {prev_path}")


if __name__ == "__main__":
    main()
