using System;
using System.IO;
using System.Text;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.5.6 线上留存与时长断崖实证止血回归测试（对应 2026-12-13 全量线上诊断 P0+P1 五大硬伤）：
    /// 1) P0-1：拆除 L2/L3 末波狂暴与 L3 第 6 波压轴精英双叠暗雷，休闲新手 Bot(1) 在 L1~L3 100% 稳过；
    /// 2) P0-2：解除通 L2 后的 soft_daily_seven / soft_daily_tab 强拦截，零阻断直通 L3，且不跨页拽人；
    /// 3) P0-3：L1 拖拽合成 10s 自动救场（battle_g3_auto_rescue）+ 教学完 +80 银两初阵犒赏 + QuitFromPause 补报 LevelFail + Cleared=0 回流不误跑 L2 引导；
    /// 4) P1-4：回调 L15~L100 过厚血量并收紧 L5+ 主线波次节拍，单局局内耗时控在 ~2.0~2.8 分钟（1.5x/2.0x）且严格单调。
    /// </summary>
    public sealed class LiveOpsV156StopBleedTests
    {
        static string GameScriptsDir => Path.Combine(Application.dataPath, "Scripts", "Game");

        [Test]
        public void P01_Stage2And3_DefuseRageAndWave6EliteTrap_CasualBot100PctClear()
        {
            var lv2 = Defs.Level(2);
            var lv3 = Defs.Level(3);
            Assert.AreEqual(0, lv2.RageWave, "L2 取消末波狂暴，防休闲新手波末翻车");
            Assert.AreEqual(0, lv3.RageWave, "L3 取消末波狂暴，拆除 L3 第 6 波连跪暗雷");
            CollectionAssert.AreEqual(new[] { 4 }, lv3.EliteWaves, "L3 仅保留第 4 波精英，移除第 6 波压轴精英");

            // 休闲新手 Bot(1) 在 L1、L2、L3 上 5 组随机种子均应 100% 通关且血量健康
            for (int lv = 1; lv <= 3; lv++)
            {
                var st = Defs.Level(lv);
                for (int seed = 1; seed <= 5; seed++)
                {
                    var s = lv == 1 ? Meta.NewSave(10000) : Meta.ExpectedSave(lv);
                    var b = new Battle(15600 + lv * 100 + seed, Meta.Lineup(s), st, Meta.BuildLoadout(s))
                    {
                        ScriptedTutorial = lv == 1,
                    };
                    var casualBot = new Bot(1);
                    const float dt = 1f / 30f;
                    for (int step = 0; step < 30 * 240 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
                    {
                        casualBot.Step(b, dt);
                        b.Update(dt);
                        b.Events.Clear();
                    }
                    Assert.AreEqual(Phase.Victory, b.Phase, $"休闲新手 Bot(1) 在第 {lv} 关 seed={seed} 必须 100% 稳过");
                    Assert.Greater(b.Wall / b.WallMax, 0.35f, $"第 {lv} 关 seed={seed} 通关残血过低 ({b.Wall / b.WallMax:P0})");
                }
            }
        }

        [Test]
        public void P02_Stage2Clear_ZeroSoftGuideHijack_AndNoCrossTabDailyPull()
        {
            var s = Meta.NewSave(10000);
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            s.Cleared = 2;

            Assert.IsTrue(Meta.GuideShowSideDocks(s), "通第 2 关仍展示侧栏七日/日常红点供玩家自主领取");
            Assert.AreEqual(0, Meta.PendingSoftGuide(s), "通第 2 关必须零软引导拦截，杜绝 L2->L3 40% 断层");

            s.Cleared = 3;
            Assert.AreEqual(Meta.GF_DailyUnlock, Meta.PendingSoftGuide(s), "通第 3 关后再轻推日常/七日");

            string guideCtrl = File.ReadAllText(Path.Combine(GameScriptsDir, "GuideCtrl.cs"));
            Assert.IsFalse(guideCtrl.Contains("\"soft_daily_tab\""),
                "GuideCtrl 严禁保留 soft_daily_tab 把主动去商城/好汉页的玩家强拽回出征页");
        }

        [Test]
        public void P03_MidL1ReturnNewbie_DoesNotJumpIntoStage2CoreGuide_AndKeepsHuaRongGuideOnClear()
        {
            // 复现线上玩家 wx:oT3AWxmBPjX：首局做完 5 步教学（TutorialDone=1, GuideStage=GuideInBattleDone=5）但未通关（Cleared=0）就退出
            var s = Meta.NewSave(10000);
            s.TutorialDone = 1;
            s.GuideStage = Meta.GuideInBattleDone;
            s.Cleared = 0;

            Meta.Normalize(s);
            Assert.AreEqual(Meta.GuideInBattleDone, s.GuideStage, "未通关 L1 的在途新号绝不能被 Normalize 误迁为 GuideLoopDone");
            Assert.IsTrue(Meta.InCoreGuide(s), "仍处于核心新手期");

            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideInBattleDone, s.GuideStage, "Cleared=0 时 SyncGuideProgress 绝不能推进到 GuideBattleDone 触发首抽/出征第2关引导");

            // 真正通关第 1 关后，顺畅进入 GuideBattleDone（首抽花荣四连闭环）
            s.Cleared = 1;
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideBattleDone, s.GuideStage, "首通第 1 关后应立即进入花荣首抽闭环");
        }

        [Test]
        public void P03_BattleHudMergeAutoRescue_PostGuideBonus_AndQuitFromPauseTelemetry()
        {
            string hud = File.ReadAllText(Path.Combine(GameScriptsDir, "BattleHud.cs"));
            Assert.IsTrue(hud.Contains("battle_g2_auto_rescue"), "BattleHud 须具备 G2 二次召唤超时自动救场埋点");
            Assert.IsTrue(hud.Contains("_g1WaitSec >= 10.0f"), "G2 二次召唤须在 10s 无操作时自动补召同名好汉防卡死");
            Assert.IsTrue(hud.Contains("battle_g3_auto_rescue"), "BattleHud 须具备 G3 拖拽合成超时自动救场埋点");
            Assert.IsTrue(hud.Contains("_g3WaitSec >= 10.0f"), "G3 拖拽合成须在 10s 无操作时自动合成防卡死");
            Assert.IsTrue(hud.Contains("AutoMergeFirstPair()"), "G3 自动救场须复用 BattleView.AutoMergeFirstPair()");
            Assert.IsTrue(hud.Contains("const int tutorialBonusCoins = 80;"), "教学完成须赠 +80 银两初阵犒赏消除 15s~56s 空窗");
            Assert.IsTrue(hud.Contains("\"ic_coins\""), "初阵犒赏横幅图标须使用存在的资源名 ic_coins（不得写不存在的 ic_coin）");
            Assert.IsFalse(hud.Contains("\"ic_coin\""), "严禁引用不存在的资源 ic_coin");
            Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Resources", "Art", "ic_coins.png")),
                "ic_coins.png 必须真实存在于 Resources/Art/");
            Assert.IsTrue(hud.Contains("Meta.GuideInBattleDone"), "教学完成须写入 GuideInBattleDone(5) 而非提前写 GuideBattleDone(10)");

            string view = File.ReadAllText(Path.Combine(GameScriptsDir, "BattleView.cs"));
            Assert.IsTrue(view.Contains("public bool AutoMergeFirstPair()"), "BattleView 须暴露 AutoMergeFirstPair()");
            Assert.IsTrue(view.Contains("Mathf.Min(Time.deltaTime, 0.15f)"),
                "BattleView.Update 须采用子步推进上限 0.15s，防 30fps 微信 WebGL 强行将 1.74x/2.32x 倍速压回 1.5x");

            string game = File.ReadAllText(Path.Combine(GameScriptsDir, "Game.cs"));
            int quitIdx = game.IndexOf("public void QuitFromPause()", StringComparison.Ordinal);
            Assert.Greater(quitIdx, 0, "未找到 QuitFromPause");
            string quitBody = game.Substring(quitIdx, Math.Min(360, game.Length - quitIdx));
            Assert.IsTrue(quitBody.Contains("Analytics.LevelFail(\"quit\""),
                "QuitFromPause 必须立即上报 Analytics.LevelFail(\"quit\", Wave, Kills)，根治延迟 wave=0 假报错与假中途弃局");
        }

        [Test]
        public void P14_MidLateStagesPacingCompressed_HealthyWinRateAndUnder3MinAt15x()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== v1.5.6 P1 MID/LATE PACING & WINRATE CHECK ===");
            int[] stages = { 5, 10, 20, 40, 60, 80, 100 };
            foreach (int lv in stages)
            {
                var st = Defs.Level(lv);
                var s = Meta.ExpectedSave(lv);
                var lo = Meta.BuildLoadout(s);
                int wins = 0;
                float timeSum = 0f;
                for (int i = 0; i < 4; i++)
                {
                    var b = new Battle(15680 + lv * 17 + i, lo.Lineup, st, lo);
                    var bot = new Bot(2);
                    const float dt = 1f / 30f;
                    while (b.Phase != Phase.Victory && b.Phase != Phase.Defeat && b.Time < 450f)
                    {
                        bot.Step(b, dt);
                        b.Update(dt);
                        b.Events.Clear();
                    }
                    if (b.Phase == Phase.Victory)
                    {
                        wins++;
                        timeSum += b.Time;
                    }
                }
                float avgGameSec = wins > 0 ? timeSum / wins : 999f;
                float eff15 = Defs.EffectivePlaybackScale(1.5f, st, false);
                float estRealAt15x = avgGameSec / eff15;
                sb.AppendLine($"L{lv,3} | HpMul={st.HpMul,8:F1} | wins={wins}/4 | avgGame={avgGameSec,5:F1}s | est1.5x={estRealAt15x,5:F1}s (tempo={eff15:F2}x)");
                Assert.GreaterOrEqual(wins, 3, $"v1.5.6 P1 调优后第 {lv} 关基准玩家应稳过 (>=3/4, actual={wins}/4)");
                Assert.LessOrEqual(estRealAt15x, 168f, $"第 {lv} 关免费 1.5x 实机预期时长 {estRealAt15x:F1}s 应压缩至 <= 2.8 分钟 (168s)");
            }
            string bvSrc = File.ReadAllText(Path.Combine(GameScriptsDir, "BattleView.cs"));
            Assert.IsTrue(bvSrc.Contains("Defs.EffectivePlaybackScale(Speed, B.Stage, Tutorial)"),
                "BattleView.Update 必须接入 Defs.EffectivePlaybackScale");
            string hsSrc = File.ReadAllText(Path.Combine(GameScriptsDir, "HomeScreen.cs"));
            Assert.IsTrue(hsSrc.Contains("PlayerPrefs.GetInt(\"wave_leap_main\", 1)"),
                "HomeScreen 已通高关极速跃迁须默认开启，方便老客短局爽刷");
            Debug.Log(sb.ToString());
        }
    }
}
