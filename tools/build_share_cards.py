#!/usr/bin/env python3
"""
为《宋江别慌张》生成两张微信小游戏 5:4 高 CTR 专用分享卡片（800×640 JPEG，<= 90KB）：
  - Assets/StreamingAssets/share/share_revive.jpg  战败求助裂变卡（bh_share_revive_01）
  - Assets/StreamingAssets/share/share_brag.jpg    通关/集结炫耀卡（bh_share_brag_01）

全部采用工程内真实水浒国风立绘与战场底图合成，并使用完整 NotoSansSC / MaShanZheng 字体（零缺字）。
"""
from __future__ import annotations

import pathlib
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont

ROOT = pathlib.Path(__file__).resolve().parent.parent
ART = ROOT / "Assets" / "Resources" / "Art"
CDN = ROOT / "Assets" / "ArtCdn"
FONTS = ROOT.parent / "game_assets" / "code_2" / "fonts"
OUT_DIR = ROOT / "Assets" / "StreamingAssets" / "share"

W, H = 800, 640


def load_font(style: str, size: int) -> ImageFont.FreeTypeFont:
    if style == "brush":
        candidates = [
            FONTS / "MaShanZheng-Regular.ttf",
            pathlib.Path("/System/Library/Fonts/STHeiti Medium.ttc"),
        ]
    else:
        candidates = [
            pathlib.Path("/System/Library/Fonts/Hiragino Sans GB.ttc"),
            pathlib.Path("/System/Library/Fonts/STHeiti Medium.ttc"),
            pathlib.Path("/System/Library/Fonts/PingFang.ttc"),
            FONTS / "NotoSansSC-VF.ttf",
        ]
    for p in candidates:
        if p.exists():
            try:
                f = ImageFont.truetype(str(p), size)
                if p.name == "NotoSansSC-VF.ttf":
                    try:
                        f.set_variation_by_axes([700])
                    except Exception:
                        pass
                return f
            except Exception:
                continue
    return ImageFont.load_default()


def cover_crop(im: Image.Image, tw: int, th: int, y_bias: float = 0.5) -> Image.Image:
    sw, sh = im.size
    scale = max(tw / sw, th / sh)
    nw, nh = int(round(sw * scale)), int(round(sh * scale))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
    x0 = (nw - tw) // 2
    y0 = int(round((nh - th) * y_bias))
    y0 = max(0, min(nh - th, y0))
    return resized.crop((x0, y0, x0 + tw, y0 + th))


def draw_outlined_text(
    canvas: Image.Image,
    pos: tuple[int, int],
    text: str,
    font: ImageFont.FreeTypeFont,
    fill: tuple[int, int, int, int],
    stroke_fill: tuple[int, int, int, int],
    stroke_w: int = 4,
    shadow_offset: tuple[int, int] = (0, 4),
    anchor: str = "mm",
) -> None:
    ov = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    x, y = pos
    if shadow_offset != (0, 0):
        d.text(
            (x + shadow_offset[0], y + shadow_offset[1]),
            text,
            font=font,
            fill=(15, 8, 4, 185),
            stroke_width=stroke_w,
            stroke_fill=(15, 8, 4, 185),
            anchor=anchor,
        )
    d.text(
        (x, y),
        text,
        font=font,
        fill=fill,
        stroke_width=stroke_w,
        stroke_fill=stroke_fill,
        anchor=anchor,
    )
    canvas.alpha_composite(ov)


def paste_sprite(
    canvas: Image.Image,
    path: pathlib.Path,
    target_h: int,
    cx: int,
    bottom_y: int,
    flip_x: bool = False,
    glow_color: tuple[int, int, int, int] | None = None,
) -> None:
    if not path.exists():
        return
    sp = Image.open(path).convert("RGBA")
    bbox = sp.getbbox()
    if bbox:
        sp = sp.crop(bbox)
    if flip_x:
        sp = sp.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    scale = target_h / max(1, sp.height)
    nw = max(1, int(round(sp.width * scale)))
    nh = max(1, int(round(sp.height * scale)))
    sp = sp.resize((nw, nh), Image.Resampling.LANCZOS)
    x = cx - nw // 2
    y = bottom_y - nh
    if glow_color is not None:
        alpha = sp.split()[3]
        glow = Image.new("RGBA", (nw + 28, nh + 28), (0, 0, 0, 0))
        sil = Image.new("RGBA", (nw, nh), glow_color)
        sil.putalpha(alpha)
        glow.paste(sil, (14, 14), sil)
        glow = glow.filter(ImageFilter.GaussianBlur(8))
        canvas.alpha_composite(glow, (x - 14, y - 14))
    canvas.alpha_composite(sp, (x, y))


