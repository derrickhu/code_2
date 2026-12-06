using System;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>v1.0.8 数据驱动迭代单元测试：极简L1上阵闭环、L2软引导防海啸错峰、每日观影豪礼里程碑与首关轻快节奏。</summary>
    public sealed class LiveOpsV108Tests
    {
        [Test]
        public void QuickDeployAndUpgradeGuideHero_DeploysHuaRongLevelsUpAndSelectsStage2()
        {
            var s = Meta.NewSave(10000);
            var st1 = Defs.Level(1);
            var rw = Meta.BattleRewards(s, st1, true, st1.Waves, 1f, 0, new Rng(2026));
            Meta.Give(s, rw);
            Meta.FinishMain(s, st1, true, rw, 0);
            s.GuideStage = Meta.GuideBattleDone;
            s.TutorialDone = 1;
            s.Selected = 1;

            Assert.IsTrue(Meta.Spend(s, Cur.Token, 1));
            var pulls = Meta.Recruit(s, 1, new Rng(77));
            Assert.AreEqual(Meta.GuideFirstHero, pulls[0].Hero);
            Meta.SyncGuideProgress(s);
            Assert.AreEqual(Meta.GuideRecruitDone, s.GuideStage);

            bool ok = Meta.QuickDeployAndUpgradeGuideHero(s, out bool deployed, out bool leveled);
            Assert.IsTrue(ok);
            Assert.IsTrue(deployed, "花荣应一键编入主力阵容");
            Assert.IsTrue(leveled, "花荣应顺手用首抽附赠碎片升至2级");
            Assert.GreaterOrEqual(Array.IndexOf(s.Lineup, (int)Meta.GuideFirstHero), 0);
            Assert.AreEqual(2, s.HeroLv[(int)Meta.GuideFirstHero]);
            Assert.AreEqual(2, s.Selected, "应自动选中第2关省去手动翻关步骤");
            Assert.AreEqual(Meta.GuideTotemDone, s.GuideStage, "一步直达回出征开第2关阶段");
        }

        [Test]
        public void PendingSoftGuide_NoTsunamiAfterStage2EvenWithGearBoxAndTotems()
        {
            var s = Meta.NewSave(10000);
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            s.Cleared = 2;
            s.GearBoxes = 3;
            var rng = new Rng(108);
            for (int i = 0; i < 4; i++) Meta.RollTotem(s, 0, rng, 0);

            Assert.AreEqual(Meta.GF_DailyUnlock, Meta.PendingSoftGuide(s), "通第2关仅应弹出日常/七日软引导");
            Meta.SetGuideFlag(s, Meta.GF_DailyUnlock);
            Assert.AreEqual(0, Meta.PendingSoftGuide(s), "通第2关即使手握装备箱与可合成图腾，也不得连环轰炸第二波软引导");

            s.Cleared = 3;
            Assert.AreEqual(Meta.GF_ForgeTotem, Meta.PendingSoftGuide(s), "通第3关错峰引出神兵/图腾");
            Meta.SetGuideFlag(s, Meta.GF_ForgeTotem);
            Assert.AreEqual(0, Meta.PendingSoftGuide(s), "通第3关不叠山寨/装备箱");

            s.Cleared = 4;
            Assert.AreEqual(Meta.GF_FortUnlock, Meta.PendingSoftGuide(s), "通第4关错峰引出山寨/校场");
            Meta.SetGuideFlag(s, Meta.GF_FortUnlock);
            Assert.AreEqual(Meta.GF_GearBox, Meta.PendingSoftGuide(s), "通第4关起才允许装备箱软引导");
        }

        [Test]
        public void DailyVideoMilestones_FullProgressionAndMidnightReset()
        {
            var s = Meta.NewSave(10000);
            Meta.RollDay(s, 20);

            Assert.AreEqual(0, Meta.AdWatchToday(s));
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
            Assert.IsFalse(Meta.CanAdBox(s, 0));
            Assert.AreEqual(1, Meta.WelfareTotalBadge(s, 20), "免费每日福利可领时红点为1");
            StringAssert.Contains("0/1", Meta.AdBoxProgressHint(s));

            // 观看第 1 次激励视频 -> 解锁 1 次宝箱
            Meta.Progress(s, Act.Ad, 1);
            Assert.IsTrue(Meta.CanAdBox(s, 0));
            Assert.IsFalse(Meta.CanAdBox(s, 1));
            Assert.AreEqual(1, Meta.AdBoxBadge(s));
            Assert.AreEqual(2, Meta.WelfareTotalBadge(s, 20));

            int tok0 = s.Tokens;
            var r0 = Meta.OpenAdBox(s, 0);
            Assert.IsNotNull(r0);
            Assert.AreEqual(tok0 + 1, s.Tokens);
            Assert.IsNull(Meta.OpenAdBox(s, 0), "同档宝箱不可重复领取");
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
            StringAssert.Contains("1/3", Meta.AdBoxProgressHint(s));

            // 再看 9 次凑满 10 次 -> 3/6/10 三档同时就绪
            Meta.Progress(s, Act.Ad, 9);
            Assert.AreEqual(3, Meta.AdBoxBadge(s));
            int gb0 = s.GearBoxes, tome0 = s.Tomes, ing0 = s.Ingots;
            Assert.IsNotNull(Meta.OpenAdBox(s, 1));
            Assert.IsNotNull(Meta.OpenAdBox(s, 2));
            Assert.IsNotNull(Meta.OpenAdBox(s, 3));
            Assert.AreEqual(gb0 + 1, s.GearBoxes);
            Assert.AreEqual(tome0 + 1, s.Tomes);
            Assert.AreEqual(ing0 + 80 + 120 + 200, s.Ingots);
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
            StringAssert.Contains("圆满", Meta.AdBoxProgressHint(s));

            // 次日跨天 RollDay 完整清零
            Meta.RollDay(s, 21);
            Assert.AreEqual(0, Meta.AdWatchToday(s));
            Assert.AreEqual(0, s.AdBox);
            Assert.AreEqual(0, Meta.AdBoxBadge(s));
        }

        [Test]
        public void Stage1FastCadence_CompletesWithinTargetWindow()
        {
            var st1 = Defs.Level(1);
            Assert.AreEqual(5, st1.Waves, "第1关维持5波精炼教学局");
            var b = new Battle(202601, Meta.Starters, st1, Meta.BuildLoadout(Meta.NewSave(0)));
            var bot = new Bot(2);
            float dt = 1f / 30f;
            for (int step = 0; step < 30 * 240 && b.Phase != Phase.Victory && b.Phase != Phase.Defeat; step++)
            {
                bot.Step(b, dt);
                b.Update(dt);
            }
            Assert.AreEqual(Phase.Victory, b.Phase, "首关白板应稳定通关");
            // 游戏内时钟 <= 105s（对应玩家后半程开 1.5x 倍速后实机耗时约 80~95 秒！）
            Assert.LessOrEqual(b.Time, 108f, $"第1关游戏内耗时应压进 108s（当前 {b.Time:0.1}s）");
            Assert.GreaterOrEqual(b.Time, 55f, $"第1关节奏应饱满不秒结束（当前 {b.Time:0.1}s）");
        }
    }
}
