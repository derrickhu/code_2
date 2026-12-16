using System;
using System.Collections.Generic;
using System.Text;

namespace Liangshan.Sim
{
    /// <summary>聚义借将候选好汉快照（真实微信好友 / 全服榜首 / 梁山名宿）。</summary>
    public sealed class AssistCandidate
    {
        public string Uid;
        public string Name;
        public string Avatar;
        public HeroId Hero;
        public int Lv;
        public int Star;
        public int Power;
        public bool IsRealPlayer;
        public string Tag;
    }

    /// <summary>主线借将实时快照（缓存于 Game 局内，支持 Pause->重开本关 保留 4★ 助战好友，直至本局结算或回主城）。</summary>
    public sealed class MainlineAssistSnapshot
    {
        public HeroId Hero;
        public int Lv;
        public int Star;
        public string OwnerName;
    }

    /// <summary>三人聚义小队成员快照。</summary>
    public sealed class SquadMemberInfo
    {
        public string Uid;
        public string Name;
        public string Avatar;
        public HeroId Hero;
        public int Power;
        public int Valor;
        public bool IsNpc;
        public bool IsMe;
    }

    /// <summary>聚义小队每周里程碑宝箱定义。</summary>
    public sealed class SquadChestDef
    {
        public int NeedValor;
        public string Title;
        public Item[] Rewards;
    }

    /// <summary>从微信分享卡片冷启动/切前台解析出的社交落地意图。</summary>
    public sealed class SocialLaunchIntent
    {
        public string AssistUid;
        public string AssistName;
        public HeroId? AssistHero;
        public int AssistLv;
        public string SquadCode;

        public bool HasAssist => !string.IsNullOrEmpty(AssistUid) && AssistHero.HasValue;
        public bool HasSquad => !string.IsNullOrEmpty(SquadCode);
        public bool Any => HasAssist || HasSquad;
    }

    /// <summary>
    /// v1.5.2 Sprint E2「聚义堂 · 轻协作社交裂变」核心模拟逻辑：
    /// 1. 聚义借将与义气分红：玩家挂出王牌助战好汉，好友/卡关玩家可借用 3★~4★ 神将直入主线破关；每次出借获 +30 元宝义气分红（日封顶 150 元宝）。
    /// 2. 三人聚义小队周宝箱：3 人轻小队（LS-XXXX 口令或微信邀友 / 一键组队），全队每周累积义气值解锁 4 档豪礼（150/400/800/1200），独狼也有义兄助跑零卡死。
    /// 3. 同袍互赞与微信群战报：每日 5 次同袍互赞（每次 +5 体力 +150 铜钱 +10 义气），里程碑/排行榜支持自愿一键发微信群炫耀战报（零强制分享墙）。
    /// </summary>
    public static partial class Meta
    {
        public const int SocialUnlockStage = 2;
        public const int AssistFreeDaily = 3;
        public const int AssistAdDaily = 2;
        public const int DividendPerHelp = 30;
        public const int DividendDailyCap = 150;
        public const int PeerLikeDailyMax = 5;
        public const int PeerLikeStamina = 5;
        public const int PeerLikeCopper = 150;
        public const int GroupShareDailyIngots = 40;
        public const int GroupShareDailyValor = 15;

        public const int ValorMainWin = 30;
        public const int ValorCoopWin = 45;
        public const int ValorEndlessRun = 25;
        public const int ValorEscortRun = 20;
        public const int ValorAssistBorrow = 20;
        public const int ValorPeerLike = 10;

        public const string ShareAssistCreativeId = "e2_assist_card_v1";
        public const string ShareSquadCreativeId = "e2_squad_card_v1";
        public const string ShareGroupBragCreativeId = "e2_group_brag_v1";

        public static readonly SquadChestDef[] SquadChests =
        {
            new SquadChestDef
            {
                NeedValor = 150,
                Title = "初结金兰",
                Rewards = new[] { new Item(Cur.Token, 2), new Item(Cur.Copper, 1500) },
            },
            new SquadChestDef
            {
                NeedValor = 400,
                Title = "同心协力",
                Rewards = new[] { new Item(Cur.Hammer, 2), new Item(Cur.Iron, 25) },
            },
            new SquadChestDef
            {
                NeedValor = 800,
                Title = "义薄云天",
                Rewards = new[] { new Item(Cur.ForgeStone, 60), new Item(Cur.Ingot, 80) },
            },
            new SquadChestDef
            {
                NeedValor = 1200,
                Title = "替天行道",
                Rewards = new[] { new Item(Cur.AnyShard, 20), new Item(Cur.Token, 3), new Item(Cur.Ingot, 120) },
            },
        };