def add_vignette_and_bands(canvas: Image.Image, top_tint: tuple[int, int, int], bot_tint: tuple[int, int, int]) -> None:
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    for y in range(215):
        a = int(215 * (1 - y / 215) ** 1.3)
        d.line([(0, y), (W, y)], fill=(*top_tint, a))
    for i in range(180):
        y = H - 1 - i
        a = int(225 * (1 - i / 180) ** 1.25)
        d.line([(0, y), (W, y)], fill=(*bot_tint, a))
    canvas.alpha_composite(ov)


def draw_frame_border(canvas: Image.Image, gold: tuple[int, int, int, int]) -> None:
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    d.rounded_rectangle([12, 12, W - 13, H - 13], radius=20, outline=gold, width=4)
    d.rounded_rectangle([20, 20, W - 21, H - 21], radius=15, outline=(255, 240, 195, 130), width=2)
    canvas.alpha_composite(ov)


def draw_badge(
    canvas: Image.Image,
    x0: int,
    y0: int,
    x1: int,
    y1: int,
    text: str,
    fill: tuple[int, int, int, int],
    border: tuple[int, int, int, int],
    text_color: tuple[int, int, int, int],
    stroke_color: tuple[int, int, int, int],
) -> None:
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    r = (y1 - y0) // 2
    d.rounded_rectangle([x0, y0 + 2, x1, y1 + 2], radius=r, fill=(10, 6, 4, 150))
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=fill, outline=border, width=2)
    canvas.alpha_composite(ov)
    draw_outlined_text(
        canvas,
        ((x0 + x1) // 2, (y0 + y1) // 2 - 1),
        text,
        load_font("sans", 20),
        text_color,
        stroke_color,
        stroke_w=2,
        shadow_offset=(0, 1),
    )


def draw_cta_pill(
    canvas: Image.Image,
    cx: int,
    cy: int,
    pw: int,
    ph: int,
    text: str,
    fill_top: tuple[int, int, int],
    fill_bot: tuple[int, int, int],
    border: tuple[int, int, int],
    text_color: tuple[int, int, int, int],
    stroke_color: tuple[int, int, int, int],
) -> None:
    ov = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(ov)
    x0, y0, x1, y1 = cx - pw // 2, cy - ph // 2, cx + pw // 2, cy + ph // 2
    r = ph // 2
    d.rounded_rectangle([x0, y0 + 5, x1, y1 + 5], radius=r, fill=(10, 6, 4, 190))
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=(*fill_bot, 255))
    d.rounded_rectangle([x0 + 2, y0 + 2, x1 - 2, y0 + ph // 2 + 4], radius=r - 2, fill=(*fill_top, 255))
    # 柔和顶部光泽线（alpha 复合，绝不发白）
    gloss = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gd.rounded_rectangle([x0 + 18, y0 + 6, x1 - 18, y0 + 18], radius=6, fill=(255, 255, 255, 72))
    ov.alpha_composite(gloss)
    d = ImageDraw.Draw(ov)
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, outline=(*border, 255), width=3)
    canvas.alpha_composite(ov)

    draw_outlined_text(
        canvas,
        (cx, cy - 1),
        text,
        load_font("sans", 29),
        text_color,
        stroke_color,
        stroke_w=3,
        shadow_offset=(0, 2),
    )


def save_bounded_jpg(canvas: Image.Image, out_path: pathlib.Path, max_kb: int = 86) -> int:
    out_path.parent.mkdir(parents=True, exist_ok=True)
    rgb = canvas.convert("RGB")
    for q in (84, 78, 72, 66, 60):
        rgb.save(out_path, format="JPEG", quality=q, optimize=True, progressive=True)
        kb = out_path.stat().st_size / 1024
        if kb <= max_kb:
            return int(round(kb))
    return int(round(out_path.stat().st_size / 1024))


def build_revive_card() -> pathlib.Path:
    bg_path = CDN / "battle_bg_ch2.jpg" if (CDN / "battle_bg_ch2.jpg").exists() else ART / "home_bg.jpg"
    bg = cover_crop(Image.open(bg_path).convert("RGBA"), W, H, y_bias=0.35)
    bg = ImageEnhance.Brightness(bg).enhance(0.86)
    bg = ImageEnhance.Contrast(bg).enhance(1.12)
    bg.alpha_composite(Image.new("RGBA", (W, H), (110, 24, 14, 58)))

    paste_sprite(bg, ART / "en_gaoqiu.png", 345, 610, 565, flip_x=False, glow_color=(255, 65, 35, 165))
    paste_sprite(bg, ART / "en_armored.png", 228, 728, 560, flip_x=False, glow_color=(220, 50, 30, 120))
    paste_sprite(bg, ART / "hero_wusong.png", 318, 336, 568, flip_x=False, glow_color=(255, 200, 75, 150))
    paste_sprite(bg, ART / "lord_songjiang.png", 350, 160, 574, flip_x=False, glow_color=(255, 218, 95, 185))

    add_vignette_and_bands(bg, (38, 12, 10), (26, 12, 10))
    draw_frame_border(bg, (245, 192, 74, 235))

    draw_badge(
        bg, 32, 30, 204, 70, "急报 · 梁山告急",
        fill=(196, 40, 30, 240), border=(255, 214, 102, 255),
        text_color=(255, 248, 224, 255), stroke_color=(84, 14, 8, 255),
    )

    draw_outlined_text(
        bg, (W // 2, 118), "宋江被堵在梁山了！", load_font("brush", 74),
        (255, 234, 120, 255), (92, 20, 8, 255), stroke_w=6, shadow_offset=(0, 5),
    )
    draw_outlined_text(
        bg, (W // 2, 178), "高俅大军压境，就差你带好汉来破阵", load_font("sans", 26),
        (255, 248, 232, 255), (42, 16, 10, 255), stroke_w=3, shadow_offset=(0, 2),
    )

    draw_cta_pill(
        bg, W // 2, 576, 500, 70,
        "速来支援宋江 · 点开直接上阵",
        fill_top=(242, 174, 42),
        fill_bot=(210, 124, 18),
        border=(255, 236, 156),
        text_color=(255, 252, 238, 255),
        stroke_color=(96, 36, 4, 255),
    )

    out = OUT_DIR / "share_revive.jpg"
    kb = save_bounded_jpg(bg, out)
    print(f"[share_cards] generated {out} ({W}x{H}, {kb} KB)")
    return out


def build_brag_card() -> pathlib.Path:
    bg_path = ART / "home_bg.jpg" if (ART / "home_bg.jpg").exists() else CDN / "battle_bg.jpg"
    bg = cover_crop(Image.open(bg_path).convert("RGBA"), W, H, y_bias=0.32)
    bg = ImageEnhance.Brightness(bg).enhance(0.94)
    bg = ImageEnhance.Color(bg).enhance(1.12)

    paste_sprite(bg, ART / "hero_luzhishen.png", 322, 172, 562, flip_x=False, glow_color=(120, 230, 175, 145))
    paste_sprite(bg, ART / "hero_huarong.png", 332, 628, 562, flip_x=True, glow_color=(110, 205, 255, 155))
    paste_sprite(bg, ART / "hero_wusong.png", 374, 404, 572, flip_x=False, glow_color=(255, 215, 92, 200))

    add_vignette_and_bands(bg, (16, 36, 54), (16, 26, 38))
    draw_frame_border(bg, (242, 204, 102, 240))

    draw_badge(
        bg, 32, 30, 224, 70, "水浒国风 · 合成塔防",
        fill=(22, 118, 94, 240), border=(170, 245, 214, 255),
        text_color=(246, 255, 248, 255), stroke_color=(10, 46, 36, 255),
    )

    draw_outlined_text(
        bg, (W // 2, 118), "宋江别慌张！", load_font("brush", 78),
        (255, 238, 128, 255), (68, 28, 8, 255), stroke_w=6, shadow_offset=(0, 5),
    )
    draw_outlined_text(
        bg, (W // 2, 178), "梁山好汉合击清屏 · 敢来比比你能闯几关？", load_font("sans", 25),
        (242, 250, 255, 255), (16, 34, 54, 255), stroke_w=3, shadow_offset=(0, 2),
    )

    draw_cta_pill(
        bg, W // 2, 576, 500, 70,
        "单手竖屏秒开局 · 立即加入梁山",
        fill_top=(46, 178, 134),
        fill_bot=(24, 132, 96),
        border=(182, 250, 220),
        text_color=(255, 255, 245, 255),
        stroke_color=(10, 64, 44, 255),
    )

    out = OUT_DIR / "share_brag.jpg"
    kb = save_bounded_jpg(bg, out)
    print(f"[share_cards] generated {out} ({W}x{H}, {kb} KB)")
    return out


if __name__ == "__main__":
    build_revive_card()
    build_brag_card()
