#!/usr/bin/env python3
"""
Render 2 ready-to-post Xiaohongshu 3:4 (1080x1440) high-CTR 4-card visual carousels
for 《宋江别慌张》 (biehuang) Phase 2 organic launch:
  - Set 1: XHS04 (H4 独立开发 + AI 死磕国风实录)
  - Set 2: XHS03 (H3 打工人午休/通勤摸鱼安利)
Uses Headless Chrome + full system CJK fonts + real 30fps gameplay captures + game art.
"""
from __future__ import annotations

import html
import os
import shutil
import subprocess
import tempfile
from pathlib import Path

ROOT = Path("/Users/huyi/dk_proj/code_2")
FRAMES = Path("/tmp/c2_promo_frames")
OUT_ROOT = ROOT / "store" / "phase2_launch_kit" / "xiaohongshu"

W, H = 1080, 1440


def find_chrome() -> str:
    for c in (
        os.environ.get("CHROME_BIN"),
        "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
        "/Applications/Chromium.app/Contents/MacOS/Chromium",
        shutil.which("google-chrome"),
    ):
        if c and Path(c).exists():
            return str(c)
    raise FileNotFoundError("Chrome not found")


def find_ffmpeg() -> str:
    for c in (shutil.which("ffmpeg"), "/opt/homebrew/bin/ffmpeg", "/usr/local/bin/ffmpeg"):
        if c and Path(c).exists():
            return str(c)
    raise FileNotFoundError("ffmpeg not found")


def uri(p: Path) -> str:
    return p.resolve().as_uri()


def esc(s: str) -> str:
    return html.escape(s, quote=True)


def discover_fonts_css() -> str:
    rules = []
    candidates = [
        ("XhsDisplay", ["NotoSerifCJKsc-Black.otf", "SourceHanSerifCN-Heavy.otf", "NotoSansCJKsc-Black.otf"], 900),
        ("XhsSans", ["NotoSansCJKsc-Black.otf", "NotoSansCJKsc-Bold.otf", "SourceHanSansCN-Bold.otf"], 700),
    ]
    dirs = [Path.home() / "Library/Fonts", Path("/Library/Fonts"), Path("/System/Library/Fonts")]
    for fam, names, wt in candidates:
        found = None
        for d in dirs:
            if not d.is_dir():
                continue
            for n in names:
                if (d / n).is_file():
                    found = d / n
                    break
            if found:
                break
        if found:
            rules.append(f"@font-face{{font-family:'{fam}';src:url('{uri(found)}');font-weight:{wt};}}")
    return "\n".join(rules)


def render_card(chrome: str, ffmpeg: str, html_str: str, out_jpg: Path, work: Path, tag: str) -> None:
    out_jpg.parent.mkdir(parents=True, exist_ok=True)
    hf = work / f"{tag}.html"
    raw = work / f"{tag}.png"
    hf.write_text(html_str, encoding="utf-8")
    cmd = [
        chrome,
        "--headless=new",
        "--disable-gpu",
        "--no-sandbox",
        f"--user-data-dir={work / 'chrome_profile'}",
        "--allow-file-access-from-files",
        "--hide-scrollbars",
        f"--window-size={W + 40},{H + 40}",
        "--virtual-time-budget=3500",
        f"--screenshot={raw}",
        uri(hf),
    ]
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0 or not raw.exists():
        raise RuntimeError(f"Chrome failed for {tag}: {res.stderr}")
    subprocess.run(
        [
            ffmpeg, "-y", "-v", "error", "-i", str(raw),
            "-vf", f"crop={W}:{H}:0:0",
            "-q:v", "2", "-huffman", "optimal",
            str(out_jpg),
        ],
        check=True,
    )
    kb = out_jpg.stat().st_size / 1024.0
    print(f"[OK] {out_jpg.relative_to(ROOT)} ({W}x{H}, {kb:.1f} KB)")