        public static bool SocialUnlocked(SaveData s) => s != null && s.Cleared >= SocialUnlockStage;

        // ---------------- 1. 聚义借将 & 义气分红 ----------------

        /// <summary>获取玩家挂出的助战王牌好汉（未手动指定时自动挑品质/等级最高已拥有好汉）。</summary>
        public static HeroId GetShowcaseHero(SaveData s)
        {
            if (s == null) return HeroId.XieZhen;
            if (s.AssistHeroId > 0 && s.AssistHeroId <= Defs.HeroCount)
            {
                var picked = (HeroId)(s.AssistHeroId - 1);
                if (s.HeroLv != null && (int)picked < s.HeroLv.Length && s.HeroLv[(int)picked] > 0)
                    return picked;
            }
            HeroId best = HeroId.XieZhen;
            int bestScore = -1;
            int len = s.HeroLv != null ? Math.Min(s.HeroLv.Length, Defs.HeroCount) : 0;
            for (int i = 0; i < len; i++)
            {
                if (s.HeroLv[i] <= 0) continue;
                var h = (HeroId)i;
                var d = Defs.Hero(h);
                int score = (int)d.Rarity * 1000 + s.HeroLv[i] * 10 + (d.Kind == Role.Fighter || d.Kind == Role.Archer ? 2 : 0);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = h;
                }
            }
            return best;
        }

        public static bool SetShowcaseHero(SaveData s, HeroId h)
        {
            if (s == null || s.HeroLv == null) return false;
            int idx = (int)h;
            if (idx < 0 || idx >= s.HeroLv.Length || s.HeroLv[idx] <= 0) return false;
            s.AssistHeroId = idx + 1;
            return true;
        }

        public static int AssistFreeLeft(SaveData s)
            => s == null ? 0 : Math.Max(0, AssistFreeDaily - Math.Max(0, s.AssistBorrowsToday));

        public static int AssistAdLeft(SaveData s)
            => s == null ? 0 : Math.Max(0, AssistAdDaily - Math.Max(0, s.AdAssistBorrowsToday));

        public static int AssistTotalLeft(SaveData s) => AssistFreeLeft(s) + AssistAdLeft(s);

        public static bool HasPendingAssist(SaveData s)
            => s != null && s.AssistFriendHero > 0 && s.AssistFriendHero <= Defs.HeroCount;

        public static HeroId PendingAssistHero(SaveData s)
            => HasPendingAssist(s) ? (HeroId)(s.AssistFriendHero - 1) : HeroId.WuSong;

        public static string PendingAssistSummary(SaveData s)
        {
            if (!HasPendingAssist(s)) return "";
            var hd = Defs.Hero(PendingAssistHero(s));
            int star = Math.Max(3, Math.Min(4, s.AssistFriendStar > 0 ? s.AssistFriendStar : 4));
            int lv = Math.Max(10, s.AssistFriendLv);
            string owner = string.IsNullOrEmpty(s.AssistFriendName) ? "梁山兄台" : s.AssistFriendName;
            return $"{owner} · {star}★ {hd.Name} Lv.{lv}";
        }

