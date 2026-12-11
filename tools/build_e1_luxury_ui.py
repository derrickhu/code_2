#!/usr/bin/env python3
"""
Sprint E1「UI 精细度与活景动效大跃迁」高定资产精密烘焙管线：
  1. Assets/Resources/Art/ui/dark.png               (256x256, 9-slice 48) — 宋风玄靛云锦雕金底板
  2. Assets/Resources/Art/ui/lord_drawer_panel.png  (320x320, 9-slice 68) — 宋风温润宣纸雕金百宝匣抽屉
  3. Assets/Resources/Art/ui/gacha_dock_gold.png    (256x256, 9-slice 56) — 皇室霁蓝雕金龙云招募坞
  4. Assets/Resources/Art/ui/gacha_dock_purple.png  (256x256, 9-slice 56) — 星宿紫金星云寻宝祭坛坞
  5. Assets/Resources/Art/ui/modal_well.png         (256x256, 9-slice 44) — 温润宣纸青铜内凹托盘（告别扁平素灰）
  6. Assets/Resources/Art/ui/forge_card.png         (256x256, 9-slice 44) — 浮雕石纹百宝空槽（带淡雅宋风祥云印记）
  7. Assets/Resources/Art/ui/eqcard_{green,blue,purple,orange,red}.png (200x172) — 五阶精雕装备专框升级
  8. Assets/Resources/Art/ui_crit_burst.png         (256x256) — 双层炽金烈焰暴击星芒
  9. Assets/Resources/Art/lord_songjiang.png        (532x726) — 统一单主美线稿与厚涂质感的忠义堂主宋江立绘

同时输出暗底质量自检拼板到 /tmp/e1_baked_preview.png 供肉眼验收。
"""
import collections
import glob
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_ART = os.path.join(ROOT, "Assets", "Resources", "Art")
OUT_UI = os.path.join(OUT_ART, "ui")
BRAIN_DIR = sys.argv[1] if len(sys.argv) > 1 else "/Users/huyi/.gemini/antigravity/brain/84ff084a-2e82-47f8-bb4f-b712483f69b0"


def find_latest(prefix: str) -> str:
    hits = sorted(glob.glob(os.path.join(BRAIN_DIR, prefix + "*")))
    if not hits:
        raise FileNotFoundError(f"找不到素材: {prefix}* in {BRAIN_DIR}")
    return hits[-1]


def cutout_white_bg(im: Image.Image, white_thresh: int = 236, soft_band: int = 30) -> Image.Image:
    """外部泛洪去纯白底 + 半透明边缘反预乘去白边（保护画面内部亮金/亮白高光）。"""
    rgba = im.convert("RGBA")
    arr = np.array(rgba, dtype=np.float32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    min_c = np.minimum(np.minimum(r, g), b)
    max_c = np.maximum(np.maximum(r, g), b)
    is_bg = (min_c >= white_thresh) & ((max_c - min_c) <= 22)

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

    bg_img = Image.fromarray((visited.astype(np.uint8) * 255), mode="L")
    fringe = (np.array(bg_img.filter(ImageFilter.MaxFilter(5))) > 0) & (~visited)

    alpha = np.where(visited, 0.0, 255.0).astype(np.float32)
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    sat = max_c - min_c
    fringe_white = np.clip((lum - (white_thresh - soft_band)) / float(soft_band), 0.0, 1.0) * np.clip(1.0 - sat / 38.0, 0.0, 1.0)
    alpha = np.where(fringe, (1.0 - fringe_white) * 255.0, alpha)

    a_norm = alpha / 255.0
    semi = fringe & (a_norm > 0.02) & (a_norm < 0.99)
    rgb = arr[:, :, :3].copy()
    for c in range(3):
        unmix = np.clip((rgb[:, :, c] - (1.0 - a_norm) * 255.0) / np.maximum(a_norm, 0.10), 0.0, 255.0)
        rgb[:, :, c] = np.where(semi, unmix, rgb[:, :, c])

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, :3] = np.round(rgb).astype(np.uint8)
    out[:, :, 3] = np.round(np.clip(alpha, 0.0, 255.0)).astype(np.uint8)
    return Image.fromarray(out, mode="RGBA")