def base_css(fonts_css: str, bg_grad: str, accent: str, pill_bg: str) -> str:
    return f"""
    {fonts_css}
    *{{box-sizing:border-box;margin:0;padding:0;}}
    html,body{{width:{W+40}px;height:{H+40}px;overflow:hidden;background:#000;}}
    .card{{
      position:relative;width:{W}px;height:{H}px;overflow:hidden;
      background:{bg_grad};
      font-family:'XhsSans','PingFang SC','Hiragino Sans GB',sans-serif;
      color:#fff;
    }}
    .bg-img{{position:absolute;inset:-24px;width:{W+48}px;height:{H+48}px;object-fit:cover;opacity:0.28;filter:blur(7px) saturate(1.18);}}
    .vignette{{position:absolute;inset:0;background:radial-gradient(circle at 50% 35%, rgba(255,220,140,0.12), rgba(10,5,4,0.58) 78%);}}
    .frame-line{{position:absolute;inset:24px;border-radius:36px;border:2.5px solid rgba(255,226,142,0.45);pointer-events:none;z-index:30;}}
    .top-bar{{position:relative;z-index:10;display:flex;justify-content:space-between;align-items:center;padding:48px 54px 0;}}
    .chip{{padding:10px 24px;border-radius:999px;background:{pill_bg};border:2px solid {accent};color:#fff6db;font-size:26px;font-weight:800;letter-spacing:1.5px;box-shadow:0 8px 20px rgba(0,0,0,0.4);}}
    .page-no{{padding:8px 20px;border-radius:999px;background:rgba(0,0,0,0.48);border:1.5px solid rgba(255,255,255,0.28);color:#ffe7a8;font-size:24px;font-weight:700;}}
    .hero-title{{
      position:relative;z-index:12;margin:26px 54px 0;text-align:center;
    }}
    .h1-line{{
      display:block;position:relative;
      font-family:'XhsDisplay','Songti SC','PingFang SC',serif;
      font-size:80px;line-height:1.14;letter-spacing:2px;font-weight:900;
    }}
    .h1-stroke{{position:absolute;inset:0;color:transparent;-webkit-text-stroke:14px #2f0d06;text-shadow:0 10px 22px rgba(0,0,0,0.75);}}
    .h1-fill{{position:relative;background:linear-gradient(180deg,#ffffff,#fff1b0 48%,#ffb538);-webkit-background-clip:text;-webkit-text-fill-color:transparent;}}
    .sub-pill{{
      display:inline-block;margin-top:18px;padding:12px 30px;border-radius:18px;
      background:rgba(16,8,6,0.74);border:2px solid rgba(255,222,128,0.65);
      color:#fff2cc;font-size:30px;font-weight:700;letter-spacing:1px;
    }}
    .phone-frame{{
      position:relative;z-index:12;margin:28px auto 0;
      width:520px;height:860px;border-radius:36px;padding:10px;
      background:linear-gradient(155deg,#ffe28a,#b9761c 50%,#ffe28a);
      box-shadow:0 24px 54px rgba(0,0,0,0.7);
    }}
    .phone-inner{{width:100%;height:100%;border-radius:28px;overflow:hidden;background:#0e0c0a;position:relative;}}
    .phone-inner img{{width:100%;height:100%;object-fit:contain;background:#0e0c0a;}}
    .badge-float{{
      position:absolute;left:50%;top:-40px;transform:translateX(-50%);white-space:nowrap;z-index:26;
      padding:7px 22px;border-radius:999px;
      background:rgba(182,24,14,0.96);border:2.5px solid #ffe080;color:#fff7d6;
      font-size:23px;font-weight:800;box-shadow:0 6px 16px rgba(0,0,0,0.58);
    }}
    .bottom-strip{{
      position:absolute;left:54px;right:54px;bottom:48px;z-index:20;
      display:flex;justify-content:space-between;align-items:center;
      padding:20px 30px;border-radius:24px;
      background:rgba(20,10,8,0.86);border:2px solid rgba(255,216,118,0.65);
      box-shadow:0 12px 30px rgba(0,0,0,0.55);
    }}
    .bs-left{{font-size:28px;font-weight:800;color:#fff6dc;}}
    .bs-sub{{font-size:22px;color:#ffd983;margin-top:4px;font-weight:600;}}
    .bs-pill{{padding:12px 26px;border-radius:999px;background:linear-gradient(180deg,#ffe46b,#f29912);color:#421303;font-size:28px;font-weight:900;}}
    """


def title_html(lines: list[str], font_px: int = 80) -> str:
    return "".join(
        f'<span class="h1-line" style="font-size:{font_px}px"><span class="h1-stroke">{esc(l)}</span><span class="h1-fill">{esc(l)}</span></span>'
        for l in lines
    )