        /// <summary>生成梁山名宿保底借将池（离线/测试/独狼玩家随时可借 4★ 传说猛将，数值随玩家成长平滑贴合）。</summary>
        public static List<AssistCandidate> BuildMentorCandidates(SaveData s, int day)
        {
            int topLv = 8;
            if (s != null && s.HeroLv != null)
                for (int i = 0; i < s.HeroLv.Length; i++)
                    if (s.HeroLv[i] > topLv) topLv = s.HeroLv[i];
            int mentorLv = Math.Max(15, Math.Min(MaxHeroLv, topLv + 6));
            int basePower = Math.Max(12000, s != null ? (int)(TeamPower(s) * 1.28f) : 18000);

            var presets = new (string uid, string name, HeroId hero, int star, string tag, float mul)[]
            {
                ("mentor_linchong",  "豹子头·林冲", HeroId.LinChong,   4, "梁山名宿", 1.18f),
                ("mentor_wusong",    "行者·武松",   HeroId.WuSong,     4, "梁山名宿", 1.15f),
                ("mentor_luzhishen", "花和尚·鲁智深", HeroId.LuZhiShen, 4, "梁山名宿", 1.12f),
                ("mentor_gongsun",   "入云龙·公孙胜", HeroId.GongSun,   4, "梁山名宿", 1.10f),
                ("mentor_lingzhen",  "轰天雷·凌振", HeroId.LingZhen,   4, "梁山名宿", 1.08f),
                ("mentor_huarong",   "小李广·花荣", HeroId.HuaRong,    3, "梁山名宿", 1.00f),
            };

            int rot = Math.Abs(day) % presets.Length;
            var list = new List<AssistCandidate>(presets.Length);
            for (int k = 0; k < presets.Length; k++)
            {
                var p = presets[(k + rot) % presets.Length];
                list.Add(new AssistCandidate
                {
                    Uid = p.uid,
                    Name = p.name,
                    Avatar = "",
                    Hero = p.hero,
                    Lv = mentorLv + (p.star >= 4 ? 2 : 0),
                    Star = p.star,
                    Power = Math.Max(10000, (int)(basePower * p.mul)),
                    IsRealPlayer = false,
                    Tag = p.tag,
                });
            }
            return list;
        }

        /// <summary>预约一名好友/名宿神将进入下一场主线战斗（先扣免费 3 次，再用看广告 2 次；重复换人不二次扣费）。</summary>
        public static bool QueueMainlineAssist(SaveData s, AssistCandidate cand, bool useAd, int day)
        {
            if (s == null || cand == null) return false;
            bool replacing = HasPendingAssist(s);
            if (!replacing)
            {
                if (!useAd)
                {
                    if (AssistFreeLeft(s) <= 0) return false;
                    s.AssistBorrowsToday++;
                }
                else
                {
                    if (AssistAdLeft(s) <= 0) return false;
                    s.AdAssistBorrowsToday++;
                }
                AddSquadValor(s, day, ValorAssistBorrow);
            }
            s.AssistFriendUid = cand.Uid ?? "";
            s.AssistFriendName = string.IsNullOrEmpty(cand.Name) ? "梁山兄台" : cand.Name;
            s.AssistFriendHero = (int)cand.Hero + 1;
            s.AssistFriendLv = Math.Max(10, Math.Min(MaxHeroLv, cand.Lv > 0 ? cand.Lv : 15));
            s.AssistFriendStar = Math.Max(3, Math.Min(4, cand.Star > 0 ? cand.Star : 4));
            return true;
        }

        public static void ClearPendingAssist(SaveData s)
        {
            if (s == null) return;
            s.AssistFriendUid = "";
            s.AssistFriendName = "";
            s.AssistFriendHero = 0;
            s.AssistFriendLv = 0;
            s.AssistFriendStar = 0;
        }

        /// <summary>取出并清空存档里待出征的借将预约（供 Game 缓存以支持重开本关不丢失借将）。</summary>
        public static MainlineAssistSnapshot TakePendingAssistSnapshot(SaveData s)
        {
            if (s == null || !HasPendingAssist(s)) return null;
            var snap = new MainlineAssistSnapshot
            {
                Hero = PendingAssistHero(s),
                Lv = Math.Max(10, Math.Min(MaxHeroLv, s.AssistFriendLv > 0 ? s.AssistFriendLv : 15)),
                Star = Math.Max(3, Math.Min(4, s.AssistFriendStar > 0 ? s.AssistFriendStar : 4)),
                OwnerName = string.IsNullOrEmpty(s.AssistFriendName) ? "梁山兄台" : s.AssistFriendName,
            };
            ClearPendingAssist(s);
            return snap;
        }

