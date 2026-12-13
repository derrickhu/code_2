using System;
using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>
    /// v1.5.8 Wave A 商业化与留存精修：
    /// 1) 14 日纯 IAA「聚义战令」（零内购合规：日常出征/观影攒战令经验升 10 级，本轮累计看 3 次视频或微信畅玩卡直领即全周期解锁进阶轨）；
    /// 2) 零广首看破冰判断、开箱库存归零防误触广告冷却、首日胜利明日领武松预告钩子。
    /// 纯逻辑层，零 Unity 依赖，100% EditMode 单测覆盖。
    /// </summary>
    public static partial class Meta
    {
        public const int PassCycleDays = 14;
        public const int PassMaxLv = 10;
        public const int PassExpPerLv = 100;
        public const int PassAdvNeedAds = 3;

        /// <summary>开箱弹窗从库存归零切入广告按钮时的防连点误触冷却时长（秒）。</summary>
        public const float GearBoxAdGuardSec = 0.85f;

        /// <summary>当前是否处于「今日尚未看满首条广告」的零广破冰态。</summary>
        public static bool IsDailyFirstAdAvailable(SaveData s) => s != null && AdWatchToday(s) == 0;

        /// <summary>库存神兵箱刚开空时短窗拦截连点误触广告（消除 gear_box 52% 低完播陷阱）。</summary>
        public static bool IsGearBoxAdGuardActive(float nowSec, float armUntilSec) =>
            armUntilSec > 0f && nowSec < armUntilSec;

        /// <summary>首日通关 L1/L2 胜利结算页展示「明日登录直领史诗武松」温和预告条（零弹窗打扰）。</summary>
        public static bool ShouldShowTomorrowVictoryHook(SaveData s, int today) =>
            s != null && DayNo(s, today) == 1 && !LoginGiftTaken(s, 2);

        // ---------------- 14 日纯 IAA 聚义战令 ----------------

        public static int PassRoundOf(SaveData s, int today) =>
            Math.Max(0, DayNo(s, today) - 1) / PassCycleDays + 1;

        public static int PassDaysLeft(SaveData s, int today) =>
            PassCycleDays - Math.Max(0, DayNo(s, today) - 1) % PassCycleDays;

        public static void RollPass(SaveData s, int today)
        {
            if (s == null) return;
            int round = PassRoundOf(s, today);
            if (s.PassRound == round) return;
            s.PassRound = round;
            s.PassExp = 0;
            s.PassFreeBits = 0;
            s.PassAdvUnlocked = 0;
            s.PassAdvBits = 0;
            s.PassAdCount = 0;
        }

        public static int PassExpGainOf(Act act)
        {
            switch (act)
            {
                case Act.Battle: return 20;
                case Act.Win: return 25;
                case Act.Ad: return 35;
                case Act.Recruit: return 15;
                case Act.HeroUp:
                case Act.Forge:
                case Act.Sweep: return 10;
                default: return 0;
            }
        }

        public static void AddPassExpForAct(SaveData s, Act act, int n = 1)
        {
            if (s == null || n <= 0) return;
            int maxExp = PassMaxLv * PassExpPerLv;
            int gain = PassExpGainOf(act) * n;
            if (gain > 0)
                s.PassExp = Math.Min(maxExp, Math.Max(0, s.PassExp) + gain);
            if (act == Act.Ad)
            {
                s.PassAdCount = Math.Min(999, Math.Max(0, s.PassAdCount) + n);
                if (s.PassAdCount >= PassAdvNeedAds)
                    s.PassAdvUnlocked = 1;
            }
        }

        public static int PassLevel(SaveData s)
        {
            if (s == null || s.PassExp <= 0) return 0;
            return Math.Min(PassMaxLv, s.PassExp / PassExpPerLv);
        }

        public static int PassLevelExp(SaveData s)
        {
            if (s == null || s.PassExp <= 0) return 0;
            if (PassLevel(s) >= PassMaxLv) return PassExpPerLv;
            return s.PassExp % PassExpPerLv;
        }

        public static bool IsPassAdvUnlocked(SaveData s) =>
            s != null && (s.PassAdvUnlocked != 0 || s.PassAdCount >= PassAdvNeedAds);

        public static int PassAdvAdsLeft(SaveData s) =>
            s == null ? PassAdvNeedAds : Math.Max(0, PassAdvNeedAds - Math.Max(0, s.PassAdCount));

        /// <summary>14 日战令免费基础轨（lv: 1..10），玩游戏自然推进即可全领。</summary>
        public static Item[] PassFreeReward(int lv)
        {
            switch (lv)
            {
                case 1: return new[] { Cp(2000) };
                case 2: return new[] { Fe(25) };
                case 3: return new[] { Tk(1) };
                case 4: return new[] { new Item(Cur.ForgeStone, 3) };
                case 5: return new[] { Ig(60) };
                case 6: return new[] { Cp(4000) };
                case 7: return new[] { Tk(2) };
                case 8: return new[] { new Item(Cur.ForgeStone, 5) };
                case 9: return new[] { Ig(80) };
                default: return new[] { new Item(Cur.GearBox, 1), new Item(Cur.AnyShard, 5) };
            }
        }

        /// <summary>14 日战令纯 IAA 进阶轨（lv: 1..10），本轮累计看 3 次激励视频/畅玩卡直领即全周期解锁。</summary>
        public static Item[] PassAdvReward(int lv)
        {
            switch (lv)
            {
                case 1: return new[] { Tk(1), Ig(40) };
                case 2: return new[] { new Item(Cur.AnyShard, 3), Fe(40) };
                case 3: return new[] { new Item(Cur.GearBox, 1), Ig(50) };
                case 4: return new[] { Tk(2), new Item(Cur.ForgeStone, 6) };
                case 5: return new[] { new Item(Cur.AnyShard, 5), Ig(80) };
                case 6: return new[] { new Item(Cur.Tome, 1), Tk(2) };
                case 7: return new[] { new Item(Cur.GearBox, 1), new Item(Cur.ForgeStone, 8) };
                case 8: return new[] { new Item(Cur.AnyShard, 8), Ig(100) };
                case 9: return new[] { Tk(3), new Item(Cur.Meteor, 5) };
                default: return new[] { new Item(Cur.AnyShard, 20), Ig(200), new Item(Cur.GearBox, 2) };
            }
        }

        public static bool PassFreeTaken(SaveData s, int lv) =>
            s != null && lv >= 1 && lv <= PassMaxLv && (s.PassFreeBits & (1 << (lv - 1))) != 0;

        public static bool PassAdvTaken(SaveData s, int lv) =>
            s != null && lv >= 1 && lv <= PassMaxLv && (s.PassAdvBits & (1 << (lv - 1))) != 0;

        public static bool CanClaimPassFree(SaveData s, int lv) =>
            s != null && lv >= 1 && lv <= PassMaxLv && PassLevel(s) >= lv && !PassFreeTaken(s, lv);

        public static bool CanClaimPassAdv(SaveData s, int lv) =>
            s != null && lv >= 1 && lv <= PassMaxLv && IsPassAdvUnlocked(s) && PassLevel(s) >= lv && !PassAdvTaken(s, lv);

        public static Item[] ClaimPassFree(SaveData s, int lv)
        {
            if (!CanClaimPassFree(s, lv)) return null;
            s.PassFreeBits |= 1 << (lv - 1);
            var r = PassFreeReward(lv);
            foreach (var it in r) Give(s, it);
            return r;
        }

        public static Item[] ClaimPassAdv(SaveData s, int lv)
        {
            if (!CanClaimPassAdv(s, lv)) return null;
            s.PassAdvBits |= 1 << (lv - 1);
            var r = PassAdvReward(lv);
            foreach (var it in r) Give(s, it);
            return r;
        }

        /// <summary>一键领取当前所有可领的免费轨与已解锁进阶轨战令奖励，合并同类道具返回。</summary>
        public static List<Item> ClaimAllPass(SaveData s)
        {
            var merged = new Rewards();
            if (s == null) return merged.Items;
            for (int lv = 1; lv <= PassMaxLv; lv++)
            {
                var f = ClaimPassFree(s, lv);
                if (f != null) foreach (var it in f) merged.Add(it.Cur, it.N, it.Hero);
                var a = ClaimPassAdv(s, lv);
                if (a != null) foreach (var it in a) merged.Add(it.Cur, it.N, it.Hero);
            }
            return merged.Items;
        }

        /// <summary>当前战令可直接领取的奖励格数（仅真有奖可领才亮红点）。</summary>
        public static int PassBadge(SaveData s)
        {
            if (s == null) return 0;
            int n = 0;
            for (int lv = 1; lv <= PassMaxLv; lv++)
            {
                if (CanClaimPassFree(s, lv)) n++;
                if (CanClaimPassAdv(s, lv)) n++;
            }
            return n;
        }
    }
}