def build_cover_card(
    fonts_css: str,
    bg_grad: str,
    accent: str,
    pill_bg: str,
    bg_img: Path,
    chip: str,
    lines: list[str],
    sub: str,
    shot: Path,
    shot_badge: str,
    hero_l: Path,
    hero_r: Path,
    foot_title: str,
    foot_sub: str,
    foot_cta: str,
) -> str:
    css = base_css(fonts_css, bg_grad, accent, pill_bg) + f"""
    .logo-top{{display:block;width:360px;margin:10px auto 0;filter:drop-shadow(0 8px 16px rgba(0,0,0,0.6));}}
    .stage{{position:relative;z-index:12;width:{W}px;height:790px;margin-top:16px;}}
    .cover-phone{{
      position:absolute;left:50%;top:36px;transform:translateX(-50%);
      width:420px;height:726px;border-radius:34px;padding:9px;
      background:linear-gradient(155deg,#ffe594,#b67018 52%,#ffe594);
      box-shadow:0 24px 52px rgba(0,0,0,0.72);
    }}
    .hero-l{{position:absolute;left:18px;bottom:48px;width:305px;z-index:18;filter:drop-shadow(0 16px 24px rgba(0,0,0,0.68));}}
    .hero-r{{position:absolute;right:16px;bottom:48px;width:300px;z-index:18;transform:scaleX(-1);filter:drop-shadow(0 16px 24px rgba(0,0,0,0.68));}}
    """
    logo = ROOT / "Assets/Resources/Art/logo.png"
    return f"""<!DOCTYPE html><html><head><meta charset="utf-8"><style>{css}</style></head><body>
    <div class="card">
      <img class="bg-img" src="{uri(bg_img)}" /><div class="vignette"></div><div class="frame-line"></div>
      <div class="top-bar"><div class="chip">{esc(chip)}</div><div class="page-no">1 / 4</div></div>
      <img class="logo-top" src="{uri(logo)}" />
      <div class="hero-title" style="margin-top:8px;">
        {title_html(lines, 78)}
        <div class="sub-pill">{esc(sub)}</div>
      </div>
      <div class="stage">
        <div class="cover-phone"><div class="badge-float">{esc(shot_badge)}</div><div class="phone-inner"><img src="{uri(shot)}" /></div></div>
        <img class="hero-l" src="{uri(hero_l)}" />
        <img class="hero-r" src="{uri(hero_r)}" />
      </div>
      <div class="bottom-strip">
        <div><div class="bs-left">{esc(foot_title)}</div><div class="bs-sub">{esc(foot_sub)}</div></div>
        <div class="bs-pill">{esc(foot_cta)}</div>
      </div>
    </div></body></html>"""


def build_feature_card(
    fonts_css: str,
    bg_grad: str,
    accent: str,
    pill_bg: str,
    bg_img: Path,
    chip: str,
    page_no: str,
    lines: list[str],
    shot: Path,
    shot_badge: str,
    bullets: list[tuple[str, str]],
    foot_note: str,
) -> str:
    css = base_css(fonts_css, bg_grad, accent, pill_bg) + """
    .body-row{position:relative;z-index:12;display:flex;gap:30px;padding:42px 54px 0;align-items:center;}
    .side-phone{
      position:relative;flex:0 0 492px;height:858px;border-radius:34px;padding:9px;
      background:linear-gradient(155deg,#ffe28a,#b9761c 50%,#ffe28a);
      box-shadow:0 22px 48px rgba(0,0,0,0.68);
    }
    .side-col{flex:1;display:flex;flex-direction:column;gap:22px;}
    .b-card{
      padding:24px 24px;border-radius:24px;
      background:rgba(18,10,8,0.82);border:2px solid rgba(255,218,125,0.52);
      box-shadow:0 12px 24px rgba(0,0,0,0.45);
    }
    .b-t{font-size:32px;font-weight:900;color:#ffe280;margin-bottom:8px;}
    .b-d{font-size:25px;line-height:1.45;color:#fff4dc;font-weight:600;}
    .foot-tip{
      position:absolute;left:54px;right:54px;bottom:48px;z-index:20;
      text-align:center;padding:18px 26px;border-radius:20px;
      background:rgba(18,10,8,0.84);border:2px solid rgba(255,216,118,0.55);
      color:#ffe9ad;font-size:27px;font-weight:800;letter-spacing:1px;
    }
    """
    b_html = "".join(
        f'<div class="b-card"><div class="b-t">{esc(t)}</div><div class="b-d">{esc(d)}</div></div>'
        for t, d in bullets
    )
    return f"""<!DOCTYPE html><html><head><meta charset="utf-8"><style>{css}</style></head><body>
    <div class="card">
      <img class="bg-img" src="{uri(bg_img)}" /><div class="vignette"></div><div class="frame-line"></div>
      <div class="top-bar"><div class="chip">{esc(chip)}</div><div class="page-no">{esc(page_no)}</div></div>
      <div class="hero-title">{title_html(lines, 70)}</div>
      <div class="body-row">
        <div class="side-phone"><div class="badge-float">{esc(shot_badge)}</div><div class="phone-inner"><img src="{uri(shot)}" /></div></div>
        <div class="side-col">{b_html}</div>
      </div>
      <div class="foot-tip">{esc(foot_note)}</div>
    </div></body></html>"""


