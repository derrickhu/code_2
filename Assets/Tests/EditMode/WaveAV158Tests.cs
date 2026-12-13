using System.IO;
using Liangshan.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.5.8 Wave A 回归与核心机制测试：
    /// 1) 14 日纯 IAA 聚义战令（周期轮转、活跃与观影经验累积、3次视频激活进阶轨、免费/进阶/一键全领幂等防重领）；
    /// 2) 零广首看破冰礼升级（万能碎片×3 + 招募令×1 + 元宝×50）与福利红点口径兼容；
    /// 3) 开箱库存归零防连点误触广告冷却与全游视频按钮显性标识回归；
    /// 4) 首日胜利结算「明日登录直领武松」留存钩子门禁。
    /// </summary>
    public sealed class WaveAV158Tests
    {
        static SaveData FreshSave(int today = 100)
        {
            var s = Meta.NewSave(0);
            Meta.RollDay(s, today);
            return s;
        }

        static int TotalShards(SaveData s)
        {
            int sum = 0;
            if (s?.Shards != null) foreach (var x in s.Shards) sum += x;
            return sum;
        }

        [Test]
        public void BattlePass_CycleAndDaysLeft_RollsCleanlyEvery14Days()
        {
            var s = FreshSave(100);
            Assert.AreEqual(1, Meta.PassRoundOf(s, 100));
            Assert.AreEqual(14, Meta.PassDaysLeft(s, 100));
            Assert.AreEqual(1, Meta.PassDaysLeft(s, 113));
            Assert.AreEqual(1, s.PassRound);

            // 模拟第 1 轮积累经验、解锁进阶并领奖
            for (int i = 0; i < 3; i++) Meta.Progress(s, Act.Ad);
            Assert.AreEqual(1, Meta.PassLevel(s));
            Assert.IsTrue(Meta.IsPassAdvUnlocked(s));
            Assert.IsNotNull(Meta.ClaimPassFree(s, 1));
            Assert.IsNotNull(Meta.ClaimPassAdv(s, 1));

            // 跨入第 15 天（第 2 轮），自动清零新一期战令状态
            Meta.RollDay(s, 114);
            Assert.AreEqual(2, s.PassRound);
            Assert.AreEqual(14, Meta.PassDaysLeft(s, 114));
            Assert.AreEqual(0, s.PassExp);
            Assert.AreEqual(0, s.PassFreeBits);
            Assert.AreEqual(0, s.PassAdvUnlocked);
            Assert.AreEqual(0, s.PassAdvBits);
            Assert.AreEqual(0, s.PassAdCount);
            Assert.AreEqual(0, Meta.PassBadge(s));
        }

        [Test]
        public void BattlePass_PureIaaProgression_3AdsUnlockAdvAndClaimAllIdempotent()
        {
            var s = FreshSave(200);
            Assert.AreEqual(0, Meta.PassLevel(s));
            Assert.IsFalse(Meta.IsPassAdvUnlocked(s));
            Assert.AreEqual(3, Meta.PassAdvAdsLeft(s));

            // 正常打 3 场胜局（每场 Battle 20 + Win 25 = 45 -> 3 场 = 135 经验 = Lv.1）
            for (int i = 0; i < 3; i++)
            {
                Meta.Progress(s, Act.Battle);
                Meta.Progress(s, Act.Win);
            }
            Assert.AreEqual(1, Meta.PassLevel(s));
            Assert.AreEqual(35, Meta.PassLevelExp(s));
            Assert.IsTrue(Meta.CanClaimPassFree(s, 1));
            Assert.IsFalse(Meta.CanClaimPassAdv(s, 1), "未看满 3 次视频不得领取进阶轨");
            Assert.AreEqual(1, Meta.PassBadge(s));

            // 观看 2 次视频：尚未解锁进阶（余 1 次），但经验涨到 135 + 70 = 205 -> Lv.2
            Meta.Progress(s, Act.Ad);
            Meta.Progress(s, Act.Ad);
            Assert.IsFalse(Meta.IsPassAdvUnlocked(s));
            Assert.AreEqual(1, Meta.PassAdvAdsLeft(s));
            Assert.AreEqual(2, Meta.PassLevel(s));

            // 第 3 次视频：立刻全周期解锁进阶轨，Lv.1..2 免费+进阶共 4 格可一键全领
            Meta.Progress(s, Act.Ad);
            Assert.IsTrue(Meta.IsPassAdvUnlocked(s));
            Assert.AreEqual(0, Meta.PassAdvAdsLeft(s));
            Assert.AreEqual(4, Meta.PassBadge(s));

            int ingotsBefore = s.Ingots;
            int shardsBefore = TotalShards(s);
            var got = Meta.ClaimAllPass(s);
            Assert.IsNotNull(got);
            Assert.Greater(got.Count, 0);
            Assert.Greater(s.Ingots, ingotsBefore, "一键全领应发放进阶轨元宝");
            Assert.GreaterOrEqual(TotalShards(s), shardsBefore + 3, "Lv.2 进阶轨应发放万能碎片");
            Assert.AreEqual(0, Meta.PassBadge(s), "领完后红点归零");

            // 二次调用绝对幂等，严禁重复发奖
            var again = Meta.ClaimAllPass(s);
            Assert.AreEqual(0, again.Count);
        }

        [Test]
        public void FirstAdIcebreaker_UpgradedRewardAndWelfareBadgeCompatibility()
        {
            var s = FreshSave(300);
            Assert.IsTrue(Meta.IsDailyFirstAdAvailable(s));
            // 兼容既有 LiveOpsV108Tests：全新账号 0 战令经验时 WelfareTotalBadge 仍只计 1（每日免费福利）
            Assert.AreEqual(1, Meta.WelfareTotalBadge(s, 300, false));

            var r0 = Meta.AdBoxReward(0);
            bool hasShard = false, hasToken = false, hasIngot = false;
            foreach (var it in r0)
            {
                if (it.Cur == Cur.AnyShard && it.N >= 3) hasShard = true;
                if (it.Cur == Cur.Token && it.N >= 1) hasToken = true;
                if (it.Cur == Cur.Ingot && it.N >= 50) hasIngot = true;
            }
            Assert.IsTrue(hasShard && hasToken && hasIngot, "首看破冰礼必须含万能碎片>=3、招募令>=1、元宝>=50");

            Meta.Progress(s, Act.Ad);
            Assert.IsFalse(Meta.IsDailyFirstAdAvailable(s));
            Assert.IsTrue(Meta.CanAdBox(s, 0));
        }

        [Test]
        public void GearBoxAdGuard_AndTomorrowVictoryHook_WorkDeterministically()
        {
            Assert.IsFalse(Meta.IsGearBoxAdGuardActive(10f, 0f));
            Assert.IsTrue(Meta.IsGearBoxAdGuardActive(10.2f, 10.85f), "冷却期内应拦住连点误触广告");
            Assert.IsFalse(Meta.IsGearBoxAdGuardActive(10.86f, 10.85f), "过冷却后允许正常点击");

            var s = FreshSave(400);
            Assert.IsTrue(Meta.ShouldShowTomorrowVictoryHook(s, 400), "首日未领次日武松前应展示明日预告条");
            Assert.IsFalse(Meta.ShouldShowTomorrowVictoryHook(s, 401), "第 2 天起不再展示首日明日预告条");
        }

        [Test]
        public void AdButtons_HaveExplicitVideoSemanticsAndPassSceneRegistered()
        {
            string root = Path.Combine(Application.dataPath, "Scripts", "Game");
            string panels = File.ReadAllText(Path.Combine(root, "MetaPanels.cs"));
            string hud = File.ReadAllText(Path.Combine(root, "BattleHud.cs"));
            string equip = File.ReadAllText(Path.Combine(root, "MetaEquipUi.cs"));
            string ads = File.ReadAllText(Path.Combine(root, "Ads.cs"));

            StringAssert.Contains("视频再开", panels, "开箱广告钮必须明示视频语义，严禁伪装免费再开");
            StringAssert.Contains("IsGearBoxAdGuardActive", panels, "开箱归零必须接入防连点误触保护");
            StringAssert.Contains("\"视频刷新\"", hud, "三选一刷新按钮必须明示视频语义");
            StringAssert.Contains("winFirstAdPill", hud, "胜利双倍按钮必须挂首看加赠破冰徽章");
            StringAssert.Contains("winTomorrowHook", hud, "首日 L1/L2 胜利页必须展示明日直领武松预告");
            StringAssert.Contains("\"视频淬炼\"", equip, "天火淬炼视频钮必须明示视频语义");
            StringAssert.Contains("\"pass_unlock\"", ads, "14 日战令解锁场景必须登记进 AdUnits");
        }
    }
}
