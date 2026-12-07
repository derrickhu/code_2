"""把思源黑体可变字体定成两个字重，再裁成游戏内实际用到的字（扫描 Assets/Scripts 里的非 ASCII 字符 + ASCII），输出到 Resources/Fonts。

用法：python3 tools/build_font.py
依赖：fontTools
"""
import pathlib
import re
import shutil

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = pathlib.Path(__file__).resolve().parent.parent
SRC = ROOT.parent / "game_assets" / "code_2" / "fonts"
OUT = ROOT / "Assets" / "Resources" / "Fonts"
LICENSES = ROOT / "LICENSES"

# (输出名, 字重, 改名后的家族名)。OFL 字体改动后要换家族名。
# 字重说明：700（Bold）标题/按钮/数字稳重有力不糊团；500（Medium）正文/说明/词条清秀锐利通透。
FONTS = [
    ("Heavy.ttf", 700, "Liangshan Heavy"),
    ("Bold.ttf", 500, "Liangshan Bold"),
]

EXTRA = (
    "，。！？、：；「」『』（）【】《》—…·★☆◆◇▲▼◀▶↑↓←→♂♀"
    "×÷＋－±％‰✓!?"
    "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"
    "健康游戏忠告抵制不良游戏拒绝盗版游戏注意自我保护谨防受骗上当适度游戏益脑沉迷游戏伤身合理安排时间享受健康生活"
    "著作权人软著登记号出版物号游戏备案号深圳幸运呱科技有限公司适龄提示本游戏适合岁及以上玩家"
)


def collect_chars() -> str:
    chars = set(chr(c) for c in range(0x20, 0x7F))
    chars.update(EXTRA)
    for folder in ("Scripts", "Tests"):
        base = ROOT / "Assets" / folder
        if not base.exists():
            continue
        for p in base.rglob("*.cs"):
            for m in re.finditer(r"[^\x00-\x7F]", p.read_text(encoding="utf-8")):
                chars.add(m.group(0))
    return "".join(sorted(chars))


def rename(font: TTFont, family: str) -> None:
    ps = family.replace(" ", "")
    for rec in font["name"].names:
        if rec.nameID in (1, 4, 16, 21):
            rec.string = family
        elif rec.nameID in (3, 6, 20):
            rec.string = ps
        elif rec.nameID in (2, 17, 22):
            rec.string = "Regular"


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    LICENSES.mkdir(exist_ok=True)
    text = collect_chars()
    for dst, weight, family in FONTS:
        vf = TTFont(SRC / "NotoSansSC-VF.ttf")
        font = instancer.instantiateVariableFont(vf, {"wght": weight})
        cmap = font.getBestCmap()
        missing = [c for c in text if ord(c) not in cmap and not c.isspace()]
        opts = subset.Options()
        opts.layout_features = ["*"]
        opts.name_IDs = ["*"]
        opts.name_languages = ["*"]
        opts.notdef_outline = True
        sub = subset.Subsetter(opts)
        sub.populate(text=text)
        sub.subset(font)
        rename(font, family)
        font.save(OUT / dst)
        size = (OUT / dst).stat().st_size // 1024
        print(f"{dst}: {len(text)} 字, {size} KB, 缺字 {''.join(missing) or '无'}")
    shutil.copy(SRC / "OFL-NotoSansSC.txt", LICENSES / "OFL-NotoSansSC.txt")
    for src, dst, family, chars, lic in EXTRA_FONTS:
        font = TTFont(SRC / src)
        want = chars or text
        cmap = font.getBestCmap()
        missing = [c for c in want if ord(c) not in cmap and not c.isspace() and ord(c) > 0x7F]
        opts = subset.Options()
        opts.layout_features = ["*"]
        opts.name_IDs = ["*"]
        opts.name_languages = ["*"]
        opts.notdef_outline = True
        sub = subset.Subsetter(opts)
        sub.populate(text=want)
        sub.subset(font)
        rename(font, family)
        font.save(OUT / dst)
        size = (OUT / dst).stat().st_size // 1024
        print(f"{dst}: {len(want)} 字, {size} KB, 缺字 {len(missing)} 个（运行时回落到思源黑体）")
        shutil.copy(SRC / lic, LICENSES / lic)


# 战斗跳字：伤害数字用 Lilita One（圆胖粗体，手游伤害数字常用），招式名用马善政毛笔楷书（水浒题材）。
# chars 为空表示用游戏内全部用字。
EXTRA_FONTS = [
    ("LilitaOne-Regular.ttf", "Number.ttf", "Liangshan Number", "".join(chr(c) for c in range(0x20, 0x7F)) + "×", "OFL-LilitaOne.txt"),
    ("MaShanZheng-Regular.ttf", "Brush.ttf", "Liangshan Brush", "", "OFL-MaShanZheng.txt"),
]


if __name__ == "__main__":
    main()