def build_gift_card(
    fonts_css: str,
    bg_grad: str,
    accent: str,
    pill_bg: str,
    bg_img: Path,
    chip: str,
    headline: list[str],
    code: str,
    rewards: list[tuple[str, str]],
    steps: list[str],
    hero_img: Path,
    footer_msg: str,
) -> str:
    css = base_css(fonts_css, bg_grad, accent, pill_bg) + """
    .gift-box{
      position:relative;z-index:12;margin:34px 58px 0;padding:34px 36px;border-radius:32px;
      background:linear-gradient(180deg,rgba(46,16,10,0.92),rgba(20,9,7,0.94));
      border:3px solid #ffe07d;box-shadow:0 20px 50px rgba(0,0,0,0.68);
      text-align:center;
    }
    .code-label{font-size:28px;color:#ffd982;font-weight:800;letter-spacing:2px;}
    .code-pill{
      display:inline-block;margin:16px auto 0;padding:18px 66px;border-radius:24px;
      background:linear-gradient(180deg,#fff09a,#f5a618);
      border:4px solid #fffbe0;color:#451203;
      font-size:74px;font-weight:900;letter-spacing:10px;
      box-shadow:0 12px 28px rgba(0,0,0,0.55);
    }
    .rew-row{display:flex;justify-content:center;gap:18px;margin-top:26px;}
    .rew-item{
      flex:1;padding:18px 14px;border-radius:20px;
      background:rgba(255,225,130,0.12);border:2px solid rgba(255,220,128,0.45);
    }
    .rew-v{font-size:38px;font-weight:900;color:#ffe68a;}
    .rew-k{font-size:24px;color:#fff1d2;margin-top:4px;font-weight:700;}
    .steps-box{
      position:relative;z-index:12;margin:30px 58px 0;padding:28px 34px;border-radius:28px;
      background:rgba(16,10,8,0.84);border:2px solid rgba(255,216,118,0.45);
      display:flex;align-items:center;gap:24px;
    }
    .steps-list{flex:1;display:flex;flex-direction:column;gap:16px;}
    .st-row{display:flex;align-items:center;gap:16px;font-size:28px;font-weight:700;color:#fff6df;line-height:1.35;}
    .st-num{
      flex:0 0 46px;height:46px;border-radius:999px;background:#e04020;border:2px solid #ffe07d;
      display:flex;align-items:center;justify-content:center;font-size:26px;font-weight:900;color:#fff;
    }
    .gift-hero{flex:0 0 230px;width:230px;filter:drop-shadow(0 12px 20px rgba(0,0,0,0.65));}
    .foot-bar{
      position:absolute;left:58px;right:58px;bottom:48px;z-index:20;
      padding:22px 28px;border-radius:24px;text-align:center;
      background:linear-gradient(180deg,#ffe46b,#f29912);color:#441303;
      font-size:32px;font-weight:900;letter-spacing:1.5px;box-shadow:0 12px 26px rgba(0,0,0,0.55);
    }
    """
    rew_html = "".join(
        f'<div class="rew-item"><div class="rew-v">{esc(v)}</div><div class="rew-k">{esc(k)}</div></div>'
        for v, k in rewards
    )
    st_html = "".join(
        f'<div class="st-row"><div class="st-num">{i}</div><div>{esc(s)}</div></div>'
        for i, s in enumerate(steps, start=1)
    )
    logo = ROOT / "Assets/Resources/Art/logo.png"
    return f"""<!DOCTYPE html><html><head><meta charset="utf-8"><style>{css}</style></head><body>
    <div class="card">
      <img class="bg-img" src="{uri(bg_img)}" /><div class="vignette"></div><div class="frame-line"></div>
      <div class="top-bar"><div class="chip">{esc(chip)}</div><div class="page-no">4 / 4</div></div>
      <img style="display:block;width:360px;margin:14px auto 0;filter:drop-shadow(0 8px 16px rgba(0,0,0,0.6));" src="{uri(logo)}" />
      <div class="hero-title" style="margin-top:8px;">{title_html(headline, 72)}</div>
      <div class="gift-box">
        <div class="code-label">◆ 小红书专属开局答谢口令码 ◆</div>
        <div class="code-pill">{esc(code)}</div>
        <div class="rew-row">{rew_html}</div>
      </div>
      <div class="steps-box">
        <div class="steps-list">{st_html}</div>
        <img class="gift-hero" src="{uri(hero_img)}" />
      </div>
      <div class="foot-bar">{esc(footer_msg)}</div>
    </div></body></html>"""