def crop_alpha(im: Image.Image, pad: int = 2) -> Image.Image:
    a = np.array(im)[:, :, 3]
    ys, xs = np.where(a > 16)
    y0, y1 = max(0, int(ys.min()) - pad), min(im.height, int(ys.max()) + pad + 1)
    x0, x1 = max(0, int(xs.min()) - pad), min(im.width, int(xs.max()) + pad + 1)
    return im.crop((x0, y0, x1, y1))


def mirror_lr(im: Image.Image) -> Image.Image:
    w, h = im.size
    half = w // 2
    left = im.crop((0, 0, half, h))
    right = left.transpose(Image.FLIP_LEFT_RIGHT)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(left, (0, 0))
    out.paste(right, (w - half, 0))
    if w % 2 == 1:
        out.paste(im.crop((half, 0, half + 1, h)), (half, 0))
    return out


def bake_9slice_frame(
    raw_path: str,
    out_path: str,
    size: int,
    border: int,
    center_smooth_strength: float = 0.0,
    center_top_rgb: tuple = None,
    center_bot_rgb: tuple = None,
    homogenize_edges: bool = True,
) -> Image.Image:
    """
    从 AI 手绘 1:1 高定框图精密烘焙零拉伸接缝 9-Slice 贴图：
      - 外部泛洪去白边 + 左右镜像对称（保留 45° 上亮下暗顶光）
      - 精确缩放到 size×size
      - 可选将中段边框横/竖条做均质平滑、避免 9-Slice 拉伸时出现明暗波浪
      - 可选将中心拉伸区柔和过渡为丝滑漆面/宣纸渐变（避免宽扁容器把中段祥云拉变形）
    """
    im = Image.open(raw_path)
    cut = crop_alpha(cutout_white_bg(im), pad=2)
    # 强制严格居中贴合正方形画布
    side = max(cut.width, cut.height)
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.paste(cut, ((side - cut.width) // 2, (side - cut.height) // 2))
    sq = mirror_lr(sq)
    resized = sq.resize((size, size), Image.Resampling.LANCZOS)

    arr = np.array(resized, dtype=np.float32)
    b = border
    if homogenize_edges and size > b * 2 + 8:
        # 顶/底直边中段做轻度水平均值融合，消除 9-slice 水平拉伸时的微弱笔触接缝
        mid_x0, mid_x1 = b + 2, size - b - 2
        for y in range(0, min(b - 4, int(size * 0.14))):
            row_mean = arr[y, mid_x0:mid_x1, :].mean(axis=0, keepdims=True)
            arr[y, mid_x0:mid_x1, :] = arr[y, mid_x0:mid_x1, :] * 0.35 + row_mean * 0.65
        for y in range(max(size - b + 4, int(size * 0.86)), size):
            row_mean = arr[y, mid_x0:mid_x1, :].mean(axis=0, keepdims=True)
            arr[y, mid_x0:mid_x1, :] = arr[y, mid_x0:mid_x1, :] * 0.35 + row_mean * 0.65
        # 左/右直边中段做轻度竖直均值融合
        mid_y0, mid_y1 = b + 2, size - b - 2
        for x in range(0, min(b - 4, int(size * 0.14))):
            col_mean = arr[mid_y0:mid_y1, x, :].mean(axis=0, keepdims=True)
            arr[mid_y0:mid_y1, x, :] = arr[mid_y0:mid_y1, x, :] * 0.35 + col_mean * 0.65
        for x in range(max(size - b + 4, int(size * 0.86)), size):
            col_mean = arr[mid_y0:mid_y1, x, :].mean(axis=0, keepdims=True)
            arr[mid_y0:mid_y1, x, :] = arr[mid_y0:mid_y1, x, :] * 0.35 + col_mean * 0.65

    if center_smooth_strength > 0.0:
        yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
        # 仅对内部可拉伸核心区柔和过渡，100% 保护四角雕花与四边内侧倒角
        margin = float(b) - 4.0
        dist_edge = np.minimum(np.minimum(xx, size - 1 - xx), np.minimum(yy, size - 1 - yy))
        inner_mask = np.clip((dist_edge - (margin * 0.55)) / max(1.0, margin * 0.55), 0.0, 1.0)
        # 避开四个角的云纹（离四角距离太近则权重回落为 0）
        corner_r = float(b) * 1.15
        for cy_c, cx_c in ((0, 0), (0, size - 1), (size - 1, 0), (size - 1, size - 1)):
            cd = np.hypot(xx - cx_c, yy - cy_c)
            inner_mask *= np.clip((cd - corner_r * 0.72) / (corner_r * 0.38), 0.0, 1.0)

        vy = np.clip((yy - b * 0.5) / max(1.0, size - b), 0.0, 1.0)
        if center_top_rgb is None or center_bot_rgb is None:
            core = arr[b:size - b, b:size - b, :3]
            c_top = np.median(core[: max(8, core.shape[0] // 4), :, :], axis=(0, 1))
            c_bot = np.median(core[-max(8, core.shape[0] // 4) :, :, :], axis=(0, 1))
        else:
            c_top = np.array(center_top_rgb, dtype=np.float32)
            c_bot = np.array(center_bot_rgb, dtype=np.float32)
        grad = c_top * (1.0 - vy)[..., None] + c_bot * vy[..., None]
        w_blend = (inner_mask * center_smooth_strength)[..., None]
        arr[:, :, :3] = arr[:, :, :3] * (1.0 - w_blend) + grad * w_blend

    out = Image.fromarray(np.round(np.clip(arr, 0, 255)).astype(np.uint8), mode="RGBA")
    out.save(out_path, "PNG")
    print(f"[baked 9-slice] {os.path.basename(out_path)} -> {out.size}")
    return out


def sd_rrect(x, y, cx, cy, hw, hh, r):
    qx = np.abs(x - cx) - (hw - r)
    qy = np.abs(y - cy) - (hh - r)
    return np.hypot(np.maximum(qx, 0.0), np.maximum(qy, 0.0)) + np.minimum(np.maximum(qx, qy), 0.0) - r


def aa_cov(sd, w=1.15):
    return np.clip(0.5 - sd / w, 0.0, 1.0)


def over(dst, rgb, alpha):
    a = alpha[..., None]
    out_a = a + dst[..., 3:4] / 255.0 * (1.0 - a)
    safe = np.maximum(out_a, 1e-6)
    out_rgb = (rgb * a + dst[..., :3] * (dst[..., 3:4] / 255.0) * (1.0 - a)) / safe
    res = np.empty_like(dst)
    res[..., :3] = np.where(out_a > 1e-5, out_rgb, 0.0)
    res[..., 3:4] = out_a * 255.0
    return res


def hex_rgb(h):
    h = h.lstrip("#")
    return np.array([int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)], dtype=np.float32)


def bake_modal_well_and_forge_card():
    """
    4×超采烘焙温润宣纸青铜内凹托盘（modal_well.png）与浮雕雕花百宝空槽（forge_card.png），
    彻底根除「扁平素色圆角框」网页表单观感！
    """
    # 1. modal_well.png (256x256, 9-slice 44)
    size, SS = 256, 4
    W = H = size * SS
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    cx = cy = W * 0.5
    pad = 3.0 * SS
    hw = hh = W * 0.5 - pad
    rad = 22.0 * SS
    canvas = np.zeros((H, W, 4), dtype=np.float32)

    sd_out = sd_rrect(xx, yy, cx, cy, hw, hh, rad)
    a_out = aa_cov(sd_out, 1.3)
    vy = np.clip((yy - (cy - hh)) / (2.0 * hh), 0.0, 1.0)

    # 外围微妙高光槽沿（上暗青铜线、下暖象牙反光，营造真凹槽立体感）
    rim_top = hex_rgb("A6977E")
    rim_bot = hex_rgb("FAF6EC")
    rim_rgb = rim_top * (1.0 - vy)[..., None] + rim_bot * vy[..., None]
    canvas = over(canvas, rim_rgb, a_out)

    # 内凹深宣纸底面 + 细微丝麻纹理（零噪点颗粒、高雅温润）
    sd_in = sd_out + 3.2 * SS
    a_in = aa_cov(sd_in, 1.3)
    paper_top = hex_rgb("DFD4BE")
    paper_bot = hex_rgb("EAE2CF")
    paper = paper_top * (1.0 - vy)[..., None] + paper_bot * vy[..., None]
    # 极细微宋代宣纸暗纹（正弦交叉微纤维，不抢图标风头）
    grain = (np.sin(xx * 0.055) * np.sin(yy * 0.055) * 0.5 + np.sin((xx + yy) * 0.025) * 0.5) * 2.2
    paper = np.clip(paper + grain[..., None], 0, 255)

    # 顶边与四边柔和内凹接触阴影（AO）
    top_ao = np.exp(-np.maximum(0.0, yy - (cy - hh + 3.2 * SS)) / (11.0 * SS)) * 0.14
    edge_ao = np.clip((sd_in + 12.0 * SS) / (12.0 * SS), 0.0, 1.0) * 0.09
    paper = paper * (1.0 - top_ao - edge_ao)[..., None]
    canvas = over(canvas, paper, a_in)

    # 极纤细暖金内勾线（距边 6px）
    sd_wire = np.abs(sd_in + 4.5 * SS) - 0.85 * SS
    canvas = over(canvas, hex_rgb("C7B694"), aa_cov(sd_wire, 1.2) * 0.55)

    well = Image.fromarray(np.round(np.clip(canvas, 0, 255)).astype(np.uint8), mode="RGBA").resize((size, size), Image.Resampling.LANCZOS)
    well.save(os.path.join(OUT_UI, "modal_well.png"), "PNG")
    print(f"[baked 4x] modal_well.png -> {well.size}")

    # 2. forge_card.png (256x256, 9-slice 44) — 浮雕石纹百宝空槽（嵌淡雅古铜角饰与回纹云印）
    canvas = np.zeros((H, W, 4), dtype=np.float32)
    rad2 = 24.0 * SS
    sd_o = sd_rrect(xx, yy, cx, cy, hw, hh, rad2)
    a_o = aa_cov(sd_o, 1.3)
    # 雕刻感立体凹缘（上深古铜褐、下暖象牙亮边）
    bevel_top = hex_rgb("9E8E74")
    bevel_bot = hex_rgb("FBF8F0")
    bevel = bevel_top * (1.0 - vy)[..., None] + bevel_bot * vy[..., None]
    canvas = over(canvas, bevel, a_o)

    sd_face = sd_o + 4.2 * SS
    a_face = aa_cov(sd_face, 1.3)
    # 温润玉石宣纸凹底（比 modal_well 略深一阶形成清晰槽位纵深）
    f_top = hex_rgb("D5C8AF")
    f_bot = hex_rgb("E4DAC6")
    face = f_top * (1.0 - vy)[..., None] + f_bot * vy[..., None]
    # 顶部强内投影 + 中心柔和浮光
    r_n = np.hypot((xx - cx) / hw, (yy - cy) / hh)
    top_sh = np.exp(-np.maximum(0.0, yy - (cy - hh + 4.2 * SS)) / (13.0 * SS)) * 0.16
    rad_sh = np.clip(r_n * 0.72, 0.0, 1.0) ** 2 * 0.08
    face = face * (1.0 - top_sh - rad_sh)[..., None]
    canvas = over(canvas, face, a_face)

    # 内细青铜框线 + 四角精致小回纹角标
    sd_line = np.abs(sd_face + 6.5 * SS) - 1.0 * SS
    canvas = over(canvas, hex_rgb("B5A180"), aa_cov(sd_line, 1.2) * 0.65)

    # 4 角微雕菱钉 + 中央极其克制的宋风双菱云印暗纹（让空格不再显得「空荡简陋」）
    im_c = Image.fromarray(np.round(np.clip(canvas, 0, 255)).astype(np.uint8), mode="RGBA")
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)
    corner_off = 22 * SS
    for sx in (-1, 1):
        for sy in (-1, 1):
            px = cx + sx * (hw - corner_off)
            py = cy + sy * (hh - corner_off)
            r_d = 5.2 * SS
            dr.polygon([(px, py - r_d), (px + r_d, py), (px, py + r_d), (px - r_d, py)], fill=(176, 154, 118, 128))
            r_d2 = 2.6 * SS
            dr.polygon([(px, py - r_d2), (px + r_d2, py), (px, py + r_d2), (px - r_d2, py)], fill=(240, 232, 214, 150))

    # 中央淡雅阴刻双菱印记（仅作隐约质感，不干扰前景）
    r_big = 26 * SS
    r_mid = 17 * SS
    w_line = int(2.6 * SS)
    col_emboss = (165, 148, 120, 74)
    col_hi = (248, 242, 228, 70)
    for dy_off, col in ((1.6 * SS, col_hi), (0.0, col_emboss)):
        pts1 = [(cx, cy - r_big + dy_off), (cx + r_big, cy + dy_off), (cx, cy + r_big + dy_off), (cx - r_big, cy + dy_off)]
        dr.polygon(pts1, outline=col, width=w_line)
        pts2 = [(cx, cy - r_mid + dy_off), (cx + r_mid, cy + dy_off), (cx, cy + r_mid + dy_off), (cx - r_mid, cy + dy_off)]
        dr.polygon(pts2, outline=col, width=max(2, w_line - 2))
        dr.ellipse([cx - 4.5 * SS, cy - 4.5 * SS + dy_off, cx + 4.5 * SS, cy + 4.5 * SS + dy_off], fill=col)

    im_c = Image.alpha_composite(im_c, ov)
    fcard = im_c.resize((size, size), Image.Resampling.LANCZOS)
    fcard.save(os.path.join(OUT_UI, "forge_card.png"), "PNG")
    print(f"[baked 4x] forge_card.png -> {fcard.size}")


def bake_upgraded_eqcards():
    """
    升级五阶装备专框（eqcard_{green,blue,purple,orange,red}.png, 200x172）：
    重点提升玩家前 7 天最常看到的绿/蓝/紫装备卡贵气度（双层金属倒角 + 雕花包角 + 居中柔光放射 + 立体深晶宝石托槽）。
    """
    sys.path.insert(0, os.path.join(ROOT, "tools"))
    import build_quality_ui as bq

    # 补全绿阶主题并全面增强蓝/紫/橙/红的内光放射与金属厚重感
    bq.THEMES["green"] = {
        "tier": 1,
        "ink": "103320",
        "rim_hi": "C6FFD8",
        "rim_mid": "3CC872",
        "rim_lo": "187640",
        "rim2_hi": "E8FFF0",
        "rim2_lo": "229452",
        "bg_top": "2D9A5C",
        "bg_mid": "66D892",
        "bg_bot": "1F6E42",
        "glow": "DCFFE8",
        "accent": "B8FFCE",
        "gem_hi": "FFFFFF",
        "gem_mid": "58F28E",
        "gem_lo": "136634",
        "rays": 6,
    }
    # 增强蓝阶（精良）：把过于扁平的天蓝拉出深邃宝石蓝立体纵深与明亮银蓝高光
    bq.THEMES["blue"].update({
        "rim_hi": "E2F8FF",
        "rim_mid": "4DA8F6",
        "rim_lo": "184C92",
        "rim2_hi": "F2FCFF",
        "rim2_lo": "266DC4",
        "bg_top": "2768B8",
        "bg_mid": "62BAFA",
        "bg_bot": "1D4E94",
        "glow": "E4F8FF",
        "rays": 8,
    })

    for key in ("green", "blue", "purple", "orange", "red"):
        # 提升所有装备框为双层通道精雕金属边 + 更细腻的中心聚光放射
        orig_tier = bq.THEMES[key]["tier"]
        # 蓝/绿也享受更精致的金属内勾线与 4 角宝钻包角
        im = bq.render_quality_box(
            w_out=200,
            h_out=172,
            theme_key=key,
            corner_r=22.0,
            border_w=8.2,
            pad_px=3.5,
            is_card=False,
            socket_dock_h=34.0,
        )
        # 在 200x172 上额外叠加温润 45° 顶部斜角微光与精致金/银宝石槽边框增强
        arr = np.array(im, dtype=np.float32)
        h, w, _ = arr.shape
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        # 居中柔和光晕（承托装备图标，使图标立起来不平）
        d_c = np.hypot((xx - w * 0.5) / (w * 0.34), (yy - h * 0.39) / (h * 0.30))
        halo = np.exp(-(d_c ** 2) * 1.6) * (0.20 if orig_tier <= 1 else 0.14)
        mask_upper = (yy < h - 43) & (arr[:, :, 3] > 200)
        glow_rgb = hex_rgb(bq.THEMES[key]["glow"])
        for c in range(3):
            arr[:, :, c] = np.where(mask_upper, np.clip(arr[:, :, c] * (1.0 - halo) + glow_rgb[c] * halo, 0, 255), arr[:, :, c])
        out = Image.fromarray(np.round(arr).astype(np.uint8), mode="RGBA")
        out_path = os.path.join(OUT_UI, f"eqcard_{key}.png")
        out.save(out_path, "PNG")
        print(f"[baked eqcard] eqcard_{key}.png -> {out.size}")


def bake_crit_burst():
    """
    4×超采烘焙双层炽金烈焰暴击星芒（Assets/Resources/Art/ui_crit_burst.png, 256x256）：
    告别扁平单色橙色尖星，升级为「深绯红描边 + 炽烈外焰长芒 + 黄金白热内星核 + 飞溅火星」。
    """
    size, SS = 256, 4
    W = H = size * SS
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    cx = cy = W * 0.5
    dx, dy = (xx - cx) / (W * 0.5), (yy - cy) / (H * 0.5)
    r = np.hypot(dx, dy)
    ang = np.arctan2(dy, dx)

    # 12 道不对称动感爆裂尖芒（长短错落更有打击爆发力）
    spikes = 0.58 + 0.25 * np.cos(12.0 * ang) + 0.08 * np.cos(6.0 * ang + 0.4) + 0.05 * np.sin(5.0 * ang)
    spikes_in = 0.40 + 0.17 * np.cos(12.0 * ang + 0.26) + 0.05 * np.sin(7.0 * ang)

    canvas = np.zeros((H, W, 4), dtype=np.float32)

    # 1. 外围热焰柔光晕
    outer_glow = np.exp(-((r / 0.62) ** 2.2)) * 0.52
    canvas = over(canvas, hex_rgb("FF6A1A"), outer_glow)

    # 2. 深红褐锐利漫画描边外轮廓
    sd_ink = (r - (spikes + 0.045)) * (W * 0.5)
    canvas = over(canvas, hex_rgb("4A0C06"), aa_cov(sd_ink, 2.2))

    # 3. 主体烈焰橙红渐变星芒
    sd_body = (r - spikes) * (W * 0.5)
    a_body = aa_cov(sd_body, 2.0)
    t_rad = np.clip(r / np.maximum(spikes, 0.1), 0.0, 1.0)
    c_core = hex_rgb("FFF6A8")
    c_mid = hex_rgb("FF961E")
    c_tip = hex_rgb("E22B18")
    t1 = np.clip(t_rad / 0.55, 0.0, 1.0)
    t2 = np.clip((t_rad - 0.55) / 0.45, 0.0, 1.0)
    body_rgb = c_core * (1.0 - t1)[..., None] + c_mid * t1[..., None]
    body_rgb = body_rgb * (1.0 - t2)[..., None] + c_tip * t2[..., None]
    canvas = over(canvas, body_rgb, a_body)

    # 4. 错角旋转炽白金内星核（双层重叠爆发感！）
    sd_inner = (r - spikes_in) * (W * 0.5)
    a_in = aa_cov(sd_inner, 2.6) * 0.92
    t_in = np.clip(r / np.maximum(spikes_in, 0.1), 0.0, 1.0)
    in_rgb = hex_rgb("FFFFEE") * (1.0 - t_in)[..., None] + hex_rgb("FFD244") * t_in[..., None]
    canvas = over(canvas, in_rgb, a_in)

    # 5. 6 颗飞溅高亮金星屑点缀边缘
    rng = np.random.default_rng(2026)
    for k in range(6):
        sa = (k / 6.0) * math.tau + 0.35
        sr = 0.80 + rng.uniform(-0.04, 0.06)
        sx, sy = math.cos(sa) * sr, math.sin(sa) * sr
        sd_sp = (np.hypot(dx - sx, dy - sy) - 0.032) * (W * 0.5)
        canvas = over(canvas, hex_rgb("FFF4B8"), aa_cov(sd_sp, 1.8) * 0.90)

    out = Image.fromarray(np.round(np.clip(canvas, 0, 255)).astype(np.uint8), mode="RGBA").resize((size, size), Image.Resampling.LANCZOS)
    out.save(os.path.join(OUT_ART, "ui_crit_burst.png"), "PNG")
    print(f"[baked 4x] ui_crit_burst.png -> {out.size}")


def bake_lord_songjiang(raw_path: str):
    """
    抠图并按原 lord_songjiang.png（532x726）精确落脚对齐烘焙高清统一画风宋江立绘。
    """
    im = Image.open(raw_path)
    cut = crop_alpha(cutout_white_bg(im, white_thresh=238, soft_band=32), pad=3)

    # 保持原尺寸 532x726，脚底留白约 10px（与旧图和 lord_marshal 完全一致，确保头像裁切与脚影严丝合缝）
    tw, th = 532, 726
    max_w, max_h = tw - 16, th - 20
    scale = min(max_w / cut.width, max_h / cut.height)
    nw, nh = max(1, int(round(cut.width * scale))), max(1, int(round(cut.height * scale)))
    resized = cut.resize((nw, nh), Image.Resampling.LANCZOS)

    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    px = (tw - nw) // 2
    py = th - nh - 10
    canvas.paste(resized, (px, py), resized)
    out_path = os.path.join(OUT_ART, "lord_songjiang.png")
    canvas.save(out_path, "PNG")
    print(f"[baked portrait] lord_songjiang.png -> {canvas.size} (fg={nw}x{nh}, bottom_pad=10)")
    return canvas


def main():
    p_dark = find_latest("e1_dark_panel_raw_")
    p_drawer = find_latest("e1_lord_drawer_raw_")
    p_ggold = find_latest("e1_gacha_gold_raw_")
    p_gpurp = find_latest("e1_gacha_purple_raw_v2_")
    p_sj = find_latest("e1_lord_songjiang_raw_")

    # 1. dark.png (256x256, border 48): 四角雕金云纹+丝滑玄靛渐层中腹，适配 118px 矮条至 1000px 大面板零变形
    img_dark = bake_9slice_frame(
        p_dark, os.path.join(OUT_UI, "dark.png"), size=256, border=48,
        center_smooth_strength=0.72, center_top_rgb=(28, 52, 78), center_bot_rgb=(20, 38, 58)
    )
    # 2. lord_drawer_panel.png (320x320, border 68): 温润宣纸青铜雕金百宝匣抽屉
    img_drawer = bake_9slice_frame(
        p_drawer, os.path.join(OUT_UI, "lord_drawer_panel.png"), size=320, border=68,
        center_smooth_strength=0.55, center_top_rgb=(245, 240, 229), center_bot_rgb=(237, 230, 214)
    )
    # 3. gacha_dock_gold.png (256x256, border 52): 皇室霁蓝雕金大坞（保留细腻低对比祥云暗纹）
    img_gg = bake_9slice_frame(
        p_ggold, os.path.join(OUT_UI, "gacha_dock_gold.png"), size=256, border=52,
        center_smooth_strength=0.45, center_top_rgb=(21, 41, 66), center_bot_rgb=(15, 30, 50)
    )
    # 4. gacha_dock_purple.png (256x256, border 52): 星宿紫金大坞
    img_gp = bake_9slice_frame(
        p_gpurp, os.path.join(OUT_UI, "gacha_dock_purple.png"), size=256, border=52,
        center_smooth_strength=0.45, center_top_rgb=(35, 22, 66), center_bot_rgb=(24, 15, 48)
    )
    # 5. modal_well.png + forge_card.png
    bake_modal_well_and_forge_card()
    # 6. 五阶装备专框
    bake_upgraded_eqcards()
    # 7. 双层炽金暴击星芒
    bake_crit_burst()
    # 8. 忠义堂主宋江高清统一画风立绘
    img_sj = bake_lord_songjiang(p_sj)

    # 输出暗灰棋盘格自检总图（检验零白边、零毛刺、材质统一性）
    preview = Image.new("RGBA", (1400, 760), (24, 30, 42, 255))
    dr = ImageDraw.Draw(preview)
    for y in range(0, 760, 20):
        for x in range(0, 1400, 20):
            if ((x // 20) + (y // 20)) % 2 == 0:
                dr.rectangle([x, y, x + 19, y + 19], fill=(32, 40, 54, 255))

    def paste_item(im, x, y, max_w, max_h):
        sc = min(max_w / im.width, max_h / im.height)
        r = im.resize((int(im.width * sc), int(im.height * sc)), Image.Resampling.LANCZOS)
        preview.alpha_composite(r, (x, y))

    paste_item(img_dark, 20, 20, 220, 220)
    paste_item(img_drawer, 260, 20, 220, 220)
    paste_item(img_gg, 500, 20, 220, 220)
    paste_item(img_gp, 740, 20, 220, 220)
    paste_item(img_sj, 1000, 20, 360, 480)

    paste_item(Image.open(os.path.join(OUT_UI, "modal_well.png")), 20, 270, 200, 200)
    paste_item(Image.open(os.path.join(OUT_UI, "forge_card.png")), 240, 270, 200, 200)
    paste_item(Image.open(os.path.join(OUT_ART, "ui_crit_burst.png")), 460, 270, 200, 200)
    for idx, k in enumerate(("green", "blue", "purple", "orange", "red")):
        paste_item(Image.open(os.path.join(OUT_UI, f"eqcard_{k}.png")), 20 + idx * 192, 510, 180, 160)

    prev_path = "/tmp/e1_baked_preview.png"
    preview.convert("RGB").save(prev_path, "PNG")
    print(f"[preview] {prev_path}")


if __name__ == "__main__":
    main()
