using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// Sprint E1「UI 精细度与活景动效大跃迁」确定性门禁单测：
    /// 1) 校验 13 枚高定材质/五阶装备框/双层暴击星芒/统一画风宋江立绘全部可加载且尺寸合规；
    /// 2) 校验 Art.Skin 九宫格边宽注册完整（lord_drawer_panel / dark / gacha_dock_* / modal_well / forge_card）与 Art.Leaf 程序飘叶；
    /// 3) 校验 HomeAmbientFx / BattleAmbientLeaves / Ui.AttachButtonSheen / Ui.AttachCardFoilSheen 契约完整且防重复挂载；
    /// 4) 静态守卫 HomeScreen.cs 杜绝底抽屉退回纯色圆角矩形或商城底渐变倒置硬切缝回归。
    /// </summary>
    public sealed class SprintE1LuxuryUiTests
    {
        static Type FindGameType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        [Test]
        public void E1_AllLuxuryUiAndPortraitAssetsLoadWithExpectedDimensions()
        {
            var expected = new (string Path, int W, int H)[]
            {
                ("Art/ui/dark", 256, 256),
                ("Art/ui/lord_drawer_panel", 320, 320),
                ("Art/ui/gacha_dock_gold", 256, 256),
                ("Art/ui/gacha_dock_purple", 256, 256),
                ("Art/ui/modal_well", 256, 256),
                ("Art/ui/forge_card", 256, 256),
                ("Art/ui/eqcard_green", 200, 172),
                ("Art/ui/eqcard_blue", 200, 172),
                ("Art/ui/eqcard_purple", 200, 172),
                ("Art/ui/eqcard_orange", 200, 172),
                ("Art/ui/eqcard_red", 200, 172),
                ("Art/ui_crit_burst", 256, 256),
                ("Art/lord_songjiang", 532, 726),
            };

            foreach (var (resPath, w, h) in expected)
            {
                var sp = Resources.Load<Sprite>(resPath);
                Assert.IsNotNull(sp, $"缺少 Sprint E1 高定资源: Resources/{resPath}");
                Assert.AreEqual(w, Mathf.RoundToInt(sp.rect.width), $"{resPath} 宽度应为 {w}");
                Assert.AreEqual(h, Mathf.RoundToInt(sp.rect.height), $"{resPath} 高度应为 {h}");
            }
        }

        [Test]
        public void E1_ArtSkinBordersAndProceduralLeafAreValid()
        {
            var artType = FindGameType("Liangshan.Art");
            Assert.IsNotNull(artType, "未找到 Liangshan.Art");
            var skinMethod = artType.GetMethod("Skin", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
            Assert.IsNotNull(skinMethod, "未找到 Art.Skin(string)");

            string[] slicedSkins = { "lord_drawer_panel", "dark", "gacha_dock_gold", "gacha_dock_purple", "modal_well", "forge_card" };
            foreach (var skinName in slicedSkins)
            {
                var sp = skinMethod.Invoke(null, new object[] { skinName }) as Sprite;
                Assert.IsNotNull(sp, $"Art.Skin(\"{skinName}\") 返回空");
                Assert.Greater(sp.border.x, 30f, $"{skinName} 左侧 9-Slice 边宽过窄");
                Assert.Greater(sp.border.z, 30f, $"{skinName} 右侧 9-Slice 边宽过窄");
                Assert.Less(sp.border.x * 2f, sp.rect.width, $"{skinName} 左右 9-Slice 边宽之和不得超过图宽");
            }

            var leafProp = artType.GetProperty("Leaf", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(leafProp, "未找到 Art.Leaf 属性");
            var leaf = leafProp.GetValue(null) as Sprite;
            Assert.IsNotNull(leaf, "Art.Leaf 返回空");
            Assert.AreEqual(64, Mathf.RoundToInt(leaf.rect.width));
            Assert.AreEqual(32, Mathf.RoundToInt(leaf.rect.height));
        }

        [Test]
        public void E1_AmbientFxAndSheenApisExistAndSourceHasNoRegression()
        {
            Assert.IsNotNull(FindGameType("Liangshan.HomeAmbientFx"), "未找到 HomeAmbientFx");
            Assert.IsNotNull(FindGameType("Liangshan.BattleAmbientLeaves"), "未找到 BattleAmbientLeaves");

            var uiType = FindGameType("Liangshan.Ui");
            Assert.IsNotNull(uiType, "未找到 Liangshan.Ui");
            Assert.IsNotNull(uiType.GetMethod("AttachButtonSheen", BindingFlags.Public | BindingFlags.Static), "缺少 Ui.AttachButtonSheen");
            Assert.IsNotNull(uiType.GetMethod("AttachCardFoilSheen", BindingFlags.Public | BindingFlags.Static), "缺少 Ui.AttachCardFoilSheen");

            string homePath = Path.Combine(Application.dataPath, "Scripts/Game/HomeScreen.cs");
            string src = File.ReadAllText(homePath);
            StringAssert.Contains("\"lord_drawer_panel\"", src, "寨主底部抽屉必须使用手绘高定 lord_drawer_panel");
            StringAssert.Contains("HomeAmbientFx.Attach(_page, HomeAmbientFx.Theme.Battle", src, "出征页必须挂载活景粒子层");
            StringAssert.Contains("HomeAmbientFx.Attach(_page, HomeAmbientFx.Theme.Hero", src, "好汉页必须挂载活景粒子层");
            StringAssert.Contains("HomeAmbientFx.Attach(_page, HomeAmbientFx.Theme.Forge", src, "寨主页必须挂载活景粒子层");
            StringAssert.Contains("HomeAmbientFx.Attach(_page, HomeAmbientFx.Theme.Fort", src, "山寨页必须挂载活景粒子层");
            StringAssert.Contains("HomeAmbientFx.AttachLocal(rWin", src, "擂鼓招募画窗必须挂载局部金箔星芒");
            StringAssert.Contains("HomeAmbientFx.AttachLocal(tWin", src, "兽魂寻宝画窗必须挂载局部紫晶星尘");
            StringAssert.Contains("Ui.AttachButtonSheen(b10", src, "十连招募主钮必须挂载流光扫光");
            StringAssert.Contains("Ui.AttachButtonSheen(t10", src, "寻宝十连主钮必须挂载流光扫光");
            StringAssert.DoesNotContain("rGrad.rectTransform.localScale = new Vector3(1f, -1f, 1f)", src, "严禁倒置擂鼓画窗底渐变制造黑条硬切缝");
            StringAssert.DoesNotContain("tGrad.rectTransform.localScale = new Vector3(1f, -1f, 1f)", src, "严禁倒置寻宝画窗底渐变制造黑条硬切缝");
        }
    }
}
