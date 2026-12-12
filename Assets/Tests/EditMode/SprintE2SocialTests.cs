using System;
using System.Collections.Generic;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    public sealed class SprintE2SocialTests
    {
        static SaveData FreshUnlockedSave(int day = 20500)
        {
            var s = Meta.NewSave(1700000000L);
            Meta.RollDay(s, day);
            s.Cleared = 19;
            s.Selected = 19;
            s.HeroLv[(int)HeroId.WuSong] = 22;
            s.HeroLv[(int)HeroId.HuaRong] = 18;
            return s;
        }

        [Test]
        public void ShowcaseHero_DefaultsToStrongestAndRespectsManualPick()
        {
            var s = FreshUnlockedSave();
            Assert.AreEqual(HeroId.WuSong, Meta.GetShowcaseHero(s), "应自动推选最高品质/等级已拥有好汉");
            Assert.IsTrue(Meta.SetShowcaseHero(s, HeroId.HuaRong));
            Assert.AreEqual(HeroId.HuaRong, Meta.GetShowcaseHero(s));
            // 未拥有好汉不可设为助战王牌
            Assert.IsFalse(Meta.SetShowcaseHero(s, HeroId.LinChong));
        }

        [Test]
        public void MainlineAssistBorrow_RespectsFreeAndAdQuotaAndSpawns4StarAllyInBattle()
        {
            var s = FreshUnlockedSave();
            var cands = Meta.BuildMentorCandidates(s, 20500);
            Assert.GreaterOrEqual(cands.Count, 6);
            var pick = cands[0];

            // 借出第 1 次扣 1 次免费配额
            Assert.AreEqual(Meta.AssistFreeDaily, Meta.AssistFreeLeft(s));
            Assert.IsTrue(Meta.QueueMainlineAssist(s, pick, false, 20500));
            Assert.AreEqual(Meta.AssistFreeDaily - 1, Meta.AssistFreeLeft(s));
            Assert.IsTrue(Meta.HasPendingAssist(s));

            // 未开打前更换借将人选不重复扣配额
            Assert.IsTrue(Meta.QueueMainlineAssist(s, cands[1], false, 20500));
            Assert.AreEqual(Meta.AssistFreeDaily - 1, Meta.AssistFreeLeft(s));

            // 进主线战斗消耗预约，并以 4★ 友军直接落位在最右侧战位
            var lo = Meta.BuildLoadout(s);
            Assert.IsTrue(Meta.ConsumeMainlineAssist(s, lo, out var desc));
            Assert.IsFalse(Meta.HasPendingAssist(s));
            Assert.IsNotEmpty(desc);
            Assert.IsNotNull(lo.CoopAllyHeroes);
            Assert.AreEqual(1, lo.CoopAllyHeroes.Length);
            Assert.AreEqual(cands[1].Hero, lo.CoopAllyHeroes[0]);
            Assert.IsTrue(lo.Passive[(int)cands[1].Hero], "借来的好友神将应解锁被动词条");

            var b = new Battle(20261212, lo.Lineup, Defs.Level(19), lo);
            var lastSlot = b.Slots[b.Slots.Count - 1];
            Assert.IsNotNull(lastSlot.Unit, "主线借将应 0 秒自动登场");
            Assert.IsTrue(lastSlot.Unit.IsAlly, "主线借将应带 IsAlly 标记");
            Assert.AreEqual(cands[1].Hero, lastSlot.Unit.Hero);
            Assert.GreaterOrEqual(lastSlot.Unit.Star, 3, "借来的神将星级应为 3★~4★");
        }

        [Test]
        public void MainlineAssistQuota_ExhaustsFreeThenAllowsAdAndResetsNextDay()
        {
            var s = FreshUnlockedSave(20500);
            var cands = Meta.BuildMentorCandidates(s, 20500);

            for (int i = 0; i < Meta.AssistFreeDaily; i++)
            {
                Assert.IsTrue(Meta.QueueMainlineAssist(s, cands[0], false, 20500));
                Meta.ClearPendingAssist(s);
            }
            Assert.AreEqual(0, Meta.AssistFreeLeft(s));
            Assert.IsFalse(Meta.QueueMainlineAssist(s, cands[0], false, 20500));

            for (int i = 0; i < Meta.AssistAdDaily; i++)
            {
                Assert.IsTrue(Meta.QueueMainlineAssist(s, cands[0], true, 20500));
                Meta.ClearPendingAssist(s);
            }
            Assert.AreEqual(0, Meta.AssistAdLeft(s));
            Assert.IsFalse(Meta.QueueMainlineAssist(s, cands[0], true, 20500));

            // 跨天重置
            Meta.RollDay(s, 20501);
            Assert.AreEqual(Meta.AssistFreeDaily, Meta.AssistFreeLeft(s));
            Assert.AreEqual(Meta.AssistAdDaily, Meta.AssistAdLeft(s));
        }

        [Test]
        public void RighteousDividend_CapsDailyAt150AndIsIdempotent()
        {
            var s = FreshUnlockedSave(20500);
            int beforeIngots = s.Ingots;
            Meta.SyncCloudDividend(s, 210, 7);
            Assert.AreEqual(Meta.DividendDailyCap, Meta.DividendClaimableNow(s));

            var rw = Meta.ClaimDividend(s);
            Assert.IsNotNull(rw);
            Assert.AreEqual(Meta.DividendDailyCap, rw.Get(Cur.Ingot));
            Assert.AreEqual(beforeIngots + Meta.DividendDailyCap, s.Ingots);

            // 同日不可超领
            Assert.IsNull(Meta.ClaimDividend(s));
            // 跨天后可继续领剩余 60 元宝
            Meta.RollDay(s, 20501);
            Assert.AreEqual(60, Meta.DividendClaimableNow(s));
            var rw2 = Meta.ClaimDividend(s);
            Assert.IsNotNull(rw2);
            Assert.AreEqual(60, rw2.Get(Cur.Ingot));
        }

        [Test]
        public void SquadWeeklyChests_AccumulateValorClaim4TiersAndResetNextMonday()
        {
            int day = 20500;
            var s = FreshUnlockedSave(day);
            string code = Meta.CreateLocalSquad(s, day, "wx:test_captain");
            Assert.IsTrue(code.StartsWith("LS-"), $"小队码应符合 LS-XXXX 格式，实际={code}");
            Assert.AreEqual(7, code.Length);

            // 模拟全队冲刺至 1250 义气值
            Meta.AddSquadValor(s, day, 500);
            Meta.SyncCloudSquad(s, day, s.SquadId, code, 1250);
            Assert.AreEqual(4, Meta.ClaimableSquadChestCount(s, day));

            int tokensBefore = s.Tokens;
            int ingotsBefore = s.Ingots;
            for (int t = 0; t < Meta.SquadChests.Length; t++)
            {
                Assert.IsTrue(Meta.CanClaimSquadChest(s, day, t));
                var rw = Meta.ClaimSquadChest(s, day, t);
                Assert.IsNotNull(rw);
                Assert.IsNull(Meta.ClaimSquadChest(s, day, t), "同周宝箱不可重复领取");
            }
            Assert.AreEqual(tokensBefore + 5, s.Tokens);
            Assert.AreEqual(ingotsBefore + 200, s.Ingots);

            // 跨周一自动重置周宝箱与义气值，但保留小队关系
            int nextWeekDay = day + 7;
            Meta.RollDay(s, nextWeekDay);
            Assert.AreEqual(code, s.SquadCode, "跨周不应解散聚义小队");
            Assert.AreEqual(0, s.SquadValorSelf);
            Assert.AreEqual(0, s.SquadValorTeam);
            Assert.AreEqual(0, s.SquadChestMask);
        }

        [Test]
        public void PeerLikesAndGroupShare_GrantRewardsWithoutForcingShares()
        {
            var s = FreshUnlockedSave(20500);
            Meta.CreateLocalSquad(s, 20500, "wx:peer");
            s.Stamina = 10;
            int copper0 = s.Copper;

            for (int i = 0; i < Meta.PeerLikeDailyMax; i++)
            {
                var rw = Meta.TryPeerLike(s, 20500);
                Assert.IsNotNull(rw);
            }
            Assert.IsNull(Meta.TryPeerLike(s, 20500), "每日同袍互赞上限 5 次");
            Assert.AreEqual(10 + Meta.PeerLikeDailyMax * Meta.PeerLikeStamina, s.Stamina);
            Assert.AreEqual(copper0 + Meta.PeerLikeDailyMax * Meta.PeerLikeCopper, s.Copper);

            int ing0 = s.Ingots;
            var gRw = Meta.ClaimGroupShareReward(s, 20500);
            Assert.IsNotNull(gRw);
            Assert.AreEqual(ing0 + Meta.GroupShareDailyIngots, s.Ingots);
            Assert.IsNull(Meta.ClaimGroupShareReward(s, 20500), "群战报奖励每日限 1 次");
        }

        [Test]
        public void SocialShareQuery_RoundTripsAssistAndSquadParametersCleanly()
        {
            string aq = Meta.BuildAssistShareQuery("wx:openid_abc", HeroId.LinChong, 32, "及时雨");
            Assert.IsTrue(aq.Contains("utm_source=social_viral"));
            Assert.IsTrue(aq.Contains("share_scene=social_assist"));
            var parsedA = Meta.ParseSocialLaunchQueryString(aq);
            Assert.IsTrue(parsedA.HasAssist);
            Assert.AreEqual("wx:openid_abc", parsedA.AssistUid);
            Assert.AreEqual(HeroId.LinChong, parsedA.AssistHero.Value);
            Assert.AreEqual(32, parsedA.AssistLv);
            Assert.AreEqual("及时雨", parsedA.AssistName);

            string sq = Meta.BuildSquadShareQuery("wx:openid_abc", "ls-8k9m", "宋公明");
            var parsedS = Meta.ParseSocialLaunchQueryString(sq);
            Assert.IsTrue(parsedS.HasSquad);
            Assert.AreEqual("LS-8K9M", parsedS.SquadCode);

            // P2-5 回归：自定义 scene/creativeId 与 Track-B 对齐
            string bragQ = Meta.BuildAssistShareQuery("wx:openid_abc", HeroId.WuSong, 30, "宋公明", "stage_brag", Meta.ShareBragCreativeId);
            Assert.IsTrue(bragQ.Contains("share_scene=stage_brag"));
            Assert.IsTrue(bragQ.Contains("utm_content=" + Meta.ShareBragCreativeId));
        }

        [Test]
        public void MainlineAssist_UsesTrueHeroDmgScalingAndBlocksSwapUnitExploit()
        {
            var s = FreshUnlockedSave();
            // 玩家未拥有林冲（Lv=0），借用 Lv.35 4★ 林冲应享有真实 Meta.HeroDmg(35) (>= 6.0x) 而非被阉割在 1.85x
            var cand = new AssistCandidate { Uid = "wx:whale", Name = "榜一大哥", Hero = HeroId.LinChong, Lv = 35, Star = 4, Power = 99000, IsRealPlayer = true };
            Assert.IsTrue(Meta.QueueMainlineAssist(s, cand, false, 20500));

            var snap = Meta.TakePendingAssistSnapshot(s);
            Assert.IsNotNull(snap);
            Assert.IsFalse(Meta.HasPendingAssist(s));

            var lo = Meta.BuildLoadout(s);
            Assert.IsTrue(Meta.ApplyMainlineAssist(lo, snap, out _));
            Assert.GreaterOrEqual(lo.HeroDmg[(int)HeroId.LinChong], Meta.HeroDmg(35) - 0.001f, "借用 Lv.35 神将应享有真实养成倍率");
            Assert.GreaterOrEqual(lo.HeroSpeed[(int)HeroId.LinChong], 1.2f - 0.001f);
            Assert.IsTrue(lo.HeroBreak35[(int)HeroId.LinChong]);

            // 重开本关复用同一 snap 仍生效
            var lo2 = Meta.BuildLoadout(s);
            Assert.IsTrue(Meta.ApplyMainlineAssist(lo2, snap, out _));
            var b = new Battle(20261212, lo2.Lineup, Defs.Level(19), lo2);
            int allySlot = b.Slots.Count - 1;
            Assert.IsTrue(b.Slots[allySlot].Unit.IsAlly);
            Assert.IsFalse(b.CanSwapUnit(allySlot), "换将令严禁置换借来的 4★ 友军神将");
        }

        [Test]
        public void SquadWeek_IsMonotonicAcrossTimezoneSkewAndDividendIsServerAuthoritative()
        {
            var s = FreshUnlockedSave(20500);
            Meta.CreateLocalSquad(s, 20500, "wx:tz");
            Meta.AddSquadValor(s, 20500, 300);
            int wk = s.SquadWeek;

            // 模拟海外时区回拨 1 天跨到上周，单调守卫绝不可清空本周义气与宝箱
            Meta.EnsureSquadWeek(s, 20500 - 7);
            Assert.AreEqual(wk, s.SquadWeek);
            Assert.AreEqual(300, s.SquadValorSelf);

            // 服务端返回 claimed=0 时客户端绝不可本地白发元宝
            s.DividendPending = 90;
            int ing0 = s.Ingots;
            var zeroRw = Meta.ApplyServerDividendClaim(s, 0, 0, 150, 5);
            Assert.IsNull(zeroRw);
            Assert.AreEqual(ing0, s.Ingots);
            Assert.AreEqual(0, s.DividendPending);
            Assert.AreEqual(150, s.DividendClaimedToday);
        }
    }
}