def main() -> int:
    chrome = find_chrome()
    ffmpeg = find_ffmpeg()
    fonts_css = discover_fonts_css()
    art = ROOT / "Assets/Resources/Art"

    with tempfile.TemporaryDirectory(prefix="xhs_p2_") as td:
        work = Path(td)

        # === Set 1: XHS04 (H4 独立开发 + AI 死磕国风实录) ===
        g1 = "linear-gradient(175deg, #4b120a 0%, #8a2612 46%, #1c0806 100%)"
        d1 = OUT_ROOT / "set1_h4_devlog_XHS04"
        render_card(
            chrome, ffmpeg,
            build_cover_card(
                fonts_css, g1, "#ffe07d", "rgba(176,26,14,0.92)",
                art / "home_bg.jpg",
                "🛠 独立开发 · AI 国风实录",
                ["一个人+AI", "死磕水浒小游戏"],
                "上线首周获微信自然推荐 · 邀大家试玩提意见",
                FRAMES / "c3_night_0120.jpg", "实机夜战 · 22K暴击",
                art / "lord_songjiang.png", art / "hero_lujunyi.png",
                "《宋江别慌张》微信免下载即玩", "滑到图 4 领小红书专属答谢礼 XHS04", "左滑看实机 →",
            ),
            d1 / "01_封面_AI死磕水浒国风.jpg", work, "s1_01",
        )
        render_card(
            chrome, ffmpeg,
            build_feature_card(
                fonts_css, g1, "#ffe07d", "rgba(176,26,14,0.92)",
                art / "recruit_stage_bg.jpg",
                "🎨 画质打磨 · 32位Q萌好汉", "2 / 4",
                ["金阵聚魂", "天罡好汉降世"],
                FRAMES / "c4_recruit_0105.jpg", "实机招募演出",
                [
                    ("32位水浒好汉", "林冲、武松、鲁智深、花荣、扈三娘全员 Q 萌重绘"),
                    ("专属兵器与招式", "每人 4 技能 + 满星本命奥义，拒绝换皮贴图"),
                    ("听劝周更迭代", "刚把首关压缩到 2 分钟爽刷，评论区建议每条必看"),
                ],
                "下一张看实机满屏 22K 暴击清场 →",
            ),
            d1 / "02_32位梁山好汉与金阵招募.jpg", work, "s1_02",
        )
        render_card(
            chrome, ffmpeg,
            build_feature_card(
                fonts_css, g1, "#ffe07d", "rgba(176,26,14,0.92)",
                art / "forge_bg.jpg",
                "⚔ 核心玩法 · 二合肉鸽割草", "3 / 4",
                ["二合随机升星", "满屏弹幕清场"],
                FRAMES / "c1_autumn_0120.jpg", "第12关 · 盘陀路实机",
                [
                    ("单手拖拽二合一", "同名好汉拖一起立升星，满星解锁全屏质变大招"),
                    ("局内肉鸽三选一", "弓手箭雨 / 轰天雷 / 五雷法自由构筑流派"),
                    ("不占手机内存", "纯微信小游戏点开即玩，午休摸鱼 3 分钟一局"),
                ],
                "最后一张：小红书专属开发者答谢口令 XHS04 →",
            ),
            d1 / "03_满屏暴击清屏实机.jpg", work, "s1_03",
        )
        render_card(
            chrome, ffmpeg,
            build_gift_card(
                fonts_css, g1, "#ffe07d", "rgba(176,26,14,0.92)",
                art / "recruit_stage_bg.jpg",
                "🎁 独立开发者专属答谢礼",
                ["试玩提建议", "直接领开局大礼"],
                "XHS04",
                [("×2", "好汉招募令"), ("+200", "元宝"), ("+150", "锻造精铁")],
                [
                    "打开微信，顶部搜一搜「宋江别慌张」免下载直接进",
                    "点主界面左上角头像进入「设置」→「口令兑换」",
                    "输入 XHS04 立即到账，欢迎回评论区吐槽提建议！",
                ],
                art / "lord_songjiang.png",
                "微信搜「宋江别慌张」· 评论区抽好汉改版心愿！",
            ),
            d1 / "04_微信入口与XHS04口令卡.jpg", work, "s1_04",
        )

        # === Set 2: XHS03 (H3 打工人通勤/午休摸鱼新宠) ===
        g2 = "linear-gradient(175deg, #163b47 0%, #255a66 46%, #0c1f28 100%)"
        d2 = OUT_ROOT / "set2_h3_desk_XHS03"
        render_card(
            chrome, ffmpeg,
            build_cover_card(
                fonts_css, g2, "#ffe28a", "rgba(210,78,30,0.94)",
                art / "hall_bg.jpg",
                "🍵 打工人午休 · 摸鱼安利",
                ["地铁坐3站", "单手打完一局"],
                "不用下载 App · 微信点开就玩的水浒解压塔防",
                FRAMES / "c2_merge_0060.jpg", "第5关 · 明快单手实机",
                art / "hero_huarong.png", art / "hero_wusong.png",
                "随时可暂停 · 不占内存不烫手", "滑到图 4 领午休专属体力口令 XHS03", "左滑看怎么玩 →",
            ),
            d2 / "01_封面_打工人午休摸鱼新宠.jpg", work, "s2_01",
        )
        render_card(
            chrome, ffmpeg,
            build_feature_card(
                fonts_css, g2, "#ffe28a", "rgba(210,78,30,0.94)",
                art / "hall_bg.jpg",
                "👆 极简上手 · 2步学会", "2 / 4",
                ["单手大拇指", "30秒爽上手"],
                FRAMES / "c2_merge_0060.jpg", "实机布阵合成",
                [
                    ("第 1 步：点召唤", "银两随手招出 Q 萌梁山好汉站城墙自动打"),
                    ("第 2 步：拖二合", "两个相同好汉拖到一起秒升星，输出翻倍"),
                    ("随时暂停 / 2倍速", "老板路过秒切走，回来接着守不掉进度"),
                ],
                "下一张看后期满屏神兵解压有多爽 →",
            ),
            d2 / "02_单手2步上手零门槛.jpg", work, "s2_02",
        )
        render_card(
            chrome, ffmpeg,
            build_feature_card(
                fonts_css, g2, "#ffe28a", "rgba(210,78,30,0.94)",
                art / "home_bg.jpg",
                "🔥 午休解压 · 满屏清场", "3 / 4",
                ["满屏箭雨炸弹", "治好下班疲惫"],
                FRAMES / "c3_night_0120.jpg", "第28关 · 满屏暴击",
                [
                    ("视觉多巴胺拉满", "穿云箭 + 轰天雷 + 五雷法满屏暴击数字刷屏"),
                    ("卡关零挫败感", "打不过还能召唤好友助战或点宋江大招一键清场"),
                    ("轻度护肝节奏", "3~5 分钟一局，通勤午休刚好看完一轮爽感"),
                ],
                "最后一张：领午休专属 20 体力 + 2 招募令 →",
            ),
            d2 / "03_满屏神兵解压割草.jpg", work, "s2_03",
        )
        render_card(
            chrome, ffmpeg,
            build_gift_card(
                fonts_css, g2, "#ffe28a", "rgba(210,78,30,0.94)",
                art / "hall_bg.jpg",
                "🎁 打工人午休补给口令",
                ["午休开荒", "直接领体力+抽卡"],
                "XHS03",
                [("+20", "午休体力"), ("×2", "好汉招募令"), ("+120", "元宝")],
                [
                    "微信顶部搜一搜「宋江别慌张」直接秒开",
                    "点左上角头像进入「设置」→「口令兑换」",
                    "填入 XHS03 立刻领 20 体力 + 2 招募令，午休爽刷！",
                ],
                art / "hero_luzhishen.png",
                "微信搜「宋江别慌张」· 收藏防迷路，摸鱼随时开！",
            ),
            d2 / "04_午休体力口令XHS03福利卡.jpg", work, "s2_04",
        )

    print(f"Done: rendered 8 Xiaohongshu 3:4 cards in {OUT_ROOT}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