        /// <summary>将借将快照按真实养成公式（Meta.HeroDmg + 攻速/冷却/技能/突破）写入 Loadout，让 4★ 神将真正打出破关输出。</summary>
        public static bool ApplyMainlineAssist(Loadout lo, MainlineAssistSnapshot snap, out string allyDesc)
        {
            allyDesc = "";
            if (lo == null || snap == null) return false;
            var h = snap.Hero;
            int hi = (int)h;
            int star = Math.Max(3, Math.Min(4, snap.Star > 0 ? snap.Star : 4));
            int lv = Math.Max(10, Math.Min(MaxHeroLv, snap.Lv > 0 ? snap.Lv : 15));
            string owner = string.IsNullOrEmpty(snap.OwnerName) ? "梁山兄台" : snap.OwnerName;

            lo.CoopAllyHeroes = new[] { h };
            lo.CoopAllyName = owner;
            lo.CoopAllyStar = star;
            lo.CoopAllyLv = lv;

            if (lo.Lv != null && hi >= 0 && hi < lo.Lv.Length)
            {
                if (lv > lo.Lv[hi]) lo.Lv[hi] = lv;
                int effLv = lo.Lv[hi];
                lo.HeroDmg[hi] = Math.Max(lo.HeroDmg[hi], HeroDmg(effLv));
                if (effLv >= Break28Lv) lo.HeroSpeed[hi] = Math.Max(lo.HeroSpeed[hi], 1.2f);
                if (effLv >= Opt15Lv) lo.SkillCd[hi] = Math.Min(lo.SkillCd[hi], 0.9f);
                if (effLv >= Break20Lv) lo.SkillPow[hi] = Math.Max(lo.SkillPow[hi], 1.15f);
                lo.Passive[hi] = true;
                if (effLv >= Break35Lv && lo.HeroBreak35 != null && hi < lo.HeroBreak35.Length) lo.HeroBreak35[hi] = true;
                if (effLv >= Break45Lv && lo.HeroBreak45 != null && hi < lo.HeroBreak45.Length) lo.HeroBreak45[hi] = true;
            }

            allyDesc = $"{owner}的 {star}★ {Defs.Hero(h).Name} (Lv.{lv})";
            return true;
        }

        /// <summary>在进入主线战斗时将预约的 3★~4★ 好友神将写入 Loadout 并消耗本次预约。</summary>
        public static bool ConsumeMainlineAssist(SaveData s, Loadout lo, out string allyDesc)
        {
            allyDesc = "";
            var snap = TakePendingAssistSnapshot(s);
            return snap != null && ApplyMainlineAssist(lo, snap, out allyDesc);
        }

        /// <summary>同步云端累计的义气分红（仅单调取大，防断网回退）。</summary>
        public static void SyncCloudDividend(SaveData s, int pendingIngots, int totalHelped)
        {
            if (s == null) return;
            if (pendingIngots > s.DividendPending) s.DividendPending = Math.Min(DividendDailyCap * 2, pendingIngots);
            if (totalHelped > s.DividendTotalHelped) s.DividendTotalHelped = totalHelped;
        }

        public static int DividendClaimableNow(SaveData s)
        {
            if (s == null) return 0;
            int capLeft = Math.Max(0, DividendDailyCap - Math.Max(0, s.DividendClaimedToday));
            return Math.Min(Math.Max(0, s.DividendPending), capLeft);
        }

        /// <summary>领取待领义气分红（单日上限 150 元宝，超出部分顺延或封顶，幂等安全）。</summary>
        public static Rewards ClaimDividend(SaveData s)
        {
            int amt = DividendClaimableNow(s);
            if (amt <= 0) return null;
            s.DividendPending = Math.Max(0, s.DividendPending - amt);
            s.DividendClaimedToday += amt;
            var rw = new Rewards();
            rw.Add(Cur.Ingot, amt);
            Give(s, rw);
            return rw;
        }

        /// <summary>按服务端返回真值直接落账义气分红（防离线/并发重复领奖）。</summary>
        public static Rewards ApplyServerDividendClaim(SaveData s, int claimed, int serverPending, int serverClaimedToday, int serverHelpedTotal)
        {
            if (s == null) return null;
            s.DividendPending = Math.Max(0, serverPending);
            s.DividendClaimedToday = Math.Max(0, Math.Min(DividendDailyCap, serverClaimedToday));
            if (serverHelpedTotal > s.DividendTotalHelped) s.DividendTotalHelped = serverHelpedTotal;
            if (claimed <= 0) return null;
            var rw = new Rewards();
            rw.Add(Cur.Ingot, claimed);
            Give(s, rw);
            return rw;
        }

