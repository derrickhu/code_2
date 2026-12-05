#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
微信启动封面：直接用 Assets/Resources/Art/loading.jpg（tools/build_loading_art.py 合成）。
标题、进度槽、健康忠告、适龄标都在图上。插件只在槽里画金色填充和一行状态字。
坐标和合成脚本同一套 720x1280 设计尺寸，等比铺满，不拉伸。
"""

import re
import shutil
import subprocess
import sys
from pathlib import Path

try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:
    # Unity/macOS 下 /opt/homebrew/bin/python3 可能未装 Pillow，而 /usr/bin/python3 已自带 Pillow：自动重入一次。
    if sys.executable != "/usr/bin/python3" and Path("/usr/bin/python3").exists():
        raise SystemExit(subprocess.call(["/usr/bin/python3", __file__, *sys.argv[1:]]))
    Image = ImageDraw = ImageFont = None

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_loading_art import BAR_BOTTOM, BAR_H, BAR_W, DH, DW, SONG, TEXT_BOTTOM, TEXT_H  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Assets/Resources/Art/loading.jpg"
OUT = ROOT / "wechat-minigame/minigame/images/background.jpg"
GAME_JS = ROOT / "wechat-minigame/minigame/game.js"
PROJ_SETTINGS = ROOT / "ProjectSettings/ProjectSettings.asset"

W, H = DW, DH
BAR_FILL = "#E6B54A"
TEXT_COLOR = "#EBDDBE"


def read_bundle_version() -> str:
    if PROJ_SETTINGS.exists():
        m = re.search(r"^\s*bundleVersion:\s*([^\s#]+)", PROJ_SETTINGS.read_text(encoding="utf-8", errors="ignore"), re.M)
        if m:
            v = m.group(1).strip().strip("'\"")
            if v:
                return v.lstrip("vV")
    return "1.0.0"


def compose():
    if not SRC.exists():
        raise SystemExit(f"缺少 {SRC}，先跑 tools/build_loading_art.py")
    OUT.parent.mkdir(parents=True, exist_ok=True)
    ver = read_bundle_version()
    if Image is not None and ImageDraw is not None:
        im = Image.open(SRC).convert("RGBA")
        overlay = Image.new("RGBA", im.size, (0, 0, 0, 0))
        draw = ImageDraw.Draw(overlay)
        font_sz = max(18, round(im.width * 0.022))
        font = None
        for cand in (SONG, Path("/System/Library/Fonts/PingFang.ttc"), Path("/System/Library/Fonts/Helvetica.ttc")):
            if cand.exists():
                try:
                    font = ImageFont.truetype(str(cand), font_sz)
                    break
                except Exception:
                    pass
        if font is None:
            font = ImageFont.load_default()
        label = f"v{ver}"
        box = draw.textbbox((0, 0), label, font=font)
        tw, th = box[2] - box[0], box[3] - box[1]
        # 居中置于 1080x1920 底部健康忠告下方安全区内（长屏 noBorder 裁切左右边也能 100% 完整可见）
        cx = im.width // 2
        y = im.height - th - round(im.height * 0.008)
        x = cx - tw // 2
        draw.text((x + 1, y + 1), label, font=font, fill=(10, 6, 4, 150))
        draw.text((x, y), label, font=font, fill=(235, 221, 190, 175))
        out_im = Image.alpha_composite(im, overlay).convert("RGB")
        out_im.save(OUT, format="JPEG", quality=92, optimize=True)
        print(f"封面 {OUT}  {OUT.stat().st_size // 1024}KB (已同步印刻版本号 {label})")
    else:
        shutil.copyfile(SRC, OUT)
        print(f"封面 {OUT}  {OUT.stat().st_size // 1024}KB (PIL 不可用，未印刻版本号)")


def patch_game_js():
    if not GAME_JS.exists():
        print("没有 game.js，跳过加载页配置")
        return
    js = GAME_JS.read_text(encoding="utf-8")
    start = js.find("loadingPageConfig:")
    if start < 0:
        raise SystemExit("game.js 里没有 loadingPageConfig")
    brace = js.find("{", start)
    depth = 0
    end = None
    for i in range(brace, len(js)):
        if js[i] == "{":
            depth += 1
        elif js[i] == "}":
            depth -= 1
            if depth == 0:
                end = i + 1
                break
    if end is None:
        raise SystemExit("loadingPageConfig 括号不配对")
    block = f"""loadingPageConfig: {{
                totalLaunchTime: 7000,
                animationDuration: 100,
                // 720x1280 等比铺满不拉伸。长屏裁掉左右一点边，不再上下留黑边。
                designWidth: {W},
                designHeight: {H},
                scaleMode: scaleMode.noBorder,
                textConfig: {{
                    firstStartText: '首次加载请耐心等待',
                    downloadingText: ['正在加载资源'],
                    compilingText: '编译中',
                    initText: '初始化中',
                    completeText: '开始游戏',
                    textDuration: 1500,
                    style: {{
                        bottom: {TEXT_BOTTOM},
                        height: {TEXT_H},
                        width: {BAR_W},
                        lineHeight: {TEXT_H},
                        color: '{TEXT_COLOR}',
                        fontSize: 13,
                    }},
                }},
                barConfig: {{
                    style: {{
                        width: {BAR_W},
                        height: {BAR_H},
                        padding: 0,
                        bottom: {BAR_BOTTOM},
                        backgroundColor: '{BAR_FILL}',
                        borderRadius: {BAR_H // 2},
                    }},
                }},
                iconConfig: {{
                    visible: false,
                    style: {{
                        width: 64,
                        height: 23,
                        bottom: 20,
                    }},
                }},
                materialConfig: {{
                    backgroundImage: 'images/background.jpg',
                    backgroundVideo: '',
                    iconImage: 'images/unity_logo.png',
                }},
            }}"""
    js = js[:start] + block + js[end:]
    js = js.replace("hideAfterCallmain: true", "hideAfterCallmain: false")
    js = js.replace("callmain结束后立即隐藏封面视频", "封面留到主界面画出来再揭")
    # 引擎起来之后 C# 会揭封面。这里再兜一层，避免停在「初始化中」。
    needle = "if (e.type === launchEventType.prepareGame) {\n            }"
    guard = """if (e.type === launchEventType.prepareGame) {
                setTimeout(() => {
                    if (gameManager && gameManager.hideLoadingPage) gameManager.hideLoadingPage();
                }, 8000);
            }"""
    if needle in js and "hideLoadingPage" not in js[js.find("onLaunchProgress"):js.find("onLaunchProgress") + 1200]:
        js = js.replace(needle, guard, 1)
    GAME_JS.write_text(js, encoding="utf-8")
    print("已改 game.js：封面铺满屏幕，金色进度条落在槽里，主界面出来后揭开")


def drop_data_subpackage():
    """首包改走 CDN 后，代码包里不能再留 data-package，否则空目录声明也会让微信去数那 26MB。"""
    import json
    import shutil

    game_json = ROOT / "wechat-minigame/minigame/game.json"
    if not game_json.exists():
        raise SystemExit(f"缺少 {game_json}")
    data = json.loads(game_json.read_text(encoding="utf-8"))
    data["subpackages"] = [x for x in data.get("subpackages") or [] if x.get("name") != "data-package"]
    preload = data.get("parallelPreloadSubpackages")
    if isinstance(preload, list):
        data["parallelPreloadSubpackages"] = [x for x in preload if x.get("name") != "data-package"]
    game_json.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    pack = ROOT / "wechat-minigame/minigame/data-package"
    if pack.exists():
        shutil.rmtree(pack)
    print("已从代码包去掉 data-package，首包只留在 webgl 目录等上传 CDN")


def patch_unity_sdk():
    """
    修补 WeChatWASM 导出后的三个高频桥接缺陷：
    1) unity-sdk/utils.js：ResType.AuthSetting 为 {} 且缺少 anyKeyWord，导致 WX.GetSetting / WX.OpenSetting
       回传 C# 前把 scope.gameClubData / scope.userInfo 全部删空；对 AuthSetting 直接透传原对象。
    2) unity-sdk/sdk.js：getGameClubData 剥离空的 subKey，向微信传规范的 [{ type: 1 }, ...]；
    3) unity-sdk/sdk.js：WX_OneWayFunction fail 回调在 formatResponse 清理字段前把 errno / errCode
       拼入 errMsg，避免 112（隐私指引未声明）等错误码被静默吞掉。
    """
    sdk_dir = ROOT / "wechat-minigame/minigame/unity-sdk"
    utils_js = sdk_dir / "utils.js"
    sdk_js = sdk_dir / "sdk.js"

    if utils_js.exists():
        src = utils_js.read_text(encoding="utf-8")
        marker = "if (type === 'AuthSetting') {"
        if marker not in src:
            anchor = "    const conf = ResType[type];"
            if anchor in src:
                patch = (
                    "    if (type === 'AuthSetting') {\n"
                    "        return data;\n"
                    "    }\n"
                    + anchor
                )
                utils_js.write_text(src.replace(anchor, patch, 1), encoding="utf-8")
                print("已修补 unity-sdk/utils.js：保留 WX.GetSetting/OpenSetting 的 AuthSetting 权限键")
            else:
                print("警告：unity-sdk/utils.js 未找到 ResType[type] 锚点，跳过 AuthSetting 修补")

    if sdk_js.exists():
        src = sdk_js.read_text(encoding="utf-8")
        changed = False

        club_marker = "lowerFunctionName === 'getGameClubData'"
        if club_marker not in src:
            anchor = "        // specialJS"
            if anchor in src:
                club_patch = (
                    anchor
                    + "\n        if (lowerFunctionName === 'getGameClubData' && Array.isArray(config.dataTypeList)) {\n"
                    "            config.dataTypeList = config.dataTypeList.map((item) => {\n"
                    "                if (item && (item.subKey === null || item.subKey === '')) {\n"
                    "                    return { type: item.type };\n"
                    "                }\n"
                    "                return item;\n"
                    "            });\n"
                    "        }"
                )
                src = src.replace(anchor, club_patch, 1)
                changed = True
            else:
                print("警告：unity-sdk/sdk.js 未找到 specialJS 锚点，跳过 getGameClubData 修补")

        err_marker = "res.errno !== undefined ? res.errno : res.errCode"
        if err_marker not in src:
            fail_anchor = "            fail(res) {\n                formatResponse(failType, res);"
            if fail_anchor in src:
                fail_patch = (
                    "            fail(res) {\n"
                    "                if (res && typeof res === 'object') {\n"
                    "                    const errCode = res.errno !== undefined ? res.errno : res.errCode;\n"
                    "                    if (errCode !== undefined && typeof res.errMsg === 'string' && !res.errMsg.includes('errno')) {\n"
                    "                        res.errMsg = `${res.errMsg} (errno ${errCode})`;\n"
                    "                    }\n"
                    "                }\n"
                    "                formatResponse(failType, res);"
                )
                src = src.replace(fail_anchor, fail_patch, 1)
                changed = True
            else:
                print("警告：unity-sdk/sdk.js 未找到 fail(res) 锚点，跳过 errno 透传修补")

        if changed:
            sdk_js.write_text(src, encoding="utf-8")
            print("已修补 unity-sdk/sdk.js：规范化 getGameClubData 参数并透传 fail errno")


def main():
    if not SRC.exists():
        raise SystemExit(f"缺少 {SRC}")
    drop_data_subpackage()
    compose()
    patch_game_js()
    patch_unity_sdk()


if __name__ == "__main__":
    main()