        // ---------------- 2. 三人聚义小队周宝箱 ----------------

        public static void EnsureSquadWeek(SaveData s, int day)
        {
            if (s == null) return;
            int wk = EndlessWeekOf(day);
            // 严格单调递增：防止跨时区/设备时钟微小回拨导致本周小队义气与宝箱位被误清空
            if (wk <= s.SquadWeek) return;
            s.SquadWeek = wk;
            s.SquadValorSelf = 0;
            s.SquadValorTeam = 0;
            s.SquadChestMask = 0;
        }

        const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string NormalizeSquadCode(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var sb = new StringBuilder(8);
            string up = raw.Trim().ToUpperInvariant();
            if (up.StartsWith("LS-")) up = up.Substring(3);
            else if (up.StartsWith("LS")) up = up.Substring(2);
            for (int i = 0; i < up.Length && sb.Length < 4; i++)
            {
                char ch = up[i];
                if ((ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9'))
                    sb.Append(ch);
            }
            if (sb.Length < 4) return "";
            return "LS-" + sb.ToString();
        }

        public static string GenerateSquadCode(string seed)
        {
            uint h = 2166136261u;
            string src = string.IsNullOrEmpty(seed) ? "LIANGSHAN" : seed;
            for (int i = 0; i < src.Length; i++)
                h = (h ^ src[i]) * 16777619u;
            var sb = new StringBuilder(7);
            sb.Append("LS-");
            for (int i = 0; i < 4; i++)
            {
                sb.Append(CodeAlphabet[(int)(h % (uint)CodeAlphabet.Length)]);
                h = (h >> 5) ^ (h * 2654435761u);
            }
            return sb.ToString();
        }

        public static bool HasSquad(SaveData s) => s != null && !string.IsNullOrEmpty(s.SquadCode);

        public static string CreateLocalSquad(SaveData s, int day, string seed)
        {
            if (s == null) return "";
            EnsureSquadWeek(s, day);
            if (!HasSquad(s))
            {
                s.SquadCode = GenerateSquadCode(seed + ":" + day);
                s.SquadId = "local_" + s.SquadCode;
            }
            return s.SquadCode;
        }

        public static bool JoinSquadLocal(SaveData s, int day, string rawCode)
        {
            if (s == null) return false;
            string code = NormalizeSquadCode(rawCode);
            if (string.IsNullOrEmpty(code)) return false;
            EnsureSquadWeek(s, day);
            s.SquadCode = code;
            if (string.IsNullOrEmpty(s.SquadId) || !s.SquadId.EndsWith(code, StringComparison.Ordinal))
                s.SquadId = "sq_" + code;
            return true;
        }

        public static void LeaveSquadLocal(SaveData s)
        {
            if (s == null) return;
            s.SquadId = "";
            s.SquadCode = "";
            s.SquadValorTeam = s.SquadValorSelf;
        }

        /// <summary>玩家完成主线/联防/无尽/劫镖/借将/互赞时同步累加本周聚义小队义气值。</summary>
        public static void AddSquadValor(SaveData s, int day, int delta)
        {
            if (s == null || delta <= 0) return;
            EnsureSquadWeek(s, day);
            s.SquadValorSelf = Math.Min(9999, s.SquadValorSelf + delta);
            int minTeam = s.SquadValorSelf + NpcSwornCompanionValor(s);
            if (s.SquadValorTeam < minTeam) s.SquadValorTeam = minTeam;
        }

        /// <summary>独狼保底：未满 3 人的小队由林冲/鲁智深义兄随玩家活跃度按 60% 助跑（上限 360），绝不卡死；拉满 2 位真人队友可轻松直冲 1200 全档！</summary>
        public static int NpcSwornCompanionValor(SaveData s)
            => s == null ? 0 : Math.Min(360, (s.SquadValorSelf * 3) / 5);

        public static int EffectiveSquadValor(SaveData s, int day)
        {
            if (s == null) return 0;
            EnsureSquadWeek(s, day);
            if (!HasSquad(s)) return s.SquadValorSelf;
            int npcFloor = s.SquadValorSelf + NpcSwornCompanionValor(s);
            return Math.Max(s.SquadValorTeam, npcFloor);
        }

        public static void SyncCloudSquad(SaveData s, int day, string squadId, string code, int cloudTeamValor)
        {
            if (s == null) return;
            EnsureSquadWeek(s, day);
            if (!string.IsNullOrEmpty(code)) s.SquadCode = NormalizeSquadCode(code);
            if (!string.IsNullOrEmpty(squadId)) s.SquadId = squadId;
            if (cloudTeamValor > s.SquadValorTeam) s.SquadValorTeam = cloudTeamValor;
        }

        public static bool IsSquadChestClaimed(SaveData s, int day, int tier)
        {
            if (s == null || tier < 0 || tier >= SquadChests.Length) return false;
            EnsureSquadWeek(s, day);
            return (s.SquadChestMask & (1 << tier)) != 0;
        }

        public static bool CanClaimSquadChest(SaveData s, int day, int tier)
        {
            if (s == null || tier < 0 || tier >= SquadChests.Length) return false;
            EnsureSquadWeek(s, day);
            if (!HasSquad(s) || IsSquadChestClaimed(s, day, tier)) return false;
            return EffectiveSquadValor(s, day) >= SquadChests[tier].NeedValor;
        }

        public static Rewards ClaimSquadChest(SaveData s, int day, int tier)
        {
            if (!CanClaimSquadChest(s, day, tier)) return null;
            s.SquadChestMask |= (1 << tier);
            var rw = new Rewards();
            foreach (var it in SquadChests[tier].Rewards) rw.Add(it.Cur, it.N, it.Hero);
            Give(s, rw);
            return rw;
        }

        public static int ClaimableSquadChestCount(SaveData s, int day)
        {
            if (s == null || !HasSquad(s)) return 0;
            int cnt = 0;
            for (int i = 0; i < SquadChests.Length; i++)
                if (CanClaimSquadChest(s, day, i)) cnt++;
            return cnt;
        }

        // ---------------- 3. 同袍互赞 & 微信群战报 ----------------

        public static int PeerLikesLeft(SaveData s)
            => s == null ? 0 : Math.Max(0, PeerLikeDailyMax - Math.Max(0, s.PeerLikesToday));

        public static Rewards TryPeerLike(SaveData s, int day)
        {
            if (s == null || PeerLikesLeft(s) <= 0) return null;
            s.PeerLikesToday++;
            var rw = new Rewards();
            rw.Add(Cur.Stamina, PeerLikeStamina);
            rw.Add(Cur.Copper, PeerLikeCopper);
            Give(s, rw);
            AddSquadValor(s, day, ValorPeerLike);
            return rw;
        }

        public static bool CanClaimGroupShareReward(SaveData s, int day)
            => s != null && s.GroupShareDay != day + 1;

        public static Rewards ClaimGroupShareReward(SaveData s, int day)
        {
            if (!CanClaimGroupShareReward(s, day)) return null;
            s.GroupShareDay = day + 1;
            s.GroupShareCount++;
            var rw = new Rewards();
            rw.Add(Cur.Ingot, GroupShareDailyIngots);
            Give(s, rw);
            AddSquadValor(s, day, GroupShareDailyValor);
            return rw;
        }

        public static string BuildGroupVictoryCopy(SaveData s, int stageNo = 0, int endlessWave = 0)
        {
            int cleared = s != null ? Math.Max(stageNo, s.Cleared) : stageNo;
            int power = s != null ? TeamPower(s) : 0;
            var showcase = GetShowcaseHero(s);
            string heroName = Defs.Hero(showcase).Name;
            if (endlessWave > 0)
                return $"我在《宋江别慌张》无尽守寨守住第{endlessWave}波！4★{heroName}已挂出助战，群里谁来接力？";
            if (cleared >= 100)
                return $"破百飞升！我已闯过《宋江别慌张》第{cleared}关（战力{power / 1000}K），点击借我4★{heroName}助你破阵！";
            return $"我已打通《宋江别慌张》第{Math.Max(1, cleared)}关！挂出王牌{heroName}（战力{Math.Max(1, power / 1000)}K），群友免费借将破关！";
        }

        // ---------------- 4. 分享落地 Query 构造与解析 ----------------

        public static string BuildAssistShareQuery(string inviterId, HeroId hero, int heroLv, string nick,
            string scene = "social_assist", string creativeId = ShareAssistCreativeId)
        {
            string baseQ = BuildShareQuery(inviterId, scene, creativeId);
            string safeName = string.IsNullOrWhiteSpace(nick) ? "梁山兄台" : nick.Trim();
            if (safeName.Length > 10) safeName = safeName.Substring(0, 10);
            var sb = new StringBuilder(baseQ.Length + 96);
            sb.Append(baseQ);
            if (!string.IsNullOrWhiteSpace(inviterId))
                sb.Append("&assistUid=").Append(Uri.EscapeDataString(inviterId.Trim()));
            sb.Append("&assistHero=").Append((int)hero)
              .Append("&assistLv=").Append(Math.Max(1, Math.Min(MaxHeroLv, heroLv)))
              .Append("&assistName=").Append(Uri.EscapeDataString(safeName));
            return sb.ToString();
        }

        public static string BuildSquadShareQuery(string inviterId, string squadCode, string nick)
        {
            string baseQ = BuildShareQuery(inviterId, "social_squad", ShareSquadCreativeId);
            string code = NormalizeSquadCode(squadCode);
            string safeName = string.IsNullOrWhiteSpace(nick) ? "梁山兄台" : nick.Trim();
            if (safeName.Length > 10) safeName = safeName.Substring(0, 10);
            var sb = new StringBuilder(baseQ.Length + 80);
            sb.Append(baseQ);
            if (!string.IsNullOrEmpty(code))
                sb.Append("&squadCode=").Append(Uri.EscapeDataString(code));
            sb.Append("&assistName=").Append(Uri.EscapeDataString(safeName));
            return sb.ToString();
        }

        public static SocialLaunchIntent ParseSocialLaunchQuery(IDictionary<string, string> query)
        {
            var intent = new SocialLaunchIntent();
            if (query == null || query.Count == 0) return intent;
            if (query.TryGetValue("assistUid", out var uid) && !string.IsNullOrWhiteSpace(uid))
                intent.AssistUid = uid.Trim();
            else if (query.TryGetValue("inviter_id", out var inv) && !string.IsNullOrWhiteSpace(inv) && query.ContainsKey("assistHero"))
                intent.AssistUid = inv.Trim();

            if (query.TryGetValue("assistHero", out var hRaw) && int.TryParse(hRaw, out int hIdx) && hIdx >= 0 && hIdx < Defs.HeroCount)
                intent.AssistHero = (HeroId)hIdx;
            if (query.TryGetValue("assistLv", out var lvRaw) && int.TryParse(lvRaw, out int lv))
                intent.AssistLv = Math.Max(10, Math.Min(MaxHeroLv, lv));
            if (query.TryGetValue("assistName", out var nm) && !string.IsNullOrWhiteSpace(nm))
                intent.AssistName = nm.Trim();
            if (query.TryGetValue("squadCode", out var sq) && !string.IsNullOrWhiteSpace(sq))
                intent.SquadCode = NormalizeSquadCode(sq);
            return intent;
        }

        public static SocialLaunchIntent ParseSocialLaunchQueryString(string rawQuery)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(rawQuery))
            {
                string trimmed = rawQuery.TrimStart('?');
                var parts = trimmed.Split('&');
                for (int i = 0; i < parts.Length; i++)
                {
                    int eq = parts[i].IndexOf('=');
                    if (eq <= 0) continue;
                    string k = Uri.UnescapeDataString(parts[i].Substring(0, eq));
                    string v = Uri.UnescapeDataString(parts[i].Substring(eq + 1));
                    dict[k] = v;
                }
            }
            return ParseSocialLaunchQuery(dict);
        }

        /// <summary>聚义堂红点计数（待领义气分红 + 可领小队周宝箱 + 已入队且未互赞提示）。</summary>
        public static int SocialBadgeCount(SaveData s, int day)
        {
            if (!SocialUnlocked(s)) return 0;
            int n = 0;
            if (DividendClaimableNow(s) > 0) n++;
            n += ClaimableSquadChestCount(s, day);
            if (!HasSquad(s) && s.Cleared >= 3) n++;
            return n;
        }
    }
}
