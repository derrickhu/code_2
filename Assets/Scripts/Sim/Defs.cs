using System.Collections.Generic;

namespace Liangshan.Sim
{
    /// <summary>存档按下标存好汉，只能往后加。</summary>
    public enum HeroId
    {
        HuaRong, LingZhen, GongSun, WuSong, ZhangQing, LinChong, LuZhiShen, WuYong,
        LuJunyi, GuanSheng, YanQing, FanRui, HuSanniang, AnDaoquan, DaiZong, QinMing,
        LiKui, QiaoDaoqing, ZhuWu, XuNing, ShanTinggui, WeiDingguo,
        ShiXiu, XieZhen, XieBao, MaLing, KongLiang, TangLong, SunErniang, RuanXiaoqi, ShiQian, JiangJing,
    }

    public enum Role { Archer, Bomber, Mage, Fighter, Support, Control }

    /// <summary>强化、被动的效果种类。数值含义见 Defs.EffText。</summary>
    public enum Eff { Dmg, Speed, Count, Area, Chain, Crit, Stun, Slow, Elite, UltCd, UltPow, Range, Split, Aura, Coin, Fly, Cav, Surge, Top, Blast, Burn, Vuln, Reach, Shatter, Exec, Resonance, Conduct, Refract }

    /// <summary>强化卡的类型：数值（纯加成）、取舍（有代价，同组互斥）、质变（改变攻击方式）、进阶（要先有对应质变）。</summary>
    public enum PerkKind { Value, Trade, Morph, Adv }

    /// <summary>传说好汉的大招，和辅助的技能（Bless 之后几种只给辅助用）。</summary>
    public enum UltKind
    {
        Thunder, Frost, Sweep, Haste, Heal, Bind, Snipe, Tornado, Meteor,
        Bless, Rush, Mend, Forge, Steal, Interest,
    }

    /// <summary>辅助在场时的光环，按场上该好汉星级累加。</summary>
    public enum AuraKind { None, Speed, Dmg, Charge, Heal, Coin, Interest }

    public sealed class HeroDef
    {
        public HeroId Id;
        public string Name, Nick, Art, Desc;
        public Role Kind;
        /// <summary>2 蓝（稀有）3 紫（史诗）4 橙（传说）。</summary>
        public int Rarity;
        public string Element = "物理";

        /// <summary>
        /// 技能：弹道种类、每发伤害系数（好汉攻击力的倍数）、冷却秒数、射程（近战才有限制）。
        /// 冷却按职业拉开：射手约 2 秒一轮齐射，战士 3~4 秒一套连击，炮手 5 秒，控制 6 秒，法师 12~15 秒一次持续施法，辅助 18~28 秒一次加持。
        /// </summary>
        public ShotKind Shot;
        public float Coef, Interval, Range = 99, Radius = 0.4f, Knock, Stun, StunChance, Slow;
        public int Count = 1, Chain;
        public string AtkName, AtkIcon, Noun;
        /// <summary>弹道、命中特效的色调（空 = 弹道自带颜色）。</summary>
        public string Tint;
        /// <summary>这位好汉自己的兵器弹道图（空 = 按弹道种类的通用图），图里兵器尖朝上；ProjSpin 为飞行中打旋。</summary>
        public string Proj;
        public bool ProjSpin;
        public float ProjSize = 1f;
        /// <summary>穿透递增伤害（如花荣每穿 1 怪增伤 18%）、天生持续灼烧/毒素倍率、是否附带 60% 减疗。</summary>
        public float PierceGrow, Dot;
        public bool AntiHeal;
        /// <summary>法师持续施法：持续秒数、每跳间隔；Coef 是每跳的伤害。</summary>
        public float Chan, Tick;
        /// <summary>辅助的技能：不打伤害，给友军加持。BuffV 是效果量。</summary>
        public UltKind? Buff;
        public float BuffV;

        /// <summary>大招：只有传说好汉有，局内强化抽到「大招」卡才解锁。UltCoef 是好汉攻击力的倍数。</summary>
        public UltKind Ult;
        public string UltName, UltIcon, UltTip;
        public float UltCoef, UltCd, UltRadius = 1.6f, UltStun;
        public int UltN = 1;

        /// <summary>10 级解锁的被动。</summary>
        public string PassiveName;
        public Eff PassiveEff;
        public float PassiveV;

        public AuraKind Aura;
        public float AuraV;

        public string Role => Defs.RoleName(Kind);
        public bool Physical => Element == "物理";
        public bool Melee => Range < 50;
        /// <summary>输出位：保底规则里辅助不算。</summary>
        public bool Carry => Kind != Sim.Role.Support;
        public string RarityName => Rarity >= 4 ? "传说" : Rarity == 3 ? "史诗" : "稀有";
        public bool HasUlt => Rarity >= 4;
        /// <summary>每秒对单体的期望输出（× 攻击力），战力估算与数值表核验用（持续施法按真实冷却周期计）。</summary>
        public float Dps => Buff.HasValue ? 0 : Coef * Count * (Chan > 0 ? Chan / Tick : 1f) / System.Math.Max(Interval, Chan + 0.1f);
    }

    public enum StageMode { Main, Daily, Escort, Coop, Endless }

    /// <summary>v1.5.0「天罡外传」第 11~20 章天时词条与无尽守寨每周轮换主题：真正影响战斗策略、鼓励切换 6 套配装与三系元素联招。</summary>
    public sealed class ChapterAffixDef
    {
        public string Name;
        public string ShortTag;
        public string Desc;
        public string Hint;
        public string TintHex;
        public string GlowHex;
        /// <summary>环境压迫参数：敌军移速倍率、物理额外减伤、首领/精英额外护甲、提前狂暴波数、额外先遣怪。</summary>
        public float EnemySpeedMul = 1f;
        public float EnemyPhysResistAdd;
        public float EnemyHpMul = 1f;
        public int ExtraScoutsPerWave;
        public int EarlyRageShift;
        /// <summary>策略破局红利：火借风势/雷火轰鸣/水雷感电/全元素反应伤害倍率、反应冷却倍率、暴伤/攻速/射手/炮手/开局银两。</summary>
        public float FireWindMul = 1f;
        public float FireThunderMul = 1f;
        public float WaterThunderMul = 1f;
        public float AllReactMul = 1f;
        public float ReactCdMul = 1f;
        public float CritDmgAdd;
        public float AllSpeedAdd;
        public float ArcherDmgAdd;
        public float BomberDmgAdd;
        public int BonusStartCoins;
        public bool StormShockPulse;
    }

    /// <summary>一波的兵种配比：累计阈值，Base + Grow × 波次，From 波起出现。</summary>
    public struct TroopMix
    {
        public EnemyKind Kind;
        public float Base, Grow;
        public int From;
        public TroopMix(EnemyKind k, float b, float g, int from) { Kind = k; Base = b; Grow = g; From = from; }
    }

    /// <summary>一关的配置。</summary>
    public sealed class LevelDef
    {
        public int No, Chapter, Index;
        public string Name, Intro, Bg = "battle_bg";
        public int Waves = 10, BossWave = 4, RageWave = 8;
        public int[] EliteWaves = { }, PorterWaves = { };
        public int PorterCount = 1;
        public EnemyKind[] EliteKinds = { EnemyKind.Elite };
        public EnemyKind BossKind = EnemyKind.Boss;
        public float BossMul = 1, HpMul = 1, AtkMul = 1, CountMul = 1;
        public TroopMix[] Troops = Defs.Mix1;
        /// <summary>关卡增益：某一职业伤害提高。</summary>
        public Role? BuffRole;
        public float BuffPct;
        public float WallHp = 6000;
        public int StartCoins = 100;
        /// <summary>v1.4.0 Sprint D3：极速波次跃迁起始波（默认 1；跃迁态为 3，开局直入第 3 波高潮）。</summary>
        public int StartWaveNo = 1;
        public StageMode Mode = StageMode.Main;
        /// <summary>v1.5.0「天罡外传」：第 11~20 章天时词条或无尽守寨本周主题词条（1~10 章为 null，零影响前 100 关）。</summary>
        public ChapterAffixDef Affix;
        /// <summary>无尽守寨所属周序号（仅 StageMode.Endless 使用）。</summary>
        public int EndlessWeek;
        /// <summary>v1.5.8 Sprint F2：战场可点击引爆的「官军火药桶」刷出波次与本关特色战术主题。</summary>
        public int[] KegWaves = { };
        public string StageTheme;
        public float KegDmgMul = 1f;
        public int KegBonusCoin = 15;

        public LevelDef WithStartWave(int startWave)
        {
            var copy = (LevelDef)MemberwiseClone();
            copy.StartWaveNo = System.Math.Max(1, System.Math.Min(System.Math.Max(1, Waves - 1), startWave));
            return copy;
        }
        public string Title => Mode == StageMode.Main ? $"第{No}关 · {Name}" : Name;
        public string BossName => Defs.Enemy(BossKind).Name;
        public bool IsChapterBoss => Index == 5 || Index == 10;
        /// <summary>本关主统领（逢5/10关为守关大首领，普通关为第4波领军精英统领，用于城门前展示与敌情）。</summary>
        public EnemyKind LeaderKind => BossWave > 0 ? BossKind : (EliteKinds != null && EliteKinds.Length > 0 ? EliteKinds[0] : EnemyKind.Elite);
        public string BuffText => BuffRole.HasValue ? $"{Defs.RoleName(BuffRole.Value)}伤害 +{(int)(BuffPct * 100 + 0.5f)}%" : "";
    }

    public enum EnemyKind
    {
        Soldier, Shield, Cavalry, Crossbow, Elite, Porter, Boss,
        Hawk, Armored, FireBomb, ChainHorse, Luan, ShiWen, HuYan, GaoQiu,
        Diver, Farmer, Hound, Rattan, Taoist, Berserker, Catapult, Lantern, Scout, Brute,
        HeTao, ZhuChaofeng, ZengKui, HanTao, LiuMenglong,
        WaterChief, CrossbowCapt, GoldenEagle, IronPagoda, HighPriest, GiantBrute, FireCart,
    }

    public enum EnemyRank { Minion, Elite, Boss }

    public sealed class EnemyDef
    {
        public EnemyKind Kind;
        public string Name, Art, Desc;
        public float Hp, Speed, WallDps, Size;
        public int Coin;
        /// <summary>远程兵停在这条线上放箭，不贴墙。</summary>
        public float StopY;
        public EnemyRank Rank;
        public bool Flying;
        /// <summary>受物理伤害减免；受法术（火、雷、风）伤害加成；被射手克制。</summary>
        public float PhysResist, MagicWeak, ArcherWeak;
        public bool Big => Rank != EnemyRank.Minion;
        public bool IsBoss => Rank == EnemyRank.Boss;
    }

    /// <summary>好汉专属强化。Star 为满星额外技能，只在合成满星时三选一；Ult 是传说「大招」卡；Finisher 是非传说「奥义」卡。</summary>
    public sealed class PerkDef
    {
        public string Id, Name, Desc;
        public HeroId Hero;
        public int Max = 1;
        public float Weight = 1;
        public Eff Eff;
        public float V;
        public bool Star, Ult, Finisher;
        /// <summary>好汉等级解锁的选项：1 = 5 级解锁选项，2 = 20 级解锁选项，3 = 15 级解锁专属选项；没到等级不进卡池。</summary>
        public int Opt;
        public PerkKind Kind;
        /// <summary>取舍卡的代价（V2 为负）。</summary>
        public bool Has2;
        public Eff Eff2;
        public float V2;
        /// <summary>进阶卡的前置强化；同一好汉 Group 相同的卡只能拿一张。</summary>
        public string Req, Group;
        /// <summary>v1.1.0 L4 职业通用阵营词条：场上存在对应职业好汉即可进池，对全队该职业好汉同时生效。</summary>
        public bool RoleGeneric;
        public Role GenericRole;
    }

    /// <summary>v1.1.0 第 3 波「智多星锦囊」局内随机天胡奇遇。</summary>
    public enum BoonKind { None = 0, CheapHaste = 1, FreeStarUp = 2, CritBurn = 3 }

    public sealed class BoonDef
    {
        public BoonKind Kind;
        public string Name, Tag, Desc, Icon;
    }

    /// <summary>战场坐标：1 单位 = 设计稿 100 像素，原点在 1080×1920 正中，y 朝上。</summary>
    public static class Layout
    {
        public const float HalfW = 5.4f;
        public const float WallRowY = -5.05f;
        public const float FrontRowY = -3.85f;
        public const float StopY = -3.05f;
        public const float SpawnY = 7.9f;
        /// <summary>出了寨门、走过这条线才会被锁定，让官军先涌进场地。</summary>
        public const float EngageY = 5.2f;
        /// <summary>替天行道的黄半圆：圆心在城墙中点，半径到战场左右边，只朝上。点选范围和实际命中用同一条。</summary>
        public static bool InLordRange(V2 p)
        {
            float dx = p.X;
            float dy = p.Y - WallRowY;
            if (dy < 0f) return false;
            return dx * dx + dy * dy <= HalfW * HalfW;
        }

        /// <summary>剑气从寨墙中点出手，刃口一路飞到半圆边上。</summary>
        public static readonly V2 LordOrigin = new V2(0f, WallRowY);

        /// <summary>刃口从寨主扫到 p 的秒数。伤害和画面都按这个时刻落下。</summary>
        public static float LordHitDelay(V2 p) => (p - LordOrigin).Len / Defs.LordWaveSpeed;

        /// <summary>剑气整段飞行时间：刃口到半圆边。</summary>
        public static float LordFlightTime => HalfW / Defs.LordWaveSpeed;

        public const float SlotGap = 1.36f;
        public const int BaseSlots = 7;
        public const int MaxSlots = 12;
        public const float RoadHalfW = 2.85f;
        public static readonly float[] GateX = { -3.05f, 3.05f };

        /// <summary>按纵坐标收束石板路半宽：刚出城门时对齐门洞，踏上大路后严格留在两侧路肩以内。</summary>
        public static float RoadMaxX(float y, float size = 1f)
        {
            float road = System.Math.Max(0.8f, RoadHalfW - size * 0.22f);
            if (y <= SpawnY - 1.35f) return road;
            float gate = GateX[1] + 0.16f;
            float t = M.Clamp01((y - (SpawnY - 1.35f)) / 0.85f);
            return road + (gate - road) * t;
        }

        public static V2 SlotPos(int i)
        {
            if (i < BaseSlots) return new V2((i - 3) * SlotGap, WallRowY);
            int[] cols = { 3, 1, 5, 2, 4 };
            return new V2((cols[i - BaseSlots] - 3) * SlotGap, FrontRowY);
        }
    }

    public static class Defs
    {
        /// <summary>
        /// 伤害系数 Coef 是好汉攻击力的倍数（寨主初始攻击 50）。每位好汉一个带冷却的技能，冷却越长单次越重，
        /// 同稀有度各职业每秒输出相近：射手单体稳定，战士近身爆发，炮手、法师吃范围，控制伤害低但控场，辅助不打伤害只加持。
        /// 稀有度越高同职业输出约高两成；传说好汉另有大招，要在局内强化里抽到才解锁。
        /// </summary>
        public static readonly HeroDef[] Heroes =
        {
            // ---------- 初始四人与早期入伙 ----------
            new HeroDef { Id = HeroId.HuaRong, Name = "花荣", Nick = "小李广", Kind = Sim.Role.Archer, Rarity = 3, Art = "hero_huarong",
                Shot = ShotKind.Arrow, Coef = 2.96f, Interval = 2.35f, Chain = 1, PierceGrow = 0.22f, AtkName = "穿云箭", AtkIcon = "wp_arrow_cloud", Proj = "wp_arrow_cloud", ProjSize = 1.12f, Tint = "58F2C8", Noun = "箭",
                PassiveName = "百步穿杨", PassiveEff = Eff.Crit, PassiveV = 0.18f, Desc = "一箭穿云，每穿透一敌伤害递增" },
            new HeroDef { Id = HeroId.LingZhen, Name = "凌振", Nick = "轰天雷", Kind = Sim.Role.Bomber, Rarity = 3, Art = "hero_lingzhen", Element = "火系",
                Shot = ShotKind.Bomb, Coef = 2.85f, Interval = 4.10f, Radius = 1.25f, Knock = 0.32f, AtkName = "霹雳重炮", AtkIcon = "wp_cannon_shell", Proj = "wp_cannon_shell", ProjSize = 1.08f, Tint = "FF7828", Noun = "重炮",
                PassiveName = "火药精通", PassiveEff = Eff.Area, PassiveV = 0.25f, Desc = "重型轰天巨炮，大口径震退敌潮" },
            new HeroDef { Id = HeroId.GongSun, Name = "公孙胜", Nick = "入云龙", Kind = Sim.Role.Mage, Rarity = 4, Art = "hero_gongsun", Element = "雷系",
                Shot = ShotKind.Lightning, Coef = 2.78f, Interval = 3.60f, Radius = 0.88f, Chain = 1, AtkName = "天罡雷链", AtkIcon = "fx_zap", Tint = "9AB8FF", Noun = "落雷",
                Ult = UltKind.Thunder, UltName = "五雷天罡", UltIcon = "fx_lightning", UltCoef = 2.8f, UltCd = 30, UltN = 8, UltStun = 1f, UltRadius = 1.15f,
                UltTip = "8道天雷劈向敌群\n每道麻痹1秒",
                PassiveName = "入云龙", PassiveEff = Eff.Chain, PassiveV = 2, Desc = "引一道天雷劈敌并跃迁传导，随强化进化连环雷网" },
            new HeroDef { Id = HeroId.WuSong, Name = "武松", Nick = "行者", Kind = Sim.Role.Fighter, Rarity = 3, Art = "hero_wusong",
                Shot = ShotKind.Punch, Coef = 3.15f, Interval = 3.15f, Range = 4.8f, Radius = 0.92f, Knock = 0.65f, AtkName = "打虎铁拳", AtkIcon = "wp_ironfist", Proj = "wp_ironfist", Tint = "FFB438", Noun = "铁拳",
                PassiveName = "景阳冈打虎", PassiveEff = Eff.Elite, PassiveV = 0.6f, Desc = "势大力沉一记重拳，震退贴墙敌军" },
            new HeroDef { Id = HeroId.ZhangQing, Name = "张清", Nick = "没羽箭", Kind = Sim.Role.Archer, Rarity = 3, Art = "hero_zhangqing",
                Shot = ShotKind.Stone, Coef = 2.71f, Interval = 2.15f, Radius = 0.32f, Chain = 2, AtkName = "飞石", AtkIcon = "wp_jade_stone", Proj = "wp_jade_stone", ProjSize = 1.04f, Tint = "5CE8FF", Noun = "飞石",
                PassiveName = "百发百中", PassiveEff = Eff.Chain, PassiveV = 2, Desc = "飞石在敌人之间弹射" },
            new HeroDef { Id = HeroId.LinChong, Name = "林冲", Nick = "豹子头", Kind = Sim.Role.Fighter, Rarity = 4, Art = "hero_linchong",
                Shot = ShotKind.Spear, Coef = 3.65f, Interval = 3.05f, Range = 6.2f, Radius = 0.76f, Knock = 0.30f, AtkName = "丈八蛇矛", AtkIcon = "wp_snakespear", Proj = "wp_snakespear", ProjSize = 1.32f, Tint = "54E2FF", Noun = "长枪",
                Ult = UltKind.Frost, UltName = "风雪山神庙", UltIcon = "fx_ice", UltCoef = 13.5f, UltCd = 30, UltRadius = 1.9f, UltStun = 2.5f,
                UltTip = "风雪冰封一片敌人\n冻住2.5秒",
                PassiveName = "禁军教头", PassiveEff = Eff.Crit, PassiveV = 0.2f, Desc = "长枪贯穿一列，攻击距离远" },
            new HeroDef { Id = HeroId.LuZhiShen, Name = "鲁智深", Nick = "花和尚", Kind = Sim.Role.Fighter, Rarity = 3, Art = "hero_luzhishen",
                Shot = ShotKind.Slam, Coef = 3.90f, Interval = 3.95f, Range = 5.2f, Radius = 1.2f, Knock = 0.55f, AtkName = "水磨禅杖", AtkIcon = "wp_staff", Proj = "wp_staff", ProjSize = 1.18f, Tint = "FFB038", Noun = "禅杖",
                PassiveName = "大闹五台山", PassiveEff = Eff.Speed, PassiveV = 0.2f, Desc = "浑铁禅杖腾空砸地，大范围震退" },
            new HeroDef { Id = HeroId.WuYong, Name = "吴用", Nick = "智多星", Kind = Sim.Role.Support, Rarity = 3, Art = "hero_wuyong", Element = "风系",
                Shot = ShotKind.Wind, Interval = 28f, Buff = UltKind.Bless, BuffV = 1f, AtkName = "运筹帷幄", AtkIcon = "prop_drum", Noun = "锦囊",
                Aura = AuraKind.Speed, AuraV = 0.04f,
                PassiveName = "锦囊妙计", PassiveEff = Eff.Coin, PassiveV = 15, Desc = "祝福输出好汉加攻速，在场提升全军攻速" },

            // ---------- 传说 ----------
            new HeroDef { Id = HeroId.LuJunyi, Name = "卢俊义", Nick = "玉麒麟", Kind = Sim.Role.Fighter, Rarity = 4, Art = "hero_lujunyi",
                Shot = ShotKind.Spear, Coef = 3.88f, Interval = 3.20f, Range = 6.0f, Radius = 0.8f, Knock = 0.32f, AtkName = "麒麟枪", AtkIcon = "wp_spear", Proj = "wp_spear", ProjSize = 1.34f, Tint = "FFC83A", Noun = "长枪",
                Ult = UltKind.Sweep, UltName = "麒麟踏阵", UltIcon = "fx_wave", UltCoef = 10.0f, UltCd = 30, UltN = 5,
                UltTip = "枪扫墙前一整排\n五段击飞",
                PassiveName = "麒麟镇岳", PassiveEff = Eff.Crit, PassiveV = 0.15f, Desc = "宽幅枪扫，一次挑翻一列" },
            new HeroDef { Id = HeroId.GuanSheng, Name = "关胜", Nick = "大刀", Kind = Sim.Role.Fighter, Rarity = 4, Art = "hero_guansheng",
                Shot = ShotKind.Slam, Coef = 4.53f, Interval = 3.85f, Range = 5.4f, Radius = 1.3f, Knock = 0.55f, AtkName = "青龙偃月刀", AtkIcon = "wp_broadsword", Proj = "wp_broadsword", ProjSize = 1.28f, Tint = "38F0A8", Noun = "大刀",
                Ult = UltKind.Sweep, UltName = "拖刀计", UltIcon = "fx_shock", UltCoef = 11.5f, UltCd = 30, UltN = 5,
                UltTip = "大刀横扫墙前\n五段重劈",
                PassiveName = "武圣遗风", PassiveEff = Eff.Elite, PassiveV = 0.5f, Desc = "偃月重刀腾空劈斩，范围大伤害高" },
            new HeroDef { Id = HeroId.YanQing, Name = "燕青", Nick = "浪子", Kind = Sim.Role.Archer, Rarity = 4, Art = "hero_yanqing",
                Shot = ShotKind.Arrow, Coef = 1.38f, Interval = 2.05f, Count = 3, AtkName = "连弩", AtkIcon = "wp_bolt_yanqing", Proj = "wp_bolt_yanqing", ProjSize = 1.04f, Tint = "FFD448", Noun = "弩箭",
                Ult = UltKind.Snipe, UltName = "一箭封喉", UltIcon = "fx_goldarrow", UltCoef = 11f, UltCd = 30,
                UltTip = "瞄准场上最强敌人\n一箭重创",
                PassiveName = "浪子连弩", PassiveEff = Eff.Speed, PassiveV = 0.2f, Desc = "唯一三连轻弩射手，场上满四位再添一矢" },
            new HeroDef { Id = HeroId.FanRui, Name = "樊瑞", Nick = "混世魔王", Kind = Sim.Role.Mage, Rarity = 4, Art = "hero_fanrui", Element = "风系",
                Shot = ShotKind.Wind, Coef = 1.02f, Interval = 12.0f, Chan = 3.75f, Tick = 0.25f, Radius = 1.25f, Slow = 1.5f, AtkName = "旋风咒", AtkIcon = "fx_smoke", Noun = "旋风", Tint = "5CE8B4",
                Ult = UltKind.Tornado, UltName = "飞沙走石", UltIcon = "fx_rock1", UltCoef = 9.0f, UltCd = 30, UltRadius = 2.2f, UltStun = 1f,
                UltTip = "龙卷风卷起敌群\n眩晕1秒",
                PassiveName = "混世魔王", PassiveEff = Eff.Dmg, PassiveV = 0.2f, Desc = "旋风缠住目标持续绞杀，范围减速" },
            new HeroDef { Id = HeroId.HuSanniang, Name = "扈三娘", Nick = "一丈青", Kind = Sim.Role.Control, Rarity = 4, Art = "hero_husanniang",
                Shot = ShotKind.Lasso, Coef = 3.01f, Interval = 3.45f, Radius = 1.05f, Stun = 1.6f, AtkName = "红锦缚龙索", AtkIcon = "wp_lasso", Proj = "wp_lasso", ProjSpin = true, Noun = "套索", Tint = "F03C38",
                Ult = UltKind.Bind, UltName = "阵前擒将", UltIcon = "ic_hand", UltCoef = 6.6f, UltCd = 30, UltN = 5, UltStun = 2.5f,
                UltTip = "同时套住5个敌人\n优先精英首领",
                PassiveName = "日月双刀", PassiveEff = Eff.Stun, PassiveV = 0.4f, Desc = "红锦长索锁敌并挥出双刀余劲，连精英首领也能缚住" },
            new HeroDef { Id = HeroId.AnDaoquan, Name = "安道全", Nick = "神医", Kind = Sim.Role.Support, Rarity = 4, Art = "hero_andaoquan", Element = "风系",
                Shot = ShotKind.Wind, Interval = 20f, Buff = UltKind.Mend, BuffV = 0.08f, AtkName = "妙手回春", AtkIcon = "ic_heart", Noun = "药", Tint = "8FF0A0",
                Aura = AuraKind.Heal,
                Ult = UltKind.Heal, UltName = "悬壶济世", UltIcon = "ic_heart", UltCoef = 0.3f, UltCd = 40,
                UltTip = "寨墙回复30%\n解除全部晕眩",
                PassiveName = "神医圣手", PassiveEff = Eff.Aura, PassiveV = 0.5f, Desc = "定时给寨墙回血，解除好汉晕眩" },
            new HeroDef { Id = HeroId.DaiZong, Name = "戴宗", Nick = "神行太保", Kind = Sim.Role.Support, Rarity = 4, Art = "hero_daizong",
                Shot = ShotKind.Stone, Interval = 20f, Buff = UltKind.Rush, BuffV = 0.3f, AtkName = "神行甲马", AtkIcon = "ic_fast", Noun = "甲马", Tint = "FFD84A",
                Aura = AuraKind.Charge, AuraV = 0.04f,
                Ult = UltKind.Haste, UltName = "日行千里", UltIcon = "ic_fast", UltCd = 35,
                UltTip = "全军攻速+60%\n持续8秒",
                PassiveName = "日行八百", PassiveEff = Eff.Aura, PassiveV = 0.5f, Desc = "给全队缩短冷却，在场冷却转得更快" },
            new HeroDef { Id = HeroId.QinMing, Name = "秦明", Nick = "霹雳火", Kind = Sim.Role.Bomber, Rarity = 4, Art = "hero_qinming", Element = "火系",
                Shot = ShotKind.Fireball, Coef = 3.40f, Interval = 4.45f, Radius = 1.3f, Dot = 0.45f, AtkName = "霹雳火陨", AtkIcon = "wp_flame_mace", Proj = "wp_flame_mace", ProjSize = 1.14f, Tint = "FF5E1E", Noun = "火陨",
                Ult = UltKind.Meteor, UltName = "霹雳天火", UltIcon = "fx_explode", UltCoef = 3.8f, UltCd = 30, UltN = 10, UltRadius = 1.2f,
                UltTip = "天降10颗火流星\n砸进敌群",
                PassiveName = "统制神威", PassiveEff = Eff.Area, PassiveV = 0.25f, Desc = "天降重型霹雳火陨，大招十颗天火洗地" },

            // ---------- 史诗 ----------
            new HeroDef { Id = HeroId.LiKui, Name = "李逵", Nick = "黑旋风", Kind = Sim.Role.Fighter, Rarity = 3, Art = "hero_likui",
                Shot = ShotKind.Punch, Coef = 3.10f, Interval = 3.20f, Range = 4.8f, Radius = 1.05f, Knock = 0.52f, AtkName = "旋风飞斧", AtkIcon = "wp_axe_spin", Proj = "wp_axe", ProjSpin = true, Tint = "38C8F0", Noun = "板斧",
                PassiveName = "黑旋风", PassiveEff = Eff.Area, PassiveV = 0.3f, Desc = "甩出沉重回旋板斧，击退近墙官军" },
            new HeroDef { Id = HeroId.QiaoDaoqing, Name = "乔道清", Nick = "幻魔君", Kind = Sim.Role.Mage, Rarity = 3, Art = "hero_qiaodaoqing", Element = "火系",
                Shot = ShotKind.Beam, Coef = 0.62f, Interval = 10.4f, Chan = 3.6f, Tick = 0.2f, Radius = 0.66f, AtkName = "火焰射线", AtkIcon = "fx_fireball", Noun = "射线", Tint = "FF8A2A",
                PassiveName = "幻术", PassiveEff = Eff.Crit, PassiveV = 0.15f, Desc = "喷出火焰射线持续灼烧，法伤克制重甲" },
            new HeroDef { Id = HeroId.ZhuWu, Name = "朱武", Nick = "神机军师", Kind = Sim.Role.Control, Rarity = 3, Art = "hero_zhuwu", Element = "风系",
                Shot = ShotKind.Wind, Coef = 2.10f, Interval = 5.4f, Radius = 1.55f, Slow = 3f, AtkName = "八阵图", AtkIcon = "wp_array_flag", Proj = "wp_array_flag", ProjSize = 1.06f, Noun = "阵法", Tint = "6CAEFF",
                PassiveName = "八门金锁", PassiveEff = Eff.Slow, PassiveV = 1f, Desc = "布阵困住一大片敌人，长时间减速" },
            new HeroDef { Id = HeroId.XuNing, Name = "徐宁", Nick = "金枪手", Kind = Sim.Role.Control, Rarity = 3, Art = "hero_xuning",
                Shot = ShotKind.Spear, Coef = 2.65f, Interval = 4.35f, Range = 6.8f, Radius = 0.72f, Slow = 2f, AtkName = "钩镰枪", AtkIcon = "wp_hookspear", Proj = "wp_hookspear", ProjSize = 1.20f, Noun = "钩镰", Tint = "FFD268",
                PassiveName = "金枪班", PassiveEff = Eff.Cav, PassiveV = 0.5f, Desc = "钩镰绊马，克制骑兵与连环马" },
            new HeroDef { Id = HeroId.ShanTinggui, Name = "单廷珪", Nick = "圣水将", Kind = Sim.Role.Mage, Rarity = 3, Art = "hero_shantinggui", Element = "水系",
                Shot = ShotKind.Beam, Coef = 0.60f, Interval = 10.4f, Chan = 3.6f, Tick = 0.2f, Radius = 0.68f, Slow = 1.5f, AtkName = "圣水射线", AtkIcon = "fx_icecrystal", Noun = "射线", Tint = "6FC8FF",
                PassiveName = "圣水灌顶", PassiveEff = Eff.Dmg, PassiveV = 0.2f, Desc = "水柱持续冲刷一条线，沿途减速" },
            new HeroDef { Id = HeroId.WeiDingguo, Name = "魏定国", Nick = "神火将", Kind = Sim.Role.Bomber, Rarity = 3, Art = "hero_weidingguo", Element = "火系",
                Shot = ShotKind.Bomb, Coef = 2.05f, Interval = 4.05f, Radius = 1.15f, Dot = 0.60f, AntiHeal = true, AtkName = "猛火油罐", AtkIcon = "wp_oil_jar", Proj = "wp_oil_jar", ProjSize = 1.08f, Noun = "火罐", Tint = "FF6422",
                PassiveName = "神火焚营", PassiveEff = Eff.Burn, PassiveV = 0.45f, Desc = "投出猛火油罐铺开火海，持续灼烧并减疗" },

            // ---------- 稀有 ----------
            new HeroDef { Id = HeroId.ShiXiu, Name = "石秀", Nick = "拼命三郎", Kind = Sim.Role.Fighter, Rarity = 2, Art = "hero_shixiu",
                Shot = ShotKind.Punch, Coef = 2.09f, Interval = 2.65f, Range = 4.8f, Radius = 0.72f, Knock = 0.34f, AtkName = "拼命快刀", AtkIcon = "wp_fast_sabre", Proj = "wp_fast_sabre", ProjSize = 1.08f, Tint = "D8EEFF", Noun = "利刃",
                PassiveName = "拼命三郎", PassiveEff = Eff.Crit, PassiveV = 0.2f, Desc = "寒钢快刀凌厉一斩，暴击极高" },
            new HeroDef { Id = HeroId.XieZhen, Name = "解珍", Nick = "两头蛇", Kind = Sim.Role.Archer, Rarity = 2, Art = "hero_xiezhen",
                Shot = ShotKind.Arrow, Coef = 2.40f, Interval = 2.20f, AtkName = "穿林猎弓", AtkIcon = "wp_arrow_hunt", Proj = "wp_arrow_hunt", ProjSize = 0.96f, Tint = "DCE8F2", Noun = "箭",
                PassiveName = "登州猎户", PassiveEff = Eff.Fly, PassiveV = 0.5f, Desc = "精准穿林单箭点杀，专克飞禽" },
            new HeroDef { Id = HeroId.XieBao, Name = "解宝", Nick = "双尾蝎", Kind = Sim.Role.Archer, Rarity = 2, Art = "hero_xiebao",
                Shot = ShotKind.Arrow, Coef = 1.76f, Interval = 2.45f, Chain = 1, Dot = 0.35f, AtkName = "倒钩毒叉", AtkIcon = "wp_fork", Proj = "wp_fork", ProjSize = 1.00f, Tint = "5AE868", Noun = "钢叉",
                PassiveName = "双尾剧毒", PassiveEff = Eff.Chain, PassiveV = 1, Desc = "毒叉穿透敌军并附带持续毒伤" },
            new HeroDef { Id = HeroId.MaLing, Name = "马灵", Nick = "神驹子", Kind = Sim.Role.Mage, Rarity = 2, Art = "hero_maling", Element = "金系",
                Shot = ShotKind.Stone, Coef = 2.27f, Interval = 3.30f, Radius = 0.98f, Stun = 0.8f, StunChance = 0.35f, AtkName = "金砖镇魔", AtkIcon = "wp_goldbrick", Proj = "wp_goldbrick", ProjSpin = true, Noun = "金砖", Tint = "FFD24A",
                PassiveName = "风火金印", PassiveEff = Eff.Area, PassiveV = 0.25f, Desc = "祭出镇魔金砖从天砸落，激起金光震波轰击一片并高几率击晕" },
            new HeroDef { Id = HeroId.KongLiang, Name = "孔亮", Nick = "独火星", Kind = Sim.Role.Bomber, Rarity = 2, Art = "hero_kongliang", Element = "火系",
                Shot = ShotKind.Bomb, Coef = 2.05f, Interval = 3.75f, Radius = 1.00f, AtkName = "独火雷", AtkIcon = "ic_bomb", Noun = "火雷",
                PassiveName = "星火燎原", PassiveEff = Eff.Area, PassiveV = 0.22f, Desc = "掷出一枚高爆独火雷，炸翻扎堆步卒" },
            new HeroDef { Id = HeroId.TangLong, Name = "汤隆", Nick = "金钱豹子", Kind = Sim.Role.Support, Rarity = 2, Art = "hero_tanglong",
                Shot = ShotKind.Stone, Interval = 24f, Buff = UltKind.Forge, BuffV = 0.4f, AtkName = "打造神兵", AtkIcon = "ic_gear", Noun = "神兵", Tint = "A8AEB8",
                Aura = AuraKind.Dmg, AuraV = 0.03f,
                PassiveName = "铁匠世家", PassiveEff = Eff.Aura, PassiveV = 0.5f, Desc = "定时打造神兵加伤害，在场提升全军伤害" },
            new HeroDef { Id = HeroId.SunErniang, Name = "孙二娘", Nick = "母夜叉", Kind = Sim.Role.Control, Rarity = 2, Art = "hero_sunerniang", Element = "风系",
                Shot = ShotKind.Wind, Coef = 1.67f, Interval = 5.6f, Radius = 1.3f, Slow = 2f, Stun = 1.2f, StunChance = 0.5f, AtkName = "蒙汗药", AtkIcon = "wp_drug_pouch", Proj = "wp_drug_pouch", ProjSpin = true, ProjSize = 0.88f, Noun = "药粉", Tint = "D27EFF",
                PassiveName = "十字坡", PassiveEff = Eff.Stun, PassiveV = 0.15f, Desc = "药粉迷倒一片" },
            new HeroDef { Id = HeroId.RuanXiaoqi, Name = "阮小七", Nick = "活阎罗", Kind = Sim.Role.Control, Rarity = 2, Art = "hero_ruanxiaoqi",
                Shot = ShotKind.Wind, Coef = 1.65f, Interval = 5.4f, Radius = 1.35f, Stun = 1.2f, AtkName = "天罗地网", AtkIcon = "wp_net", Proj = "wp_net", ProjSpin = true, Noun = "渔网", Tint = "D8C08A",
                PassiveName = "石碣水寨", PassiveEff = Eff.Area, PassiveV = 0.3f, Desc = "撒网定住一片小兵" },
            new HeroDef { Id = HeroId.ShiQian, Name = "时迁", Nick = "鼓上蚤", Kind = Sim.Role.Support, Rarity = 2, Art = "hero_shiqian",
                Shot = ShotKind.Arrow, Interval = 15f, Buff = UltKind.Steal, BuffV = 1f, AtkName = "顺手牵羊", AtkIcon = "ic_coins", Noun = "银两",
                Aura = AuraKind.Coin, AuraV = 0.1f,
                PassiveName = "飞檐走壁", PassiveEff = Eff.Aura, PassiveV = 0.5f, Desc = "定时偷银并破绽强敌，在场击杀多掉银两" },
            new HeroDef { Id = HeroId.JiangJing, Name = "蒋敬", Nick = "神算子", Kind = Sim.Role.Support, Rarity = 2, Art = "hero_jiangjing",
                Shot = ShotKind.Stone, Interval = 18f, Buff = UltKind.Interest, BuffV = 0.18f, AtkName = "神机妙算", AtkIcon = "ic_coins", Noun = "利息", Tint = "FFD24A",
                Aura = AuraKind.Interest, AuraV = 0.01f,
                PassiveName = "精打细算", PassiveEff = Eff.Aura, PassiveV = 0.5f, Desc = "结算利息并鼓舞攻速，在场银两生利息" },
        };

        public static HeroDef Hero(HeroId id) => Heroes[(int)id];
        public static int HeroCount => Heroes.Length;
        public static readonly int EffCount = System.Enum.GetValues(typeof(Eff)).Length;
        public const int RoleCount = 6;

        public static string RoleName(Role r)
        {
            switch (r)
            {
                case Sim.Role.Archer: return "射手";
                case Sim.Role.Bomber: return "炮手";
                case Sim.Role.Mage: return "法师";
                case Sim.Role.Fighter: return "战士";
                case Sim.Role.Control: return "控制";
                default: return "辅助";
            }
        }

        /// <summary>职业图标与主色。</summary>
        public static string RoleIcon(Role r) => "role_" + ((int)r);
        public static readonly string[] RoleColors = { "4FA3E0", "E0753A", "9B6BE0", "D8463A", "4CB86A", "E0B23A" };

        public static readonly Role[] RoleOrder = { Sim.Role.Fighter, Sim.Role.Archer, Sim.Role.Mage, Sim.Role.Bomber, Sim.Role.Control, Sim.Role.Support };

        static EnemyDef E(EnemyKind k, string name, string art, float hp, float speed, float dps, float size, int coin, string desc,
            EnemyRank rank = EnemyRank.Minion, float stopY = Layout.StopY)
            => new EnemyDef { Kind = k, Name = name, Art = art, Hp = hp, Speed = speed, WallDps = dps, Size = size, Coin = coin, Desc = desc, Rank = rank, StopY = stopY };

        public static readonly EnemyDef[] Enemies =
        {
            E(EnemyKind.Soldier, "官兵", "en_soldier", 72, 0.424f, 12, 0.95f, 16, "最常见的官军步卒，需多番射击方能击退"),
            new EnemyDef { Kind = EnemyKind.Shield, Name = "盾兵", Art = "en_shield", Hp = 164, Speed = 0.292f, WallDps = 18, Size = 1.15f, Coin = 32,
                Desc = "举着大盾，减免物理伤害，怕法术轰击", PhysResist = 0.28f, MagicWeak = 0.30f, StopY = Layout.StopY },
            E(EnemyKind.Cavalry, "骑兵", "en_cavalry", 64, 0.672f, 11, 1.15f, 24, "跑得最快，冲到墙下才停"),
            E(EnemyKind.Crossbow, "弩手", "en_crossbow", 56, 0.409f, 11, 0.95f, 22, "停在半路放箭，近战够不着", stopY: 0.6f),
            E(EnemyKind.Elite, "教头", "en_elite", 1020, 0.310f, 70, 1.6f, 200, "官军教头，血厚攻高", EnemyRank.Elite),
            E(EnemyKind.Porter, "生辰纲", "en_porter", 480, 0.365f, 0, 1.25f, 120, "挑着财宝的脚夫，只在劫生辰纲时出现"),
            E(EnemyKind.Boss, "黄安", "en_boss", 5800, 0.295f, 185, 2.6f, 320, "济州团练使，首个来犯的官军首领", EnemyRank.Boss),
            new EnemyDef { Kind = EnemyKind.Hawk, Name = "鹰隼", Art = "en_hawk", Hp = 46, Speed = 0.585f, WallDps = 11, Size = 0.9f, Coin = 20,
                Desc = "飞行单位，战士打不到，射手克制", Flying = true, ArcherWeak = 0.45f, StopY = Layout.StopY + 0.5f },
            new EnemyDef { Kind = EnemyKind.Armored, Name = "铁甲兵", Art = "en_armored", Hp = 180, Speed = 0.292f, WallDps = 20, Size = 1.15f, Coin = 40,
                Desc = "重甲：大幅减免物理伤害，怕火雷风法术", PhysResist = 0.45f, MagicWeak = 0.40f, StopY = Layout.StopY },
            E(EnemyKind.FireBomb, "火药兵", "en_firebomb", 68, 0.585f, 195, 0.95f, 28, "冲到墙下自爆；半路击杀会炸伤身边官军"),
            new EnemyDef { Kind = EnemyKind.ChainHorse, Name = "连环马", Art = "en_chainhorse", Hp = 860, Speed = 0.351f, WallDps = 64, Size = 1.7f, Coin = 180,
                Desc = "铁索相连的重骑，物理减伤，钩镰与法术克制", Rank = EnemyRank.Elite, PhysResist = 0.35f, MagicWeak = 0.20f, StopY = Layout.StopY },
            E(EnemyKind.Luan, "栾廷玉", "en_luan", 6800, 0.295f, 180, 2.6f, 360, "祝家庄教师，飞锤砸晕好汉", EnemyRank.Boss),
            E(EnemyKind.ShiWen, "史文恭", "en_shiwen", 7600, 0.255f, 175, 2.6f, 400, "曾头市教师，冲锋突进，残血狂暴", EnemyRank.Boss),
            E(EnemyKind.HuYan, "呼延灼", "en_huyan", 8400, 0.285f, 180, 2.7f, 440, "双鞭将，不断召来连环骑兵", EnemyRank.Boss),
            E(EnemyKind.GaoQiu, "高俅", "en_gaoqiu", 10200, 0.280f, 190, 2.6f, 480, "殿帅府太尉，踢火球砸墙，带护盾", EnemyRank.Boss),
            E(EnemyKind.Diver, "水鬼", "en_diver", 64, 0.482f, 12, 0.95f, 24, "时不时潜进水里，潜着时刀枪不入"),
            E(EnemyKind.Farmer, "庄客", "en_farmer", 48, 0.526f, 9, 0.9f, 14, "祝家庄的庄客，扛着钉耙成群涌来"),
            E(EnemyKind.Hound, "恶犬", "en_hound", 26, 0.833f, 6, 0.75f, 8, "两条一群，跑得飞快"),
            new EnemyDef { Kind = EnemyKind.Rattan, Name = "藤牌手", Art = "en_rattan", Hp = 80, Speed = 0.351f, WallDps = 15, Size = 1.05f, Coin = 30,
                Desc = "藤牌能挡下最先的两次攻击，并减免物理伤害", PhysResist = 0.20f, StopY = Layout.StopY },
            E(EnemyKind.Taoist, "妖道", "en_taoist", 84, 0.365f, 10, 1.0f, 36, "站在后面作法，给身边官军回血", stopY: 1.6f),
            E(EnemyKind.Berserker, "敢死刀手", "en_berserker", 112, 0.438f, 18, 1.0f, 32, "残血时拼命：两秒内受伤减半，狂奔冲墙"),
            new EnemyDef { Kind = EnemyKind.Catapult, Name = "投石车", Art = "en_catapult", Hp = 220, Speed = 0.234f, WallDps = 28, Size = 1.4f, Coin = 52,
                Desc = "远远停下抛石砸墙，打不退", PhysResist = 0.25f, StopY = 2.8f },
            new EnemyDef { Kind = EnemyKind.Lantern, Name = "孔明灯", Art = "en_lantern", Hp = 42, Speed = 0.380f, WallDps = 165, Size = 0.9f, Coin = 20,
                Desc = "飘到墙上就炸，战士够不着，射手克制", Flying = true, ArcherWeak = 0.45f, StopY = Layout.StopY + 0.5f },
            E(EnemyKind.Scout, "斥候", "en_scout", 54, 0.628f, 11, 0.9f, 22, "挨打时常常闪身躲开，往前一窜"),
            E(EnemyKind.Brute, "力士", "en_brute", 250, 0.278f, 24, 1.35f, 44, "背篓里藏着三个官兵，打倒就跳出来"),
            E(EnemyKind.HeTao, "何涛", "en_hetao", 5200, 0.295f, 180, 2.6f, 300, "济州缉捕使臣，驾车船而来，召唤水鬼", EnemyRank.Boss),
            E(EnemyKind.ZhuChaofeng, "祝朝奉", "en_zhucf", 6800, 0.285f, 175, 2.6f, 340, "祝家庄庄主，坐轿撒钱，买来金光护体", EnemyRank.Boss),
            E(EnemyKind.ZengKui, "曾魁", "en_zengkui", 7600, 0.235f, 175, 2.6f, 380, "曾家四虎，骑猛虎扑跃突进", EnemyRank.Boss),
            new EnemyDef { Kind = EnemyKind.HanTao, Name = "韩滔", Art = "en_hantao", Hp = 8600, Speed = 0.285f, WallDps = 180, Size = 2.7f, Coin = 420,
                Desc = "百胜将，推铁头撞车猛撞寨墙，物理减伤", Rank = EnemyRank.Boss, PhysResist = 0.35f, MagicWeak = 0.25f, StopY = Layout.StopY },
            E(EnemyKind.LiuMenglong, "刘梦龙", "en_liuml", 10000, 0.265f, 190, 2.7f, 460, "水军节度使，推云梯楼车，楼上弓手齐射", EnemyRank.Boss, stopY: 0.4f),

            // ---------- 9大水浒特色精英矩阵（补充7种全新章节精英，与教头/连环马构成3×3满屏图鉴） ----------
            E(EnemyKind.WaterChief, "水军统制", "en_waterchief", 920, 0.365f, 72, 1.6f, 200, "水泊官军头目，周期潜入水下刀枪不入并突进破墙", EnemyRank.Elite),
            new EnemyDef { Kind = EnemyKind.CrossbowCapt, Name = "神臂弩统领", Art = "en_crossbowcapt", Hp = 880, Speed = 0.310f, WallDps = 62, Size = 1.6f, Coin = 200,
                Desc = "半路立盾架起神臂重弩连射寨墙，近战够不着，怕法术轰击", Rank = EnemyRank.Elite, MagicWeak = 0.25f, StopY = 0.8f },
            new EnemyDef { Kind = EnemyKind.GoldenEagle, Name = "披甲金雕王", Art = "en_goldeneagle", Hp = 760, Speed = 0.510f, WallDps = 66, Size = 1.65f, Coin = 200,
                Desc = "披挂铁羽的巨型战雕高速扑城，战士打不到，射手克制", Rank = EnemyRank.Elite, Flying = true, ArcherWeak = 0.45f, StopY = Layout.StopY + 0.5f },
            new EnemyDef { Kind = EnemyKind.IronPagoda, Name = "铁浮屠重卫", Art = "en_ironpagoda", Hp = 1120, Speed = 0.295f, WallDps = 74, Size = 1.75f, Coin = 210,
                Desc = "重铁铠挡下最先的两次攻击，大幅减免物理伤害，怕火雷风法术", Rank = EnemyRank.Elite, PhysResist = 0.45f, MagicWeak = 0.40f, StopY = Layout.StopY },
            new EnemyDef { Kind = EnemyKind.HighPriest, Name = "护法妖师", Art = "en_highpriest", Hp = 860, Speed = 0.295f, WallDps = 52, Size = 1.6f, Coin = 200,
                Desc = "站在后面作法，给身边官军回血并加速冲锋", Rank = EnemyRank.Elite, MagicWeak = 0.20f, StopY = 1.6f },
            new EnemyDef { Kind = EnemyKind.GiantBrute, Name = "背嵬巨力士", Art = "en_giantbrute", Hp = 1080, Speed = 0.300f, WallDps = 76, Size = 1.75f, Coin = 210,
                Desc = "铁篓里藏着敢死刀手，减免物理伤害，打倒就跳出来狂奔冲墙", Rank = EnemyRank.Elite, PhysResist = 0.25f, StopY = Layout.StopY },
            new EnemyDef { Kind = EnemyKind.FireCart, Name = "神火轰天车", Art = "en_firecart", Hp = 920, Speed = 0.220f, WallDps = 60, Size = 1.8f, Coin = 220,
                Desc = "远远停下抛石砸墙，自带护盾并减免物理伤害，怕法术轰击", Rank = EnemyRank.Elite, PhysResist = 0.30f, MagicWeak = 0.25f, StopY = 2.4f },
        };

        public static EnemyDef Enemy(EnemyKind k) => Enemies[(int)k];

        public static PerkDef[] Perks { get; private set; } = BuildPerks();

        struct PerkSpec
        {
            public string Name;
            public Eff Eff, Eff2;
            public float V, V2;
            public int Max;
            public bool Has2, Raw;
        }

        static PerkSpec S(string name, Eff e, float v, int max = 1) =>
            new PerkSpec { Name = name, Eff = e, V = v, Max = max };

        static PerkSpec C(string name, Eff e, float v, Eff e2, float v2, int max = 1) =>
            new PerkSpec { Name = name, Eff = e, V = v, Has2 = true, Eff2 = e2, V2 = v2, Max = max, Raw = true };

        /// <summary>
        /// 每位好汉 7 条核心专属（前 4 条进局内强化三选一，后 3 条为 4 星合成免费大奖）+ 等级解锁专属 + 职业定制取舍/流派质变链。
        /// 全职业严格遵循「同档等值预算（常规卡 ~+62%、取舍税后 ~+76%、满星 ~+105%）+ 职业特性本味（法师修法术连锁/折射/回气，辅助修扩格/加持/破绽）」。
        /// </summary>
        static PerkDef[] BuildPerks()
        {
            var list = new List<PerkDef>();
            void Add(HeroId h, params PerkSpec[] ps)
            {
                var d = Hero(h);
                string key = d.Art.Substring(5);
                for (int i = 0; i < ps.Length; i++)
                {
                    var sp = ps[i];
                    bool star = i >= 4;
                    var (e, v) = sp.Raw ? (sp.Eff, sp.V) : Adapt(d, sp.Eff, sp.V);
                    if (!star && !sp.Raw) v *= Boost(e);
                    Eff e2 = sp.Eff2;
                    float v2 = sp.V2;
                    string desc = sp.Has2
                        ? $"{SingleLineEff(h, e, v)}\n{SingleLineEff(h, e2, v2)}"
                        : EffText(h, e, v);
                    list.Add(new PerkDef
                    {
                        Id = key + "_" + i, Hero = h, Name = sp.Name, Eff = e, V = v,
                        Has2 = sp.Has2, Eff2 = e2, V2 = v2,
                        Max = star ? 1 : sp.Max, Star = star,
                        Group = !star && e == Eff.Count && !sp.Has2 && d.Kind != Sim.Role.Support && d.Chan <= 0 ? "volley" : null,
                        Weight = !star && e == Eff.Count && !sp.Has2 ? 0.80f : 1f,
                        Desc = desc,
                    });
                }
                bool sup = d.Kind == Sim.Role.Support;
                var kit = HeroKits.Of(h);
                string surge = OptNames.Surge[(int)h];
                list.Add(new PerkDef
                {
                    Id = key + "_surge", Hero = h, Name = surge, Opt = 1, Weight = 1.3f,
                    Eff = sup ? Eff.UltPow : Eff.Surge, V = sup ? 0.50f : SurgeChance,
                    Has2 = sup, Eff2 = Eff.UltCd, V2 = sup ? 0.22f : 0f,
                    Desc = sup ? "加持效力 +50%\n技能冷却 -22%" : $"{Pct(SurgeChance)} 触发巨型{d.Noun ?? "攻击"}\n该击伤害 +{Pct(SurgeDmg - 1f)}",
                });
                list.Add(new PerkDef
                {
                    Id = key + "_top", Hero = h, Name = sup ? "首席军师" : "最强" + (d.Noun ?? "一击"), Opt = 2, Weight = 1.3f,
                    Eff = sup ? Eff.Aura : Eff.Top, V = sup ? 0.55f : TopDmg,
                    Has2 = sup, Eff2 = Eff.UltPow, V2 = sup ? 0.35f : 0f,
                    Desc = sup ? "在场光环 +55%\n加持效力 +35%" : $"场上最高星{d.Name}\n最终伤害 +{Pct(TopDmg)}",
                });
                list.Add(new PerkDef
                {
                    Id = key + "_opt15", Hero = h, Name = kit.Opt15Name, Opt = 3, Weight = 1.45f,
                    Eff = kit.Opt15Eff, V = kit.Opt15V,
                    Has2 = kit.Opt15V2 > 0f, Eff2 = kit.Opt15Eff2, V2 = kit.Opt15V2,
                    Desc = kit.Opt15Desc,
                });
                if (d.HasUlt)
                    list.Add(new PerkDef
                    {
                        Id = key + "_ult", Hero = h, Name = d.UltName, Eff = Eff.UltPow, Ult = true, Weight = 2.4f,
                        Desc = $"{d.UltTip}\n冷却 {d.UltCd:0} 秒",
                    });
                else
                    list.Add(new PerkDef
                    {
                        Id = key + "_aoyi", Hero = h, Name = AwakenName(h), Eff = sup ? Eff.Aura : Eff.Dmg, V = 0f,
                        Finisher = true, Weight = 2.4f,
                        Desc = sup
                            ? $"光环与加持 +{Pct(AwakenAuraBonus)}\n号令回转 +{Pct(AwakenSpeedBonus)}\n当场触发本命加持"
                            : d.Kind == Sim.Role.Mage
                                ? $"法术终伤 +{Pct(AwakenDmgBonus)}\n回气速率 +{Pct(AwakenSpeedBonus)}\n每3轮追加法象轰击"
                                : $"最终伤害 +{Pct(AwakenDmgBonus)}\n{SpeedLabel(d.Kind)} +{Pct(AwakenSpeedBonus)}\n每3轮追加本命弹幕",
                    });
                AddPlays(list, d, key);
            }

            // ---------- 射手（5位：拉弓攻速 · 箭矢齐射 · 贯穿弹射 · 弱点暴击） ----------
            Add(HeroId.HuaRong,
                S("连珠箭", Eff.Count, 1, 1), C("一箭双穿", Eff.Chain, 1, Eff.Dmg, 0.22f, 2), C("鹰眼", Eff.Crit, 0.22f, Eff.Dmg, 0.26f, 1), S("强弓", Eff.Dmg, 0.25f, 2),
                S("箭神", Eff.Dmg, 0.8f, 1), S("疾风连射", Eff.Speed, 0.5f, 1), S("箭如雨下", Eff.Count, 1, 1));
            Add(HeroId.ZhangQing,
                C("连环飞石", Eff.Chain, 2, Eff.Dmg, 0.20f, 2), C("石破天惊", Eff.Stun, 0.24f, Eff.Dmg, 0.26f, 1), S("飞蝗石", Eff.Dmg, 0.25f, 2), S("快手", Eff.Speed, 0.30f, 1),
                S("漫天花雨", Eff.Chain, 3, 1), S("金石为开", Eff.Dmg, 0.8f, 1), S("连珠不绝", Eff.Count, 1, 1));
            Add(HeroId.YanQing,
                S("扩充箭匣", Eff.Count, 2, 1), C("破甲箭", Eff.Chain, 1, Eff.Dmg, 0.22f, 2), C("百步", Eff.Crit, 0.22f, Eff.Dmg, 0.26f, 1), S("劲弩", Eff.Dmg, 0.25f, 2),
                S("万箭", Eff.Count, 2, 1), S("封喉", Eff.UltPow, 1f, 1), S("燕子三抄水", Eff.Speed, 0.5f, 1));
            Add(HeroId.XieZhen,
                S("双弦猎箭", Eff.Count, 1, 1), C("猎鹰", Eff.Fly, 0.70f, Eff.Dmg, 0.24f, 1), S("强弓", Eff.Dmg, 0.25f, 2), C("穿杨", Eff.Chain, 1, Eff.Dmg, 0.22f, 1),
                S("打虎", Eff.Elite, 1.5f, 1), S("猎神", Eff.Dmg, 0.8f, 1), S("箭雨", Eff.Count, 1, 1));
            Add(HeroId.XieBao,
                S("双叉齐投", Eff.Count, 1, 1), C("穿刺", Eff.Chain, 1, Eff.Dmg, 0.22f, 2), S("猛叉", Eff.Dmg, 0.25f, 2), C("蝎尾", Eff.Stun, 0.22f, Eff.Dmg, 0.26f, 1),
                S("贯日", Eff.Chain, 3, 1), S("双尾", Eff.Dmg, 0.8f, 1), S("飞叉阵", Eff.Count, 1, 1));

            // ---------- 炮手（4位：重炮口径 · 子母分裂 · 装填提速 · 焦土火海） ----------
            Add(HeroId.LingZhen,
                S("双联重炮", Eff.Count, 1, 1), C("火药加倍", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("子母巨弹", Eff.Split, 1, Eff.Dmg, 0.18f, 1), S("火炮改良", Eff.Dmg, 0.25f, 2),
                S("子母连环", Eff.Count, 1, 1), S("震天雷", Eff.Dmg, 0.8f, 1), S("炮火连天", Eff.Speed, 0.5f, 1));
            Add(HeroId.QinMing,
                S("双星火陨", Eff.Count, 1, 1), C("烈焰", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), S("狼牙", Eff.Dmg, 0.25f, 2), S("暴躁", Eff.Speed, 0.30f, 1),
                S("天火", Eff.Dmg, 0.8f, 1), S("火流星", Eff.UltPow, 1f, 1), S("焚城", Eff.Area, 0.6f, 1));
            Add(HeroId.WeiDingguo,
                S("双罐猛火", Eff.Count, 1, 1), C("爆燃", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), S("神火", Eff.Dmg, 0.25f, 2), C("子母火罐", Eff.Split, 1, Eff.Dmg, 0.18f, 1),
                S("火龙", Eff.Burn, 1.2f, 1), S("焚天", Eff.Dmg, 0.8f, 1), S("连环罐", Eff.Count, 1, 1));
            Add(HeroId.KongLiang,
                S("双响火雷", Eff.Count, 1, 1), C("猛火加料", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("子母火雷", Eff.Split, 1, Eff.Dmg, 0.18f, 1), S("急促引线", Eff.Speed, 0.30f, 2),
                S("燎原", Eff.Dmg, 0.8f, 1), S("星火", Eff.Count, 1, 1), S("火海", Eff.Area, 0.6f, 1));

            // ---------- 法师（5位：连锁跃迁 · 射线折射 · 法阵规模 · 凝神回气 —— 零物理攻速词条！） ----------
            Add(HeroId.GongSun,
                S("双道天雷", Eff.Count, 1, 1), C("雷鸣增幅", Eff.Chain, 2, Eff.Dmg, 0.20f, 2), C("掌心麻痹", Eff.Stun, 0.24f, Eff.Dmg, 0.26f, 1), S("天雷", Eff.Dmg, 0.25f, 2),
                S("九天雷劫", Eff.Chain, 4, 1), S("雷霆万钧", Eff.Dmg, 0.8f, 1), S("五雷正法", Eff.UltPow, 1f, 1));
            Add(HeroId.FanRui,
                C("狂风", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("走石", Eff.Stun, 0.22f, Eff.Dmg, 0.26f, 1), S("魔焰", Eff.Dmg, 0.25f, 2), C("迷阵", Eff.Slow, 1.2f, Eff.Count, 1f, 1),
                S("混世", Eff.Dmg, 0.8f, 1), S("飞沙", Eff.UltPow, 1f, 1), S("魔王", Eff.Area, 0.6f, 1));
            Add(HeroId.QiaoDaoqing,
                S("真火", Eff.Dmg, 0.25f, 2), C("火海", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("幻影", Eff.Count, 1.5f, Eff.Dmg, 0.20f, 1), S("凝神回气", Eff.Speed, 0.30f, 1),
                S("炼狱", Eff.Dmg, 0.8f, 1), S("天火焚营", Eff.Area, 0.6f, 1), S("幻魔", Eff.Count, 2f, 1));
            Add(HeroId.ShanTinggui,
                C("浪涌", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("寒水", Eff.Slow, 1.2f, Eff.Dmg, 0.26f, 1), S("水龙", Eff.Dmg, 0.25f, 2), S("玄水回气", Eff.Speed, 0.30f, 1),
                S("狂澜", Eff.Count, 2f, 1), S("圣水", Eff.Dmg, 0.8f, 1), S("沧海", Eff.Area, 0.6f, 1));
            Add(HeroId.MaLing,
                S("双印金砖", Eff.Count, 1, 1), C("金印扩阵", Eff.Area, 0.38f, Eff.Dmg, 0.18f, 2), C("镇压", Eff.Stun, 0.22f, Eff.Dmg, 0.26f, 1), C("金光弹射", Eff.Chain, 1, Eff.Dmg, 0.22f, 2),
                S("破阵", Eff.Dmg, 0.8f, 1), S("千钧金印", Eff.Area, 0.6f, 1), S("法相金身", Eff.Speed, 0.5f, 1));

            // ---------- 战士（7位：多段连斩 · 刀气枪芒 · 破甲重创 · 近战死斗 —— 与射手数量梯度完全拉平！） ----------
            Add(HeroId.WuSong,
                S("连环铁拳", Eff.Count, 1, 1), S("三碗不过冈", Eff.Speed, 0.30f, 2), S("打虎", Eff.Elite, 0.85f, 1), S("铁臂", Eff.Dmg, 0.25f, 2),
                S("醉拳", Eff.Speed, 0.5f, 1), S("天伤星", Eff.Dmg, 0.8f, 1), S("醉打蒋门神", Eff.Count, 1, 1));
            Add(HeroId.LinChong,
                C("枪及百步", Eff.Range, 1.6f, Eff.Dmg, 0.28f, 2), C("豹子头", Eff.Crit, 0.22f, Eff.Dmg, 0.26f, 1), C("林教头", Eff.Slow, 1.5f, Eff.Dmg, 0.26f, 1), S("枪出如龙", Eff.Dmg, 0.25f, 2),
                S("雪夜上梁山", Eff.Dmg, 0.8f, 1), S("风雪", Eff.UltPow, 1f, 1), S("枪挑", Eff.Speed, 0.5f, 1));
            Add(HeroId.LuZhiShen,
                C("禅杖横扫", Eff.Area, 0.38f, Eff.Dmg, 0.18f, 2), S("大闹野猪林", Eff.Speed, 0.30f, 2), S("拳打镇关西", Eff.Elite, 0.85f, 1), S("金刚", Eff.Dmg, 0.25f, 2),
                S("倒拔杨柳", Eff.Speed, 0.5f, 1), S("怒目金刚", Eff.Dmg, 0.8f, 1), S("坐化", Eff.Area, 0.6f, 1));
            Add(HeroId.LuJunyi,
                C("横扫千军", Eff.Area, 0.38f, Eff.Dmg, 0.18f, 2), S("棍棒无双", Eff.Dmg, 0.25f, 2), C("玉麒麟", Eff.Crit, 0.22f, Eff.Dmg, 0.26f, 1), S("疾枪", Eff.Speed, 0.30f, 1),
                S("枪棒天下", Eff.Dmg, 0.8f, 1), S("踏阵", Eff.UltPow, 1f, 1), S("麒麟", Eff.Speed, 0.5f, 1));
            Add(HeroId.GuanSheng,
                C("偃月斩", Eff.Area, 0.38f, Eff.Dmg, 0.18f, 2), S("斩将", Eff.Elite, 0.85f, 1), S("赤面", Eff.Dmg, 0.25f, 2), S("快刀", Eff.Speed, 0.30f, 1),
                S("青龙出水", Eff.Dmg, 0.8f, 1), S("拖刀斩", Eff.UltPow, 1f, 1), S("刀气纵横", Eff.Area, 0.6f, 1));
            Add(HeroId.LiKui,
                S("双斧同掷", Eff.Count, 1, 1), C("旋风", Eff.Area, 0.38f, Eff.Dmg, 0.18f, 2), S("莽撞", Eff.Speed, 0.30f, 2), S("砍杀", Eff.Dmg, 0.25f, 2),
                S("杀四虎", Eff.Elite, 1.5f, 1), S("卷地黑风", Eff.Count, 1, 1), S("铁牛", Eff.Dmg, 0.8f, 1));
            Add(HeroId.ShiXiu,
                S("拼命连斩", Eff.Count, 1, 1), S("快刀", Eff.Speed, 0.30f, 2), C("死战到底", Eff.Crit, 0.22f, Eff.Dmg, 0.26f, 1), S("劈砍", Eff.Dmg, 0.25f, 2),
                S("三郎", Eff.Dmg, 0.8f, 1), S("不要命", Eff.Speed, 0.5f, 1), S("劫法场", Eff.Count, 1, 1));

            // ---------- 控制（5位：封路扩阵 · 硬控延长 · 破阵易伤 · 克制锁拿 —— 零纯控0伤废卡！） ----------
            Add(HeroId.HuSanniang,
                S("双索齐飞", Eff.Count, 1, 1), S("双刀", Eff.Dmg, 0.25f, 2), C("缚", Eff.Stun, 0.45f, Eff.Dmg, 0.26f, 1), C("擒将", Eff.Elite, 0.75f, Eff.Dmg, 0.22f, 1),
                S("红锦", Eff.Count, 1, 1), S("擒王", Eff.UltPow, 1f, 1), S("胭脂马", Eff.Speed, 0.5f, 1));
            Add(HeroId.ZhuWu,
                C("阵眼", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("困阵", Eff.Slow, 1.4f, Eff.Dmg, 0.24f, 2), C("锁阵", Eff.Stun, 0.22f, Eff.Dmg, 0.26f, 1), S("军师", Eff.Dmg, 0.25f, 1),
                S("金锁", Eff.Dmg, 0.8f, 1), S("奇门", Eff.Area, 0.6f, 1), S("遁甲", Eff.Speed, 0.5f, 1));
            Add(HeroId.XuNing,
                C("钩镰", Eff.Cav, 0.75f, Eff.Dmg, 0.24f, 2), S("枪法纯熟", Eff.Dmg, 0.25f, 2), C("绊马", Eff.Stun, 0.24f, Eff.Dmg, 0.26f, 1), C("长钩", Eff.Range, 1.6f, Eff.Dmg, 0.28f, 1),
                C("破连环", Eff.Cav, 1.2f, Eff.Dmg, 0.40f, 1), S("枪阵", Eff.Dmg, 0.8f, 1), S("金枪手", Eff.Speed, 0.5f, 1));
            Add(HeroId.SunErniang,
                C("加量", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("药力", Eff.Stun, 0.24f, Eff.Dmg, 0.26f, 1), S("毒雾", Eff.Dmg, 0.25f, 2), C("迷香", Eff.Slow, 1.4f, Eff.Dmg, 0.24f, 1),
                S("黑店", Eff.Stun, 0.45f, 1), S("夜叉", Eff.Dmg, 0.8f, 1), S("迷魂", Eff.Area, 0.6f, 1));
            Add(HeroId.RuanXiaoqi,
                C("大网", Eff.Area, 0.36f, Eff.Dmg, 0.18f, 2), C("缠", Eff.Stun, 0.45f, Eff.Dmg, 0.26f, 1), S("水性", Eff.Speed, 0.30f, 2), S("阎罗", Eff.Dmg, 0.25f, 1),
                S("网罗四方", Eff.Dmg, 0.8f, 1), S("捞鱼", Eff.Area, 0.6f, 1), S("浪里", Eff.Speed, 0.5f, 1));

            // ---------- 辅助（6位：广域传令 · 光环倍增 · 号令回转 · 聚财破绽 —— 零攻速/零平A伤害词条！） ----------
            Add(HeroId.WuYong,
                S("运筹", Eff.Aura, 0.50f, 2), S("羽扇纶巾", Eff.UltPow, 0.50f, 2), C("智多星", Eff.Aura, 0.32f, Eff.Coin, 28f, 1), C("广发锦囊", Eff.Count, 1f, Eff.UltCd, 0.14f, 1),
                S("智取", Eff.Aura, 0.8f, 1), S("帷幄", Eff.UltPow, 0.8f, 1), S("吴学究", Eff.Count, 1f, 1));
            Add(HeroId.AnDaoquan,
                S("金针", Eff.Aura, 0.50f, 2), S("药王", Eff.UltPow, 0.50f, 2), S("回春", Eff.UltCd, 0.25f, 1), C("悬壶广济", Eff.Count, 1f, Eff.Aura, 0.28f, 1),
                S("华佗再世", Eff.Aura, 0.8f, 1), S("起死回生", Eff.UltPow, 0.8f, 1), S("济世", Eff.UltCd, 0.35f, 1));
            Add(HeroId.DaiZong,
                S("甲马", Eff.Aura, 0.50f, 2), S("神行", Eff.Speed, 0.30f, 2), S("符咒", Eff.UltPow, 0.50f, 1), C("急递八方", Eff.Count, 1f, Eff.UltCd, 0.15f, 1),
                S("千里", Eff.Aura, 0.8f, 1), S("神速", Eff.UltCd, 0.35f, 1), S("太保", Eff.UltPow, 0.8f, 1));
            Add(HeroId.TangLong,
                S("淬火", Eff.Aura, 0.50f, 2), S("重锤", Eff.UltPow, 0.50f, 2), S("急锻", Eff.UltCd, 0.25f, 1), C("名匠延火", Eff.Count, 1f, Eff.Aura, 0.28f, 1),
                S("神兵", Eff.Aura, 0.8f, 1), S("百炼", Eff.UltPow, 0.8f, 1), S("千锤", Eff.UltCd, 0.35f, 1));
            Add(HeroId.ShiQian,
                S("妙手", Eff.Aura, 0.50f, 2), S("急探", Eff.UltCd, 0.25f, 1), C("偷鸡", Eff.Aura, 0.34f, Eff.Coin, 36f, 1), C("暗影连探", Eff.Count, 1f, Eff.UltPow, 0.28f, 1),
                S("盗甲", Eff.Aura, 0.8f, 1), S("神偷", Eff.UltPow, 0.8f, 1), S("梁上飞盗", Eff.Coin, 55f, 1));
            Add(HeroId.JiangJing,
                S("复利", Eff.Aura, 0.50f, 2), S("算珠", Eff.UltPow, 0.50f, 2), S("心算如飞", Eff.UltCd, 0.25f, 1), C("广开财源", Eff.Count, 1f, Eff.Aura, 0.28f, 1),
                S("富甲", Eff.Aura, 0.8f, 1), S("神算", Eff.UltPow, 0.8f, 1), S("账房", Eff.UltCd, 0.35f, 1));
            return list.ToArray();
        }

        public static readonly PerkDef[] RoleGenericPerks = BuildRoleGenericPerks();

        /// <summary>v1.1.0 L4 六大职业通用阵营词条池（12 张高品质跨好汉联动卡）。</summary>
        public static string RoleCampName(Role r)
        {
            switch (r)
            {
                case Sim.Role.Archer: return "神射营";
                case Sim.Role.Fighter: return "陷阵营";
                case Sim.Role.Bomber: return "轰天营";
                case Sim.Role.Mage: return "玄雷营";
                case Sim.Role.Control: return "奇谋营";
                default: return "聚义营";
            }
        }

        public static readonly BoonDef[] Boons =
        {
            new BoonDef
            {
                Kind = BoonKind.CheapHaste, Name = "草船借箭", Tag = "狂飙铺场",
                Desc = "12 秒内全军攻速 +30%\n且召唤银两享 8 折特惠！", Icon = "ic_speed_2x",
            },
            new BoonDef
            {
                Kind = BoonKind.FreeStarUp, Name = "梁山聚义", Tag = "天降升星",
                Desc = "场上星级最低的 2 位好汉\n立刻免费直升 +1 星！", Icon = "ic_star",
            },
            new BoonDef
            {
                Kind = BoonKind.CritBurn, Name = "火烧连营", Tag = "爆屏灼烧",
                Desc = "20 秒内所有暴击引爆\n烈焰溅射 (+24% 范围伤)！", Icon = "fx_fireball",
            },
        };

        public static BoonDef BoonOf(BoonKind k)
        {
            for (int i = 0; i < Boons.Length; i++) if (Boons[i].Kind == k) return Boons[i];
            return Boons[0];
        }

        static PerkDef[] BuildRoleGenericPerks()
        {
            var list = new List<PerkDef>(12);
            void Gen(string id, Role r, string name, Eff e, float v, Eff e2, float v2, string desc)
            {
                list.Add(new PerkDef
                {
                    Id = "gen_" + id,
                    Hero = (HeroId)(-1),
                    RoleGeneric = true,
                    GenericRole = r,
                    Name = name,
                    Kind = PerkKind.Value,
                    Eff = e,
                    V = v,
                    Has2 = v2 != 0f,
                    Eff2 = e2,
                    V2 = v2,
                    Max = 2,
                    Weight = 0.42f,
                    Desc = desc,
                });
            }
            Gen("archer_1", Sim.Role.Archer,  "连珠箭阵", Eff.Speed,  0.22f, Eff.Dmg,   0.18f, "全体射手攻速 +22%\n全体射手伤害 +18%");
            Gen("archer_2", Sim.Role.Archer,  "穿心夺魄", Eff.Crit,   0.14f, Eff.Elite, 0.30f, "全体射手暴击 +14%\n首领精英伤 +30%");
            Gen("fighter_1", Sim.Role.Fighter, "血战八方", Eff.Area,   0.24f, Eff.Dmg,   0.24f, "全体战士范围 +24%\n全体战士伤害 +24%");
            Gen("fighter_2", Sim.Role.Fighter, "斩将破甲", Eff.Speed,  0.20f, Eff.Crit,  0.12f, "全体战士攻速 +20%\n全体战士暴击 +12%");
            Gen("bomber_1", Sim.Role.Bomber,  "震天重炮", Eff.Area,   0.26f, Eff.Dmg,   0.22f, "炮手爆破范围 +26%\n全体炮手伤害 +22%");
            Gen("bomber_2", Sim.Role.Bomber,  "连环弹药", Eff.Speed,  0.22f, Eff.Elite, 0.28f, "全体炮手攻速 +22%\n首领精英伤 +28%");
            Gen("mage_1",   Sim.Role.Mage,    "法海无边", Eff.Dmg,    0.26f, Eff.Chain, 1f,    "全体法师伤害 +26%\n法术连锁穿透 +1");
            Gen("mage_2",   Sim.Role.Mage,    "疾雷咒印", Eff.Speed,  0.22f, Eff.Crit,  0.12f, "法师施法提速 +22%\n全体法师暴击 +12%");
            Gen("ctrl_1",   Sim.Role.Control, "冻骨封路", Eff.Slow,   0.28f, Eff.Area,  0.22f, "全体控制效果 +28%\n控场范围 +22%");
            Gen("ctrl_2",   Sim.Role.Control, "趁虚破阵", Eff.Speed,  0.24f, Eff.Dmg,   0.20f, "全体控制攻速 +24%\n全体控制伤害 +20%");
            Gen("sup_1",    Sim.Role.Support, "军威大振", Eff.UltPow, 0.28f, Eff.Speed, 0.18f, "全体辅助加持 +28%\n号令回转 +18%");
            Gen("sup_2",    Sim.Role.Support, "梁山同心", Eff.Aura,   0.30f, Eff.UltCd, 0.15f, "全体辅助光环 +30%\n技能冷却 -15%");
            return list.ToArray();
        }

        /// <summary>
        /// 按六大职业特性定制取舍卡、流派质变→进阶链与阵容战术卡：
        /// 1) 所有取舍卡税后乘算净收益严格达到 +70%~+82%（显著高于普通卡），20级免除负面代价；
        /// 2) 射手与战士/炮手/法术单发英雄的多重取舍卡 100% 拉平为「数量+2，单次伤-25%」，彻底消除职业双标与同池完爆；
        /// 3) 法师与辅助全池零「攻速」字样，各自拥有超导雷链、光束折射、风眼千刃、军师破阵等纯正职业进化线。
        /// </summary>
        static void AddPlays(List<PerkDef> list, HeroDef d, string key)
        {
            string n = d.Noun ?? "攻击";
            string spdName = SpeedLabel(d.Kind);
            bool sup = d.Kind == Sim.Role.Support;
            PerkDef Trade(string id, string name, Eff e, float v, Eff e2, float v2, string group, string desc) => new PerkDef
            {
                Id = key + "_" + id, Hero = d.Id, Name = name, Kind = PerkKind.Trade, Eff = e, V = v, Has2 = v2 != 0, Eff2 = e2, V2 = v2,
                Group = group, Weight = 0.92f, Desc = desc,
            };

            if (sup)
            {
                list.Add(Trade("heavy", "宏图大略", Eff.UltPow, 1.15f, Eff.Speed, -0.18f, "pace", "加持效力 +115%\n号令回转 -18%"));
                list.Add(Trade("quick", "羽檄飞驰", Eff.Speed, 0.90f, Eff.UltPow, -0.10f, "pace", "号令回转 +90%\n加持效力 -10%"));
                list.Add(Trade("wide", "传令三军", Eff.Count, 2f, Eff.Speed, -0.18f, null, $"{SupportCountLine(d.Id, 2f)}\n号令回转 -18%"));
                string sMorph = key + "_morph";
                list.Add(new PerkDef
                {
                    Id = sMorph, Hero = d.Id, Name = "军师破阵", Kind = PerkKind.Morph, Eff = Eff.Vuln, V = 0.28f,
                    Weight = 1.15f, Desc = "施放技能标记强敌\n附加 +28% 易伤",
                });
                list.Add(new PerkDef
                {
                    Id = key + "_adv", Hero = d.Id, Name = "决胜庙算", Kind = PerkKind.Adv, Eff = Eff.Vuln, V = 0.22f, Req = sMorph,
                    Has2 = true, Eff2 = Eff.Aura, V2 = 0.35f,
                    Weight = 1.65f, Desc = "标记 2 人，易伤 50%\n在场光环 +35%",
                });
                list.Add(new PerkDef
                {
                    Id = key + "_sync", Hero = d.Id, Name = "众志成城", Kind = PerkKind.Value,
                    Eff = Eff.Aura, V = 0.42f, Has2 = true, Eff2 = Eff.UltPow, V2 = 0.42f,
                    Weight = 1.15f, Desc = "在场光环 +42%\n主动加持效力 +42%",
                });
                list.Add(new PerkDef
                {
                    Id = key + "_aid", Hero = d.Id, Name = "同袍共济", Kind = PerkKind.Value,
                    Eff = Eff.UltCd, V = 0.20f, Has2 = true, Eff2 = Eff.Aura, V2 = 0.35f,
                    Weight = 1.10f, Desc = "技能冷却 -20%\n在场光环 +35%",
                });
                return;
            }

            // 1) 职业本味节奏取舍（二选一互斥组 pace）：税后净收益 +56% ~ +64%（高于常规卡 ~+46%，20级免负面）
            if (d.Kind == Sim.Role.Mage)
            {
                list.Add(Trade("heavy", "禁咒蓄力", Eff.Dmg, 1.00f, Eff.Speed, -0.18f, "pace", $"法术伤害 +100%\n{spdName} -18%"));
                list.Add(Trade("quick", "瞬发连吟", Eff.Speed, 0.80f, Eff.Dmg, -0.12f, "pace", $"{spdName} +80%\n法术伤害 -12%"));
            }
            else if (d.Kind == Sim.Role.Bomber)
            {
                list.Add(Trade("heavy", "巨型臼炮", Eff.Dmg, 1.00f, Eff.Speed, -0.18f, "pace", $"{n}伤害 +100%\n{spdName} -18%"));
                list.Add(Trade("quick", "速装火药", Eff.Speed, 0.80f, Eff.Dmg, -0.12f, "pace", $"{spdName} +80%\n{n}伤害 -12%"));
            }
            else if (d.Kind == Sim.Role.Control)
            {
                list.Add(Trade("heavy", "镇岳封阵", Eff.Dmg, 0.95f, Eff.Speed, -0.16f, "pace", $"{n}伤害 +95%\n{spdName} -16%"));
                list.Add(Trade("quick", "疾风布阵", Eff.Speed, 0.78f, Eff.Dmg, -0.12f, "pace", $"{spdName} +78%\n{n}伤害 -12%"));
            }
            else
            {
                list.Add(Trade("heavy", "千钧之力", Eff.Dmg, 1.00f, Eff.Speed, -0.18f, "pace", $"{n}伤害 +100%\n攻速 -18%"));
                list.Add(Trade("quick", "快如闪电", Eff.Speed, 0.80f, Eff.Dmg, -0.12f, "pace", $"攻速 +80%\n{n}伤害 -12%"));
            }

            // 2) 规模扩展取舍（wide）：全单发职业统一 +2 / -28% 标尺（与 +1 无惩罚卡归入 volley 互斥组，彻底根除解珍+2 vs 石秀+1双标！）
            var cb = Balance.Current.Combat;
            float multiPen = cb.WideMultiDmgPenalty; // -0.28f
            if (d.Id == HeroId.YanQing)
                list.Add(Trade("wide", "暴雨连弩", Eff.Count, 3f, Eff.Dmg, -0.18f, "volley", $"弩箭数量 +3\n单发伤害 -18%"));
            else if (d.Shot == ShotKind.Beam)
                list.Add(Trade("wide", "万象折射", Eff.Refract, 2f, Eff.Dmg, -0.15f, null, "折射副光束 +2 道\n主束伤害 -15%"));
            else if (d.Chan <= 0 && (d.Shot == ShotKind.Arrow || d.Shot == ShotKind.Bomb || d.Shot == ShotKind.Fireball
                || d.Shot == ShotKind.Punch || d.Shot == ShotKind.Lasso || d.Shot == ShotKind.Lightning || d.Shot == ShotKind.Stone))
            {
                string wName = d.Kind == Sim.Role.Fighter ? "疾风连斩"
                    : d.Kind == Sim.Role.Bomber ? "连环齐轰"
                    : d.Kind == Sim.Role.Mage ? "万法齐发"
                    : d.Shot == ShotKind.Lasso ? "天罗齐发" : "万矢齐射";
                string wTop = d.Shot == ShotKind.Punch ? "每次多斩 +2 击"
                    : d.Shot == ShotKind.Lasso ? "套索多锁 +2 人"
                    : $"{n}数量 +2";
                list.Add(Trade("wide", wName, Eff.Count, 2f, Eff.Dmg, multiPen, "volley", $"{wTop}\n单次伤害 {Pct(multiPen)}"));
            }
            else
            {
                string aName = d.Kind == Sim.Role.Mage ? "吞天风域" : d.Kind == Sim.Role.Control ? "奇门扩阵" : "大开大合";
                list.Add(Trade("wide", aName, Eff.Area, cb.WideAreaBonus, Eff.Speed, cb.WideAreaSpeedPenalty, null, $"{n}范围 +{Pct(cb.WideAreaBonus)}\n{spdName} {Pct(cb.WideAreaSpeedPenalty)}"));
            }

            // 3) 职业专属流派质变 → 进阶二连卡（改变弹道/连锁/折射/火海形态，凑齐可觉醒本命奥义）
            bool fire = d.Element == "火系";
            Eff me = Eff.Vuln, ae = Eff.Vuln;
            string mname, mdesc, aname, adesc;
            float mv, av;
            switch (d.Shot)
            {
                case ShotKind.Lightning:
                    me = Eff.Conduct; ae = Eff.Conduct; mv = 1f; av = 1f;
                    mname = "高压超导"; mdesc = "闪电连锁 +2 人\n弹跳伤害衰减减半";
                    aname = "紫电雷池"; adesc = "闪电 100% 无损传导\n终点落雷范围麻痹";
                    break;
                case ShotKind.Stone when d.Kind == Sim.Role.Mage:
                    me = Eff.Conduct; ae = Eff.Conduct; mv = 1f; av = 1f;
                    mname = "乾坤重印"; mdesc = "弹射 +1 次且无衰减\n震波扩围，伤害 88%";
                    aname = "镇魂法印"; adesc = "震波 100% 全额伤害\n命中附加 +35% 易伤";
                    break;
                case ShotKind.Stone:
                    me = Eff.Conduct; ae = Eff.Conduct; mv = 1f; av = 1f;
                    mname = "金石贯通"; mdesc = "飞石弹跳伤害无衰减\n弹跳附带碎星溅射";
                    aname = "碎玉星河"; adesc = "碎星溅射范围扩大\n命中附加 +35% 易伤";
                    break;
                case ShotKind.Beam when !fire:
                    me = Eff.Refract; ae = Eff.Refract; mv = 1f; av = 1f;
                    mname = "寒晶折射"; mdesc = "命中主目标后\n折射 +1 道寒流光束";
                    aname = "冰魄贯流"; adesc = "折射光束再 +1 道\n命中附加 +30% 易伤";
                    break;
                case ShotKind.Wind when d.Kind == Sim.Role.Mage:
                    me = Eff.Burn; ae = Eff.Burn; mv = 0.65f; av = 0.95f;
                    mname = "风眼引力"; mdesc = "旋风持续向中心聚怪\n附加 65% 持续割裂";
                    aname = "千刃风暴"; adesc = "割裂伤害升至 160%\n敌军阵亡触发风爆";
                    break;
                case ShotKind.Arrow:
                    me = Eff.Blast; ae = Eff.Blast; mv = 0.55f; av = 1.05f;
                    mname = "爆裂" + n; mdesc = $"{n}命中后范围爆炸\n造成 55% 溅射伤害";
                    aname = "火药加量"; adesc = "爆炸范围 +35%\n爆炸伤害升至 160%";
                    break;
                case ShotKind.Spear:
                    me = Eff.Reach; ae = Eff.Reach; mv = 2.5f; av = 2f;
                    mname = "一枪穿阵"; mdesc = "贯穿距离 +2.5\n一枪刺穿整列敌军";
                    aname = "枪裂重甲"; adesc = "贯穿距离再 +2\n沿途全额伤害无衰减";
                    break;
                case ShotKind.Bomb:
                case ShotKind.Fireball:
                case ShotKind.Beam when fire:
                    me = Eff.Burn; ae = Eff.Burn; mv = 0.65f; av = 0.95f;
                    mname = "烈火引燃"; mdesc = "命中灼烧敌人 3 秒\n共造成 65% 伤害";
                    aname = "连环爆燃"; adesc = "灼烧总伤升至 160%\n阵亡时引爆周围敌军";
                    break;
                case ShotKind.Wind:
                    me = Eff.Burn; ae = Eff.Burn; mv = 0.65f; av = 0.95f;
                    mname = "蚀骨毒雾"; mdesc = "命中使敌人中毒 3 秒\n共造成 65% 伤害";
                    aname = "万毒攻心"; adesc = "中毒总伤升至 160%\n阵亡时传染周围敌军";
                    break;
                case ShotKind.Lasso:
                    me = Eff.Burn; ae = Eff.Burn; mv = 0.65f; av = 0.95f;
                    mname = "倒刺锁链"; mdesc = "套索使敌流血 3 秒\n共造成 65% 伤害";
                    aname = "绞杀铁索"; adesc = "流血总伤升至 160%\n阵亡迸发刀花溅射";
                    break;
                default:
                    me = Eff.Vuln; ae = Eff.Vuln; mv = 0.30f; av = 0.22f;
                    mname = "破甲重创"; mdesc = "命中破甲持续 4 秒\n所受伤害 +30%";
                    aname = "摧枯拉朽"; adesc = "破甲易伤大幅提升\n30% → 52%";
                    break;
            }
            string morph = key + "_morph";
            list.Add(new PerkDef { Id = morph, Hero = d.Id, Name = mname, Kind = PerkKind.Morph, Eff = me, V = mv, Weight = 1.15f, Desc = mdesc });
            list.Add(new PerkDef { Id = key + "_adv", Hero = d.Id, Name = aname, Kind = PerkKind.Adv, Eff = ae, V = av, Req = morph, Weight = 1.65f, Desc = adesc });

            // 4) 跨职业战术联动 & 残血收割词条（剔除晦涩鸡肋的「寨墙危急/近墙」子条件，全图直算生效！）
            if (d.Kind == Sim.Role.Control)
            {
                list.Add(new PerkDef { Id = key + "_shatter", Hero = d.Id, Name = "落井下石", Kind = PerkKind.Value, Eff = Eff.Vuln, V = 0.32f, Weight = 1.15f, Desc = "命中附加 +32% 易伤\n持续 4 秒" });
                bool hardStun = d.Stun > 0 && d.StunChance <= 0;
                bool slowOnly = d.Stun <= 0 && d.Slow > 0;
                list.Add(new PerkDef
                {
                    Id = key + "_exec", Hero = d.Id, Name = "画地为牢", Kind = PerkKind.Value,
                    Eff = slowOnly ? Eff.Slow : Eff.Stun, V = slowOnly ? 1.6f : (hardStun ? 0.55f : 0.25f),
                    Has2 = true, Eff2 = Eff.Vuln, V2 = 0.18f,
                    Max = 2, Weight = 1.0f,
                    Desc = (slowOnly ? "减速时间 +1.6 秒"
                        : hardStun ? "控制时间 +0.55 秒"
                        : "击晕几率 +25%") + "\n命中易伤 +18%",
                });
            }
            else
            {
                list.Add(new PerkDef { Id = key + "_shatter", Hero = d.Id, Name = "破冰追击", Kind = PerkKind.Value, Eff = Eff.Shatter, V = 0.72f, Weight = 1.15f, Desc = "对受控敌伤害 +72%\n对受控暴击率 +20%" });
                bool carry = d.Kind == Sim.Role.Fighter || d.Kind == Sim.Role.Archer || d.Kind == Sim.Role.Mage || d.Kind == Sim.Role.Bomber;
                if (carry && d.Rarity >= 3)
                    list.Add(new PerkDef { Id = key + "_res", Hero = d.Id, Name = "众星捧月", Kind = PerkKind.Value, Eff = Eff.Resonance, V = 0.24f, Weight = 1.15f, Desc = $"最高星{d.Name}专属\n每名{d.Role}加伤 +24%" });
                else
                    list.Add(new PerkDef { Id = key + "_exec", Hero = d.Id, Name = "致命收割", Kind = PerkKind.Value, Eff = Eff.Exec, V = 0.85f, Has2 = true, Eff2 = Eff.Crit, V2 = 0.15f, Weight = 1.1f, Desc = "半血以下敌伤 +85%\n暴击率 +15%" });
            }
        }

        /// <summary>局内普通强化要一眼看得出变强：伤害、范围、攻速类在表里的基础值上放大，确保拿钱买词条远优于无脑盲目召唤。</summary>
        static float Boost(Eff e)
        {
            var c = Balance.Current.Combat;
            return e == Eff.Dmg ? c.PerkDmgBoost : e == Eff.Area ? c.PerkAreaBoost : e == Eff.Speed ? c.PerkSpeedBoost : e == Eff.Crit ? c.PerkCritBoost : 1f;
        }

        /// <summary>5 级解锁的「爆发」：每次出手有几率打出巨型一击；15 级起触发率再加、必定暴击。20 级解锁的「最强」：场上星级最高的那一位加伤害。</summary>
        public static float SurgeChance => Balance.Current.Combat.SurgeChance;
        public static float SurgeDmg => Balance.Current.Combat.SurgeDmg;
        public static float SurgePlusChance => Balance.Current.Combat.SurgePlusChance;
        public static float TopDmg => Balance.Current.Combat.TopDmg;

        public static class OptNames
        {
            public static readonly string[] Surge =
        {
            "箭破长空", "轰天巨炮", "九霄神雷", "拳碎山石", "巨石天降", "蛇矛贯日", "千斤禅杖", "决胜千里",
            "麒麟贯阵", "怒斩千军", "劲弩连珠", "混世狂风", "天罗红锦", "妙手神方", "神行万里", "烈焰狼牙",
            "开山巨斧", "三昧真火", "奇门生克", "钩镰破阵", "圣水滔天", "神火巨罐",
            "背水一战", "猎虎神箭", "蝎尾巨叉", "天降金砖", "火雷连爆", "神兵天成", "十里迷香", "撒网擒敌", "顺风摸月", "利滚利",
        };
            public static readonly string[] Awaken =
        {
            "雁落平沙", "火烧连营", "紫微天罡", "连环十八跌", "流星赶月", "枪魂破阵", "倒拔垂杨柳", "八方风雨",
            "玉麒麟踏天", "武圣显圣", "百步封喉", "魔王蚀天", "红锦擒王", "医圣悬壶", "神行追风", "霹雳焚天",
            "沂岭杀四虎", "幻魔真火", "奇门八卦", "金枪破连环", "弱水三千", "神火燎原",
            "劫法场死斗", "两头蛇穿林", "双尾蝎破甲", "五岳金砖", "独火燎天", "欧冶传人", "十字坡夜叉", "石碣村阎罗", "梁上君子", "铁算通神",
        };
        }

        public static string AwakenName(HeroId h) => OptNames.Awaken[(int)h];
        public static float AwakenDmgBonus => Balance.Current.Combat.AwakenDmgBonus;
        public static float AwakenSpeedBonus => Balance.Current.Combat.AwakenSpeedBonus;
        public static float AwakenAuraBonus => Balance.Current.Combat.AwakenAuraBonus;

        /// <summary>上阵异职业羁绊：2/3/4 种不同职业上阵时，全军最终伤害 +3% / +7% / +12%。</summary>
        public static int DistinctRoles(HeroId[] lineup, out int mask)
        {
            mask = 0;
            int n = 0;
            if (lineup == null) return 0;
            for (int i = 0; i < lineup.Length; i++)
            {
                int bit = 1 << (int)Hero(lineup[i]).Kind;
                if ((mask & bit) != 0) continue;
                mask |= bit;
                n++;
            }
            return n;
        }

        public static float RoleSynergyBonus(HeroId[] lineup)
        {
            int n = DistinctRoles(lineup, out _);
            return n >= 4 ? 0.12f : n == 3 ? 0.07f : n == 2 ? 0.03f : 0f;
        }

        public sealed class BondDef
        {
            public HeroId A, B;
            public string Name, Desc;
            public Role? RoleTarget;
            public float Dmg, Elite, Crit, FlyCav;
        }

        /// <summary>水浒原著兄弟同场羁绊：两人同时在出战阵容中即永久生效。</summary>
        public static readonly BondDef[] Bonds =
        {
            new BondDef { A = HeroId.LuZhiShen, B = HeroId.LinChong, Name = "野猪林结义", Desc = "战士伤害 +12%", RoleTarget = Sim.Role.Fighter, Dmg = 0.12f },
            new BondDef { A = HeroId.WuSong, B = HeroId.LuZhiShen, Name = "二龙山双杰", Desc = "对精英与首领伤害 +15%", Elite = 0.15f },
            new BondDef { A = HeroId.HuaRong, B = HeroId.YanQing, Name = "神臂连珠", Desc = "全军暴击率 +6%", Crit = 0.06f },
            new BondDef { A = HeroId.HuaRong, B = HeroId.ZhangQing, Name = "箭石齐飞", Desc = "射手伤害 +12%", RoleTarget = Sim.Role.Archer, Dmg = 0.12f },
            new BondDef { A = HeroId.XieZhen, B = HeroId.XieBao, Name = "登州双猎", Desc = "对飞行与骑兵伤害 +20%", FlyCav = 0.20f },
            new BondDef { A = HeroId.GongSun, B = HeroId.FanRui, Name = "五雷玄风", Desc = "法师伤害 +12%", RoleTarget = Sim.Role.Mage, Dmg = 0.12f },
        };

        public static List<BondDef> ActiveBonds(HeroId[] lineup)
        {
            var r = new List<BondDef>();
            if (lineup == null) return r;
            foreach (var b in Bonds)
                if (System.Array.IndexOf(lineup, b.A) >= 0 && System.Array.IndexOf(lineup, b.B) >= 0) r.Add(b);
            return r;
        }

        /// <summary>按职业特性命名出手/施法速率：射手战士称攻速，炮手称装填速度，法师称回气速率，控制称布阵速度，辅助称号令回转。</summary>
        public static string SpeedLabel(Role r)
        {
            switch (r)
            {
                case Sim.Role.Mage: return "回气速率";
                case Sim.Role.Bomber: return "装填速度";
                case Sim.Role.Control: return "布阵速度";
                case Sim.Role.Support: return "号令回转";
                default: return "攻速";
            }
        }

        public static string SupportCountLine(HeroId h, float v)
        {
            int k = System.Math.Max(1, (int)System.Math.Round(v));
            switch (h)
            {
                case HeroId.WuYong: return $"祝福目标 +{k} 名友军";
                case HeroId.AnDaoquan: return $"额外鼓舞 +{k} 名主将";
                case HeroId.DaiZong: return $"主将催速 +{k * 18}%";
                case HeroId.TangLong: return $"淬火延长 +{k * 2.5f:0.#} 秒";
                case HeroId.ShiQian: return $"破绽标记 +{k} 名强敌";
                case HeroId.JiangJing: return $"鼓舞延长 +{k * 2.5f:0.#} 秒";
                default: return $"加持目标 +{k} 人";
            }
        }

        static string SingleLineEff(HeroId h, Eff e, float v)
        {
            if (e == Eff.Vuln) return $"命中易伤 +{Pct(v)}";
            return EffText(h, e, v).Replace("\n", "");
        }

        /// <summary>根据好汉当前等级返回实时卡面说明：满 20 级解锁免除取舍负面后，动态隐去红色负面代价行。</summary>
        public static string PerkDesc(PerkDef p, int heroLv)
        {
            if (p == null) return "";
            if (p.Kind == PerkKind.Trade && p.Has2 && p.V2 < 0f && heroLv >= Meta.NoPenaltyLv && !string.IsNullOrEmpty(p.Desc))
            {
                int nl = p.Desc.IndexOf('\n');
                if (nl > 0) return p.Desc.Substring(0, nl);
            }
            return p.Desc;
        }

        /// <summary>没有大招的好汉，大招类强化改成加伤害、回气/攻速；辅助不打伤害，伤害类强化改成加加持效力。</summary>
        static (Eff, float) Adapt(HeroDef d, Eff e, float v)
        {
            if (d.Kind == Sim.Role.Support)
            {
                if (e == Eff.Dmg || e == Eff.Elite) return (Eff.UltPow, System.Math.Min(v, 0.55f));
                return (e, v);
            }
            if (d.HasUlt) return (e, v);
            if (e == Eff.UltPow) return (Eff.Dmg, 0.8f);
            if (e == Eff.UltCd) return (Eff.Speed, 0.3f);
            return (e, v);
        }

        static string Pct(float v) => (int)System.Math.Round(v * 100) + "%";

        /// <summary>效果说明：强化卡、被动、好汉详情共用（严格贴合六大职业本味术语）。</summary>
        public static string EffText(HeroId h, Eff e, float v)
        {
            var d = Hero(h);
            string n = d.Noun ?? "攻击";
            switch (e)
            {
                case Eff.Dmg: return d.Kind == Sim.Role.Mage ? $"法术伤害 +{Pct(v)}" : $"{n}伤害 +{Pct(v)}";
                case Eff.Speed: return $"{SpeedLabel(d.Kind)} +{Pct(v)}";
                case Eff.Count:
                    if (d.Kind == Sim.Role.Support) return SupportCountLine(h, v);
                    if (d.Chan > 0) return $"持续施法 +{v * ChanPerCount:0.#} 秒";
                    if (d.Shot == ShotKind.Lasso) return $"套索多锁 +{v:0} 人";
                    if (d.Shot == ShotKind.Punch) return $"每次多斩 +{v:0} 击";
                    return $"{n}数量 +{v:0}";
                case Eff.Area: return $"{n}范围 +{Pct(v)}";
                case Eff.Chain:
                    if (d.Shot == ShotKind.Stone) return $"{n}弹射 +{v:0} 次";
                    if (d.Shot == ShotKind.Lightning) return $"{n}连锁 +{v:0} 人";
                    return $"{n}穿透 +{v:0} 人";
                case Eff.Crit: return $"暴击率 +{Pct(v)}";
                case Eff.Stun:
                    if (d.Stun > 0 && d.StunChance <= 0) return $"控制时间 +{v:0.##} 秒";
                    return $"击晕几率 +{Pct(v)}";
                case Eff.Slow: return d.Slow > 0 ? $"减速时间 +{v:0.#} 秒" : $"命中减速 {v:0.#} 秒";
                case Eff.Elite: return $"对精英首领伤 +{Pct(v)}";
                case Eff.UltCd: return d.Kind == Sim.Role.Support ? $"技能冷却 -{Pct(v)}" : $"大招冷却 -{Pct(v)}";
                case Eff.UltPow:
                    if (d.Kind != Sim.Role.Support) return $"大招伤害 +{Pct(v)}";
                    return d.HasUlt ? $"全技能效力 +{Pct(v)}" : $"加持效力 +{Pct(v)}";
                case Eff.Range: return $"攻击距离 +{v:0.#}";
                case Eff.Split:
                    string sub = n == "重炮" ? "子炮" : "小" + n;
                    return $"落地分裂 3 枚{sub}";
                case Eff.Coin: return $"每次合成 +{v:0} 银两";
                case Eff.Fly: return $"对飞行敌伤害 +{Pct(v)}";
                case Eff.Cav: return $"对骑兵伤害 +{Pct(v)}";
                case Eff.Surge: return $"{Pct(v)} 触发巨型{n}\n该击伤害 +{Pct(SurgeDmg - 1f)}";
                case Eff.Top: return $"场上最高星{d.Name}\n最终伤害 +{Pct(v)}";
                case Eff.Blast: return $"{n}命中后范围爆炸\n造成 {Pct(v)} 溅射伤害";
                case Eff.Burn: return $"命中持续灼伤 {BurnDur:0} 秒\n共造成 {Pct(v)} 伤害";
                case Eff.Vuln: return $"命中附加 +{Pct(v)} 易伤\n持续 {VulnDur:0} 秒";
                case Eff.Reach: return $"贯穿距离 +{v:0.#}";
                case Eff.Shatter: return $"对受控敌伤害 +{Pct(v)}\n对受控暴击率 +20%";
                case Eff.Exec: return $"半血以下敌伤 +{Pct(v)}\n暴击率 +15%";
                case Eff.Resonance: return $"最高星{d.Name}专属\n每名{d.Role}加伤 +{Pct(v)}";
                case Eff.Conduct: return d.Shot == ShotKind.Lightning ? "闪电传导衰减减半" : "弹跳无衰减并震波";
                case Eff.Refract: return $"折射副光束 +{v:0} 道";
                default:
                    switch (d.Aura)
                    {
                        case AuraKind.Speed: return $"攻速光环 +{Pct(v)}";
                        case AuraKind.Dmg: return $"伤害光环 +{Pct(v)}";
                        case AuraKind.Charge: return $"冷却光环 +{Pct(v)}";
                        case AuraKind.Heal: return $"回墙量 +{Pct(v)}";
                        case AuraKind.Coin: return $"击杀银两加成 +{Pct(v)}";
                        case AuraKind.Interest: return $"银两利息 +{Pct(v)}";
                        default: return $"光环 +{Pct(v)}";
                    }
            }
        }

        public static List<PerkDef> PerksOf(HeroId h, bool star)
        {
            var r = new List<PerkDef>();
            foreach (var p in Perks) if (p.Hero == h && p.Star == star && !p.Ult && !p.Finisher) r.Add(p);
            return r;
        }

        public static PerkDef UltPerk(HeroId h)
        {
            foreach (var p in Perks) if (p.Hero == h && p.Ult) return p;
            return null;
        }

        public static PerkDef FinisherPerk(HeroId h)
        {
            foreach (var p in Perks) if (p.Hero == h && (p.Ult || p.Finisher)) return p;
            return null;
        }

        public static PerkDef Perk(string id)
        {
            foreach (var p in Perks) if (p.Id == id) return p;
            foreach (var p in RoleGenericPerks) if (p.Id == id) return p;
            return null;
        }

        /// <summary>
        /// 合成星级曲线（对标《永远的蔚蓝星球》实测黄金衰减律）：
        /// 1→2 星伤害整整翻倍（2.0x，零损耗腾格子，开局双 2 星性价比最高）；
        /// 3 星基础 3.30x（约理论值 82.5%，靠解锁 3 星核心形态质变与放大强化词条拉开上限）；
        /// 4 星满星觉醒 4.20x（合体巨型猛将 + 免费触发一次满星专属三选一 + 吃满「众星捧月 / 最强一击 / 大招与三合一奥义」乘区）。
        /// </summary>
        public static float[] StarMul => Balance.Current.Combat.StarMul;
        public static float[] StarSpeed => Balance.Current.Combat.StarSpeed;
        /// <summary>法师的「数量」强化：每级持续施法多这么多秒。</summary>
        public const float ChanPerCount = 0.75f;

        /// <summary>1 星即具备完整职业出招节奏，不再拆成按星级递增的冗长排队连击；多发弹幕由局内强化词条自由构筑。</summary>
        public static int ShotsAt(HeroDef d, int star) => System.Math.Max(1, d.Count);

        /// <summary>灼烧/中毒持续秒数、每跳间隔；破绽持续秒数。</summary>
        public const float BurnDur = 3f, BurnEvery = 0.5f, VulnDur = 4f;

        public static float WaveTime => Balance.Current.WaveStage.WaveTime;
        /// <summary>清场后自然衔接下一波，无需漫长空等或倒计时弹框。</summary>
        public static float WaveMinTime => Balance.Current.WaveStage.WaveMinTime;
        public static float ClearBreath => Balance.Current.WaveStage.ClearBreath;
        /// <summary>一股兵最多在这么几秒内全部出门。</summary>
        public const float PackSpreadMax = 4.2f;

        /// <summary>一波分多股逐步涌出，行军连贯自然，不扎堆成团。</summary>
        public static (float at, float share)[] WavePacks(int wave) => wave <= 2
            ? new[] { (0.3f, 0.55f), (6.5f, 0.45f) }
            : new[] { (0.3f, 0.38f), (5.8f, 0.34f), (11.5f, 0.28f) };

        /// <summary>寨主宋江的战斗技能：自动释放，剑气朝面前的人推过去（第1波尾声首放救场，避免开场替好汉清屏）。</summary>
        public const string LordSkillName = "替天行道";
        public static float LordPctBase => Balance.Current.Combat.LordPctBase;
        public static float LordCdBase => Balance.Current.Combat.LordCdBase;
        public static float LordFirstCast => Balance.Current.Combat.LordFirstCast;
        /// <summary>剑气刃口每秒走的格数（由数值管理中心 Combat.LordWaveSpeed 统一调控）。</summary>
        public static float LordWaveSpeed => Balance.Current.Combat.LordWaveSpeed;
        /// <summary>全局武器弹道与刀剑枪斧特效节奏倍率（由数值管理中心统一调控）。</summary>
        public static float ProjPace => Balance.Current.Combat.ProjPace;
        public static float VfxPace => Balance.Current.Combat.VfxPace;
        public static float MinAtkInterval => Balance.Current.Combat.MinAtkInterval;
        public static float BeamFlowSpeed => Balance.Current.Combat.BeamFlowSpeed;
        /// <summary>冷却转满时剑气够不着人，最多再等这么久；再没人就空过这一轮，圈重新转，不能停在满圈上。</summary>
        public const float LordHold = 2.5f;
        public static int SummonsPerSlot => Balance.Current.Economy.SummonsPerSlot;
        public static int EnhanceUnlockSummons => Balance.Current.Economy.EnhanceUnlockSummons;
        public const int LevelsPerChapter = 10;

        /// <summary>第 n+1 次召唤的价格：严格按召唤价格表取值，不走线性外推（超出表长时维持最后一格价格）。</summary>
        public static int SummonCost(int n)
        {
            var tbl = Balance.Current.Economy.SummonTable;
            if (tbl == null || tbl.Length == 0) return 10;
            return tbl[System.Math.Max(0, System.Math.Min(n, tbl.Length - 1))];
        }

        /// <summary>第 n+1 次局内强化的价格：严格按强化价格表取值，不走线性递增（超出表长时维持最后一格价格）。</summary>
        public static int EnhanceCost(int n)
        {
            var tbl = Balance.Current.Economy.EnhanceTable;
            if (tbl == null || tbl.Length == 0) return 100;
            return tbl[System.Math.Max(0, System.Math.Min(n, tbl.Length - 1))];
        }

        /// <summary>波次同种怪血量斜率：10波怪量暴涨近10倍、单怪血量涨约1.04倍，不买词条中后期崩盘，买齐词条爽快割草。</summary>
        public static float HpScale(int wave) => 1f + Balance.Current.WaveStage.HpScaleSlope * (wave - 1);

        /// <summary>小兵「厚度」：前4波平滑收敛过渡（杜绝第3波比第1波脆的倒挂，开场1星需多击点杀）。</summary>
        public static float Tough(int wave)
        {
            var ws = Balance.Current.WaveStage;
            var et = ws.EarlyWaveTough;
            float mul = et != null && wave >= 1 && wave <= et.Length ? et[wave - 1] : 1f;
            return ws.Bulk * mul;
        }

        public static float Bulk => Balance.Current.WaveStage.Bulk;

        /// <summary>击杀赏银：全波次按面板赏银恒定直掉（默认倍率 1.0、波次涨幅 0，不做局内波次兵种加成，所见即所得）。</summary>
        public static int KillCoin(EnemyDef def, int wave, float coinAura)
        {
            var eco = Balance.Current.Economy;
            float raw = def.Big
                ? def.Coin * eco.BigKillCoinMul
                : def.Coin * eco.KillCoinMul * (1f + eco.KillCoinWaveSlope * System.Math.Max(0, wave - 1));
            return System.Math.Max(0, (int)System.Math.Round(raw * (1f + coinAura)));
        }

        /// <summary>每撑过/击退一波发放的守城军饷（w 为刚刚完成的波次 1..Waves-1）。</summary>
        public static int WaveClearBonus(int completedWave)
        {
            var eco = Balance.Current.Economy;
            return System.Math.Max(0, eco.WaveBonusBase + eco.WaveBonusPerWave * completedWave);
        }

        /// <summary>首领血量压过阶段线时爆出的钱袋银两。</summary>
        public static int BossPhaseDropCoin(int wave)
        {
            var eco = Balance.Current.Economy;
            return System.Math.Max(0, eco.BossDropCoinBase + eco.BossDropCoinPerWave * wave);
        }

        /// <summary>每波小兵数：对标《永远的蔚蓝星球》割草曲线（第 1 波 10 只 → 第 10 波 95 只，共 482 只）。</summary>
        public static int WaveCount(int wave)
        {
            var ws = Balance.Current.WaveStage;
            var wc = ws.WaveCounts;
            return wave <= wc.Length ? wc[System.Math.Max(1, wave) - 1] : wc[wc.Length - 1] + ws.WaveCountOverflowStep * (wave - wc.Length);
        }

        // ---------------- 关卡渐进兵种编排（每关仅出 2~3 种小兵，新兵种逐关解锁、波内逐步登场） ----------------

        static TroopMix T(EnemyKind k, int from)
        {
            switch (k)
            {
                case EnemyKind.Catapult:
                case EnemyKind.Brute:
                case EnemyKind.Taoist:
                    return new TroopMix(k, 0.12f, 0.008f, from);
                case EnemyKind.FireBomb:
                case EnemyKind.Lantern:
                case EnemyKind.Armored:
                    return new TroopMix(k, 0.13f, 0.008f, from);
                case EnemyKind.Farmer:
                case EnemyKind.Hound:
                case EnemyKind.Cavalry:
                    return new TroopMix(k, 0.24f, 0.014f, from);
                default:
                    return new TroopMix(k, 0.20f, 0.012f, from);
            }
        }

        public static readonly TroopMix[] Mix1 = { T(EnemyKind.Shield, 2), T(EnemyKind.Cavalry, 4) };

        /// <summary>
        /// 按关卡精细编排本关兵种（不含基础官兵）：
        /// 第1~2关仅 1 种特色兵（共2种小兵），后续每关精选 2 种互补特色兵（共3种小兵）；
        /// 新怪物随关卡逐个首次亮相，波次内第1波纯官兵、第2波出副兵A、第4波出副兵B，绝不一窝蜂涌出六七种怪。
        /// </summary>
        static TroopMix[] StageTroops(int n)
        {
            switch (n)
            {
                // 第一章 金沙滩：逐关解锁 盾兵(1) → 骑兵(2) → 弩手+自爆火药手(3, 提前至第3关体验连环爆破!) → 恶犬(4) → 水鬼(5)
                case 1: return new[] { T(EnemyKind.Shield, 3) };
                case 2: return new[] { T(EnemyKind.Cavalry, 2) };
                case 3: return new[] { T(EnemyKind.Crossbow, 2), T(EnemyKind.FireBomb, 3) };
                case 4: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Hound, 4) };
                case 5: return new[] { T(EnemyKind.Shield, 2), T(EnemyKind.Diver, 3) };
                case 6: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.FireBomb, 3) };
                case 7: return new[] { T(EnemyKind.Hound, 2), T(EnemyKind.Shield, 4) };
                case 8: return new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Crossbow, 4) };
                case 9: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Diver, 4) };
                case 10: return new[] { T(EnemyKind.Shield, 2), T(EnemyKind.Crossbow, 4) };

                // 第二章 三打祝家庄：逐关解锁 庄客(11) → 鹰隼(12) → 藤牌手(14)
                case 11: return new[] { T(EnemyKind.Farmer, 2), T(EnemyKind.Shield, 4) };
                case 12: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Farmer, 4) };
                case 13: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Cavalry, 4) };
                case 14: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Crossbow, 4) };
                case 15: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Hawk, 4) };
                case 16: return new[] { T(EnemyKind.Farmer, 2), T(EnemyKind.Hound, 4) };
                case 17: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Crossbow, 4) };
                case 18: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Cavalry, 4) };
                case 19: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Shield, 4) };
                case 20: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Crossbow, 4) };

                // 第三章 夜打曾头市：逐关解锁 铁甲兵(21) → 斥候(23) → 敢死刀手(25) → 妖道(27)
                case 21: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Crossbow, 4) };
                case 22: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Hawk, 4) };
                case 23: return new[] { T(EnemyKind.Scout, 2), T(EnemyKind.Cavalry, 4) };
                case 24: return new[] { T(EnemyKind.Scout, 2), T(EnemyKind.Rattan, 4) };
                case 25: return new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Armored, 4) };
                case 26: return new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Hawk, 4) };
                case 27: return new[] { T(EnemyKind.Shield, 2), T(EnemyKind.Taoist, 3) };
                case 28: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 4) };
                case 29: return new[] { T(EnemyKind.Scout, 2), T(EnemyKind.Berserker, 4) };
                case 30: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Berserker, 4) };

                // 第四章 大破连环马：逐关解锁 火药兵(31) → 力士(33) → 连环马精英(34) → 投石车(36)
                case 31: return new[] { T(EnemyKind.FireBomb, 2), T(EnemyKind.Cavalry, 4) };
                case 32: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.FireBomb, 4) };
                case 33: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Crossbow, 4) };
                case 34: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Brute, 4) };
                case 35: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.FireBomb, 4) };
                case 36: return new[] { T(EnemyKind.Shield, 2), T(EnemyKind.Catapult, 3) };
                case 37: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Catapult, 4) };
                case 38: return new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.FireBomb, 4) };
                case 39: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Brute, 4) };
                case 40: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Catapult, 4) };

                // 第五章 三败高太尉：逐关解锁 孔明灯(42)，精选双兵种高阶战术组合
                case 41: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Diver, 4) };
                case 42: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Lantern, 3) };
                case 43: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Hawk, 4) };
                case 44: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.FireBomb, 4) };
                case 45: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 4) };
                case 46: return new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Catapult, 4) };
                case 47: return new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Lantern, 4) };
                case 48: return new[] { T(EnemyKind.Scout, 2), T(EnemyKind.FireBomb, 4) };
                case 49: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Taoist, 4) };
                case 50: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Armored, 4) };

                // 第六章 两赢童贯（51~55 重甲破盾阵→荐法师/火器；56~60 飞禽火器袭→荐射手/控制）
                case 51: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Shield, 4) };
                case 52: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Rattan, 4) };
                case 53: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Armored, 4) };
                case 54: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Taoist, 4) };
                case 55: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Brute, 4) };
                case 56: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Lantern, 4) };
                case 57: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.FireBomb, 4) };
                case 58: return new[] { T(EnemyKind.Lantern, 2), T(EnemyKind.Crossbow, 4) };
                case 59: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Scout, 4) };
                case 60: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Hawk, 4) };

                // 第七章 威震辽国（61~65 铁骑狂飙阵→荐控制/战士；66~70 天门妖道阵→荐法师/射手）
                case 61: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Scout, 4) };
                case 62: return new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Cavalry, 4) };
                case 63: return new[] { T(EnemyKind.Scout, 2), T(EnemyKind.Diver, 4) };
                case 64: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Berserker, 4) };
                case 65: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.FireBomb, 4) };
                case 66: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 3) };
                case 67: return new[] { T(EnemyKind.Catapult, 2), T(EnemyKind.Taoist, 4) };
                case 68: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Lantern, 4) };
                case 69: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Catapult, 4) };
                case 70: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Taoist, 4) };

                // 第八章 平定田虎（71~75 漫天飞雕阵→荐射手；76~80 巨灵重锤阵→荐战士/火器）
                case 71: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Crossbow, 4) };
                case 72: return new[] { T(EnemyKind.Lantern, 2), T(EnemyKind.Hawk, 3) };
                case 73: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Taoist, 4) };
                case 74: return new[] { T(EnemyKind.Lantern, 2), T(EnemyKind.Cavalry, 4) };
                case 75: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Lantern, 3) };
                case 76: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Shield, 4) };
                case 77: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Rattan, 4) };
                case 78: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 4) };
                case 79: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.FireBomb, 4) };
                case 80: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Armored, 4) };

                // 第九章 挥师淮西（81~85 水陆奇袭阵→荐火器/控制；86~90 重装投石阵→荐法师/战士）
                case 81: return new[] { T(EnemyKind.Diver, 2), T(EnemyKind.FireBomb, 4) };
                case 82: return new[] { T(EnemyKind.Scout, 2), T(EnemyKind.FireBomb, 3) };
                case 83: return new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Berserker, 4) };
                case 84: return new[] { T(EnemyKind.FireBomb, 2), T(EnemyKind.Cavalry, 4) };
                case 85: return new[] { T(EnemyKind.Diver, 2), T(EnemyKind.FireBomb, 3) };
                case 86: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 3) };
                case 87: return new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Catapult, 3) };
                case 88: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 3) };
                case 89: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Catapult, 4) };
                case 90: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 3) };

                // 第十章 决战方腊（91~95 八骠空地阵→荐射手/控制；96~100 清溪终局阵→全维综合大考）
                case 91: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Hawk, 3) };
                case 92: return new[] { T(EnemyKind.Lantern, 2), T(EnemyKind.Berserker, 3) };
                case 93: return new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.FireBomb, 3) };
                case 94: return new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Lantern, 3) };
                case 95: return new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Hawk, 3) };
                case 96: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 3) };
                case 97: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Catapult, 3) };
                case 98: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Lantern, 3) };
                case 99: return new[] { T(EnemyKind.Brute, 2), T(EnemyKind.FireBomb, 3) };
                case 100: return new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 3) };
                default: return StageTroopsEx(n);
            }
        }

        /// <summary>101~200 关十章主题兵种组合：按章区分海战、山岭飞禽、重甲铁骑、京畿攻城、奇门妖道与巅峰混编。</summary>
        static TroopMix[] StageTroopsEx(int n)
        {
            int ch = (n - 101) / LevelsPerChapter; // 0..9 对应第11~20章
            int i = (n - 1) % LevelsPerChapter;    // 0..9 对应章内第1~10关
            switch (ch)
            {
                case 0: // 第11章 东征海寇（水鬼+火器/弩手）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Crossbow, 3) },
                        1 => new[] { T(EnemyKind.Diver, 2), T(EnemyKind.FireBomb, 3) },
                        2 => new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Diver, 3) },
                        3 => new[] { T(EnemyKind.FireBomb, 2), T(EnemyKind.Catapult, 3) },
                        _ => new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Lantern, 3) },
                    };
                case 1: // 第12章 血战太行（鹰隼+孔明灯+力士）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Lantern, 3) },
                        1 => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Hawk, 3) },
                        2 => new[] { T(EnemyKind.Lantern, 2), T(EnemyKind.Taoist, 3) },
                        3 => new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Berserker, 3) },
                        _ => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Lantern, 3) },
                    };
                case 2: // 第13章 铁甲破金（重甲+铁骑+投石）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Cavalry, 3) },
                        1 => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Berserker, 3) },
                        2 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Brute, 3) },
                        3 => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Catapult, 3) },
                        _ => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Armored, 3) },
                    };
                case 3: // 第14章 决战汴梁（重甲+投石+妖道）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 3) },
                        1 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 3) },
                        2 => new[] { T(EnemyKind.Catapult, 2), T(EnemyKind.FireBomb, 3) },
                        3 => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Taoist, 3) },
                        _ => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Lantern, 3) },
                    };
                case 4: // 第15章 奇门八阵（妖道+飞灯+藤牌）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Taoist, 2), T(EnemyKind.Lantern, 3) },
                        1 => new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Taoist, 3) },
                        2 => new[] { T(EnemyKind.Scout, 2), T(EnemyKind.Lantern, 3) },
                        3 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Taoist, 3) },
                        _ => new[] { T(EnemyKind.Taoist, 2), T(EnemyKind.Hawk, 3) },
                    };
                case 5: // 第16章 漠北扫穴（铁骑+斥候+狂战）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Scout, 3) },
                        1 => new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Cavalry, 3) },
                        2 => new[] { T(EnemyKind.Scout, 2), T(EnemyKind.Hawk, 3) },
                        3 => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.FireBomb, 3) },
                        _ => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Berserker, 3) },
                    };
                case 6: // 第17章 剑指西夏（火器+投石+重弩）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.FireBomb, 2), T(EnemyKind.Catapult, 3) },
                        1 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.FireBomb, 3) },
                        2 => new[] { T(EnemyKind.Crossbow, 2), T(EnemyKind.Catapult, 3) },
                        3 => new[] { T(EnemyKind.FireBomb, 2), T(EnemyKind.Lantern, 3) },
                        _ => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Catapult, 3) },
                    };
                case 7: // 第18章 南海平波（水鬼+空军+藤牌）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Hawk, 3) },
                        1 => new[] { T(EnemyKind.Rattan, 2), T(EnemyKind.Lantern, 3) },
                        2 => new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Taoist, 3) },
                        3 => new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.FireBomb, 3) },
                        _ => new[] { T(EnemyKind.Diver, 2), T(EnemyKind.Catapult, 3) },
                    };
                case 8: // 第19章 聚义问鼎（巨力士+铁甲+精锐快攻）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Armored, 3) },
                        1 => new[] { T(EnemyKind.Berserker, 2), T(EnemyKind.Brute, 3) },
                        2 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 3) },
                        3 => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Taoist, 3) },
                        _ => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.Brute, 3) },
                    };
                default: // 第20章 天罡绝巅（全维终局高阶混编）
                    return (i % 5) switch
                    {
                        0 => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Lantern, 3) },
                        1 => new[] { T(EnemyKind.Cavalry, 2), T(EnemyKind.FireBomb, 3) },
                        2 => new[] { T(EnemyKind.Brute, 2), T(EnemyKind.Taoist, 3) },
                        3 => new[] { T(EnemyKind.Hawk, 2), T(EnemyKind.Catapult, 3) },
                        _ => new[] { T(EnemyKind.Armored, 2), T(EnemyKind.Catapult, 3) },
                    };
            }
        }

        /// <summary>
        /// 按 50 关章节与兵种特色精细编排精英统领（对标《永远的蔚蓝星球》）：
        /// - 普通关（非 5 倍数）：返回 [第4波守关主精英, 第9波压轴副精英]，相邻关卡主统领不重复；
        /// - 首领关（逢 5 / 10）：第4波由大首领亲自坐镇，此处返回 [第9波压轴副将精英]。
        /// 9 种精英在 5 大章节逐章亮相，与本关小怪克制属性呼应！
        /// </summary>
        static EnemyKind[] StageElites(int n)
        {
            switch (n)
            {
                // 第一章 金沙滩：禁军教头(1) + 水军统制(4亮相) + 神臂弩统领(8预告)
                case 1:  return new[] { EnemyKind.Elite, EnemyKind.Elite };
                case 2:  return new[] { EnemyKind.CrossbowCapt, EnemyKind.Elite };
                case 3:  return new[] { EnemyKind.Elite, EnemyKind.CrossbowCapt };
                case 4:  return new[] { EnemyKind.WaterChief, EnemyKind.Elite };
                case 5:  return new[] { EnemyKind.WaterChief };
                case 6:  return new[] { EnemyKind.WaterChief, EnemyKind.CrossbowCapt };
                case 7:  return new[] { EnemyKind.Elite, EnemyKind.WaterChief };
                case 8:  return new[] { EnemyKind.CrossbowCapt, EnemyKind.WaterChief };
                case 9:  return new[] { EnemyKind.WaterChief, EnemyKind.Elite };
                case 10: return new[] { EnemyKind.Elite };

                // 第二章 三打祝家庄：神臂弩统领 + 披甲金雕王(12随鹰隼亮相)
                case 11: return new[] { EnemyKind.CrossbowCapt, EnemyKind.Elite };
                case 12: return new[] { EnemyKind.GoldenEagle, EnemyKind.CrossbowCapt };
                case 13: return new[] { EnemyKind.CrossbowCapt, EnemyKind.GoldenEagle };
                case 14: return new[] { EnemyKind.Elite, EnemyKind.CrossbowCapt };
                case 15: return new[] { EnemyKind.GoldenEagle };
                case 16: return new[] { EnemyKind.WaterChief, EnemyKind.GoldenEagle };
                case 17: return new[] { EnemyKind.GoldenEagle, EnemyKind.CrossbowCapt };
                case 18: return new[] { EnemyKind.CrossbowCapt, EnemyKind.Elite };
                case 19: return new[] { EnemyKind.GoldenEagle, EnemyKind.WaterChief };
                case 20: return new[] { EnemyKind.CrossbowCapt };

                // 第三章 夜打曾头市：铁浮屠重卫(21随铁甲亮相) + 护法妖师(26/27随妖道亮相)
                case 21: return new[] { EnemyKind.IronPagoda, EnemyKind.CrossbowCapt };
                case 22: return new[] { EnemyKind.GoldenEagle, EnemyKind.IronPagoda };
                case 23: return new[] { EnemyKind.IronPagoda, EnemyKind.WaterChief };
                case 24: return new[] { EnemyKind.CrossbowCapt, EnemyKind.IronPagoda };
                case 25: return new[] { EnemyKind.IronPagoda };
                case 26: return new[] { EnemyKind.HighPriest, EnemyKind.GoldenEagle };
                case 27: return new[] { EnemyKind.IronPagoda, EnemyKind.HighPriest };
                case 28: return new[] { EnemyKind.HighPriest, EnemyKind.IronPagoda };
                case 29: return new[] { EnemyKind.IronPagoda, EnemyKind.HighPriest };
                case 30: return new[] { EnemyKind.HighPriest };

                // 第四章 大破连环马：连环铁骑(31) + 背嵬巨力士(33随力士亮相)
                case 31: return new[] { EnemyKind.ChainHorse, EnemyKind.IronPagoda };
                case 32: return new[] { EnemyKind.IronPagoda, EnemyKind.ChainHorse };
                case 33: return new[] { EnemyKind.GiantBrute, EnemyKind.ChainHorse };
                case 34: return new[] { EnemyKind.ChainHorse, EnemyKind.GiantBrute };
                case 35: return new[] { EnemyKind.ChainHorse };
                case 36: return new[] { EnemyKind.GiantBrute, EnemyKind.CrossbowCapt };
                case 37: return new[] { EnemyKind.ChainHorse, EnemyKind.GiantBrute };
                case 38: return new[] { EnemyKind.GiantBrute, EnemyKind.HighPriest };
                case 39: return new[] { EnemyKind.ChainHorse, EnemyKind.IronPagoda };
                case 40: return new[] { EnemyKind.GiantBrute };

                // 第五章 三败高太尉：神火轰天车(41压轴登场) + 全精英轮番会战
                case 41: return new[] { EnemyKind.FireCart, EnemyKind.WaterChief };
                case 42: return new[] { EnemyKind.GoldenEagle, EnemyKind.FireCart };
                case 43: return new[] { EnemyKind.FireCart, EnemyKind.GoldenEagle };
                case 44: return new[] { EnemyKind.ChainHorse, EnemyKind.FireCart };
                case 45: return new[] { EnemyKind.FireCart };
                case 46: return new[] { EnemyKind.FireCart, EnemyKind.WaterChief };
                case 47: return new[] { EnemyKind.GiantBrute, EnemyKind.GoldenEagle };
                case 48: return new[] { EnemyKind.FireCart, EnemyKind.HighPriest };
                case 49: return new[] { EnemyKind.IronPagoda, EnemyKind.GiantBrute };
                case 50: return new[] { EnemyKind.FireCart };

                // 第六章 两赢童贯：铁浮屠重卫 + 披甲金雕王
                case 51: return new[] { EnemyKind.IronPagoda, EnemyKind.GiantBrute };
                case 52: return new[] { EnemyKind.GiantBrute, EnemyKind.IronPagoda };
                case 53: return new[] { EnemyKind.IronPagoda, EnemyKind.HighPriest };
                case 54: return new[] { EnemyKind.HighPriest, EnemyKind.IronPagoda };
                case 55: return new[] { EnemyKind.IronPagoda };
                case 56: return new[] { EnemyKind.GoldenEagle, EnemyKind.CrossbowCapt };
                case 57: return new[] { EnemyKind.FireCart, EnemyKind.GoldenEagle };
                case 58: return new[] { EnemyKind.GoldenEagle, EnemyKind.CrossbowCapt };
                case 59: return new[] { EnemyKind.ChainHorse, EnemyKind.GoldenEagle };
                case 60: return new[] { EnemyKind.GoldenEagle };

                // 第七章 威震辽国：连环铁骑 + 护法妖师
                case 61: return new[] { EnemyKind.ChainHorse, EnemyKind.WaterChief };
                case 62: return new[] { EnemyKind.GiantBrute, EnemyKind.ChainHorse };
                case 63: return new[] { EnemyKind.ChainHorse, EnemyKind.GoldenEagle };
                case 64: return new[] { EnemyKind.FireCart, EnemyKind.ChainHorse };
                case 65: return new[] { EnemyKind.ChainHorse };
                case 66: return new[] { EnemyKind.HighPriest, EnemyKind.IronPagoda };
                case 67: return new[] { EnemyKind.FireCart, EnemyKind.HighPriest };
                case 68: return new[] { EnemyKind.IronPagoda, EnemyKind.GoldenEagle };
                case 69: return new[] { EnemyKind.HighPriest, EnemyKind.FireCart };
                case 70: return new[] { EnemyKind.HighPriest };

                // 第八章 平定田虎：披甲金雕王 + 背嵬巨力士
                case 71: return new[] { EnemyKind.GoldenEagle, EnemyKind.CrossbowCapt };
                case 72: return new[] { EnemyKind.CrossbowCapt, EnemyKind.GoldenEagle };
                case 73: return new[] { EnemyKind.GoldenEagle, EnemyKind.HighPriest };
                case 74: return new[] { EnemyKind.ChainHorse, EnemyKind.GoldenEagle };
                case 75: return new[] { EnemyKind.GoldenEagle };
                case 76: return new[] { EnemyKind.GiantBrute, EnemyKind.IronPagoda };
                case 77: return new[] { EnemyKind.IronPagoda, EnemyKind.GiantBrute };
                case 78: return new[] { EnemyKind.FireCart, EnemyKind.IronPagoda };
                case 79: return new[] { EnemyKind.GiantBrute, EnemyKind.FireCart };
                case 80: return new[] { EnemyKind.GiantBrute };

                // 第九章 挥师淮西：水军统制 + 神火轰天车
                case 81: return new[] { EnemyKind.WaterChief, EnemyKind.FireCart };
                case 82: return new[] { EnemyKind.FireCart, EnemyKind.WaterChief };
                case 83: return new[] { EnemyKind.WaterChief, EnemyKind.ChainHorse };
                case 84: return new[] { EnemyKind.ChainHorse, EnemyKind.FireCart };
                case 85: return new[] { EnemyKind.WaterChief };
                case 86: return new[] { EnemyKind.FireCart, EnemyKind.IronPagoda };
                case 87: return new[] { EnemyKind.IronPagoda, EnemyKind.FireCart };
                case 88: return new[] { EnemyKind.HighPriest, EnemyKind.IronPagoda };
                case 89: return new[] { EnemyKind.FireCart, EnemyKind.GiantBrute };
                case 90: return new[] { EnemyKind.FireCart };

                // 第十章 决战方腊：全精英终局会战
                case 91: return new[] { EnemyKind.ChainHorse, EnemyKind.GoldenEagle };
                case 92: return new[] { EnemyKind.GoldenEagle, EnemyKind.FireCart };
                case 93: return new[] { EnemyKind.FireCart, EnemyKind.GoldenEagle };
                case 94: return new[] { EnemyKind.ChainHorse, EnemyKind.HighPriest };
                case 95: return new[] { EnemyKind.GoldenEagle };
                case 96: return new[] { EnemyKind.IronPagoda, EnemyKind.HighPriest };
                case 97: return new[] { EnemyKind.GiantBrute, EnemyKind.FireCart };
                case 98: return new[] { EnemyKind.HighPriest, EnemyKind.GoldenEagle };
                case 99: return new[] { EnemyKind.FireCart, EnemyKind.GiantBrute };
                case 100: return new[] { EnemyKind.IronPagoda };
                default: return StageElitesEx(n);
            }
        }

        /// <summary>101~200 关十章精英排布：相邻关主精英绝不重复，首领关（逢5/10）单压轴副将，普通关双精英联防。</summary>
        static EnemyKind[] StageElitesEx(int n)
        {
            int ch = (n - 101) / LevelsPerChapter;
            int idx = (n - 1) % LevelsPerChapter + 1;
            EnemyKind[][] pools =
            {
                new[] { EnemyKind.WaterChief, EnemyKind.FireCart, EnemyKind.CrossbowCapt, EnemyKind.GoldenEagle }, // 11章
                new[] { EnemyKind.GoldenEagle, EnemyKind.GiantBrute, EnemyKind.HighPriest, EnemyKind.FireCart },   // 12章
                new[] { EnemyKind.ChainHorse, EnemyKind.IronPagoda, EnemyKind.GiantBrute, EnemyKind.FireCart },    // 13章
                new[] { EnemyKind.IronPagoda, EnemyKind.FireCart, EnemyKind.HighPriest, EnemyKind.GiantBrute },    // 14章
                new[] { EnemyKind.HighPriest, EnemyKind.GoldenEagle, EnemyKind.IronPagoda, EnemyKind.WaterChief }, // 15章
                new[] { EnemyKind.ChainHorse, EnemyKind.GoldenEagle, EnemyKind.GiantBrute, EnemyKind.FireCart },   // 16章
                new[] { EnemyKind.FireCart, EnemyKind.CrossbowCapt, EnemyKind.IronPagoda, EnemyKind.HighPriest },  // 17章
                new[] { EnemyKind.WaterChief, EnemyKind.GoldenEagle, EnemyKind.HighPriest, EnemyKind.FireCart },   // 18章
                new[] { EnemyKind.GiantBrute, EnemyKind.IronPagoda, EnemyKind.ChainHorse, EnemyKind.HighPriest },  // 19章
                new[] { EnemyKind.IronPagoda, EnemyKind.FireCart, EnemyKind.GoldenEagle, EnemyKind.HighPriest },   // 20章
            };
            var pool = pools[ch % pools.Length];
            var main = pool[(idx - 1) % pool.Length];
            var sub = pool[idx % pool.Length];
            return (idx == 5 || idx == 10) ? new[] { main } : new[] { main, sub };
        }

        /// <summary>每关都会来的首领，按章节顺序：每章先章中首领，再章末首领。</summary>
        public static readonly EnemyKind[] BossOrder =
        {
            EnemyKind.HeTao, EnemyKind.Boss, EnemyKind.ZhuChaofeng, EnemyKind.Luan, EnemyKind.ZengKui,
            EnemyKind.ShiWen, EnemyKind.HanTao, EnemyKind.HuYan, EnemyKind.LiuMenglong, EnemyKind.GaoQiu,
        };

        public sealed class ChapterDef
        {
            public string Name, Bg, Intro;
            /// <summary>Boss 守第 10 关，MidBoss 守第 5 关。其余关按 BossOrder 轮换，血量仍沿用原来的章节奏。</summary>
            public EnemyKind Boss, MidBoss;
            public TroopMix[] Mix;
            public EnemyKind[] Elites;
            public string[] Levels;
        }

        public static readonly ChapterDef[] Chapters =
        {
            new ChapterDef { Name = "金沙滩", Bg = "battle_bg", Boss = EnemyKind.Boss, MidBoss = EnemyKind.HeTao, Mix = Mix1, Elites = new[] { EnemyKind.Elite },
                Intro = "济州官军来犯水泊",
                Levels = new[] { "金沙滩", "鸭嘴滩", "李家道口", "朱贵酒店", "黄安水寨", "蓼儿洼", "断金亭", "石碣村", "宛子城", "梁山泊" } },
            new ChapterDef { Name = "三打祝家庄", Bg = "battle_bg_ch2", Boss = EnemyKind.Luan, MidBoss = EnemyKind.ZhuChaofeng, Mix = Mix1, Elites = new[] { EnemyKind.Elite },
                Intro = "独龙冈上祝家庄，鹰隼盘旋",
                Levels = new[] { "独龙冈", "盘陀路", "白杨林", "扈家庄", "祝家店", "李家庄", "时迁偷鸡", "吊桥", "祝龙寨", "祝家庄" } },
            new ChapterDef { Name = "夜打曾头市", Bg = "battle_bg_ch3", Boss = EnemyKind.ShiWen, MidBoss = EnemyKind.ZengKui, Mix = Mix1, Elites = new[] { EnemyKind.Elite },
                Intro = "曾家五虎铁甲列阵",
                Levels = new[] { "青州道", "照夜玉狮", "法华寺", "曾家五虎", "曾头北寨", "凌州", "东平府", "东昌府", "曾家大营", "曾头市" } },
            new ChapterDef { Name = "大破连环马", Bg = "battle_bg_ch4", Boss = EnemyKind.HuYan, MidBoss = EnemyKind.HanTao, Mix = Mix1, Elites = new[] { EnemyKind.ChainHorse },
                Intro = "风雪中铁骑连环而来",
                Levels = new[] { "汝宁州", "高唐州", "雪夜", "钩镰枪", "韩滔营", "彭玘营", "金枪班", "徐宁", "连环阵", "呼延大营" } },
            new ChapterDef { Name = "三败高太尉", Bg = "battle_bg_ch5", Boss = EnemyKind.GaoQiu, MidBoss = EnemyKind.LiuMenglong, Mix = Mix1, Elites = new[] { EnemyKind.ChainHorse },
                Intro = "十节度兵马夜袭水泊",
                Levels = new[] { "济州城", "十节度", "王焕", "荆忠", "党世英", "水泊芦荡", "刘梦龙", "牛邦喜", "梁山水寨", "擒高俅" } },
            new ChapterDef { Name = "两赢童贯", Bg = "battle_bg_ch4", Boss = EnemyKind.Luan, MidBoss = EnemyKind.HanTao, Mix = Mix1, Elites = new[] { EnemyKind.IronPagoda },
                Intro = "禁军摆九宫重甲与飞禽奇阵",
                Levels = new[] { "陈桥驿", "睢州城", "九宫阵", "八卦台", "飞熊营", "太乙阵", "中军帐", "虎翼门", "嵩山道", "破童贯" } },
            new ChapterDef { Name = "威震辽国", Bg = "battle_bg_ch3", Boss = EnemyKind.HuYan, MidBoss = EnemyKind.ZengKui, Mix = Mix1, Elites = new[] { EnemyKind.ChainHorse },
                Intro = "北征幽州，辽军铁骑与天门阵齐出",
                Levels = new[] { "檀州城", "蓟州关", "霸州道", "幽州城", "天门阵", "太阳阵", "太阴阵", "混天台", "燕京关", "降辽主" } },
            new ChapterDef { Name = "平定田虎", Bg = "battle_bg_ch2", Boss = EnemyKind.ShiWen, MidBoss = EnemyKind.ZhuChaofeng, Mix = Mix1, Elites = new[] { EnemyKind.GoldenEagle },
                Intro = "晋地崇山，漫天飞雕与巨力士压境",
                Levels = new[] { "盖州城", "沁源县", "壶关口", "昭德府", "晋宁关", "汾阳道", "威胜州", "铜鞮山", "太原城", "擒田虎" } },
            new ChapterDef { Name = "挥师淮西", Bg = "battle_bg", Boss = EnemyKind.LiuMenglong, MidBoss = EnemyKind.HeTao, Mix = Mix1, Elites = new[] { EnemyKind.WaterChief },
                Intro = "淮西水陆并进，水鬼火器轮番突袭",
                Levels = new[] { "宛州城", "山南郡", "纪山军", "隆中山", "荆南道", "西京关", "云安水寨", "东川渡", "南丰城", "平王庆" } },
            new ChapterDef { Name = "决战方腊", Bg = "battle_bg_ch5", Boss = EnemyKind.GaoQiu, MidBoss = EnemyKind.Boss, Mix = Mix1, Elites = new[] { EnemyKind.IronPagoda },
                Intro = "江南终局决战，圣公精锐倾巢而出",
                Levels = new[] { "润州城", "苏州渡", "湖州关", "杭州城", "独松关", "富春江", "睦州道", "乌龙岭", "清溪洞", "帮源洞" } },
            new ChapterDef { Name = "东征海寇", Bg = "battle_bg", Boss = EnemyKind.LiuMenglong, MidBoss = EnemyKind.HeTao, Mix = Mix1, Elites = new[] { EnemyKind.WaterChief },
                Intro = "东海鲸波四起，水师火船并进",
                Levels = new[] { "登州港", "蓬莱阁", "沙门岛", "铁山湾", "黑水礁", "龙王庙", "镇海营", "沧溟渡", "鲸波关", "靖海寨" } },
            new ChapterDef { Name = "血战太行", Bg = "battle_bg_ch2", Boss = EnemyKind.ShiWen, MidBoss = EnemyKind.ZhuChaofeng, Mix = Mix1, Elites = new[] { EnemyKind.GoldenEagle },
                Intro = "太行峭壁险关，飞雕巨力夹击",
                Levels = new[] { "壶口道", "狼牙峡", "悬崖栈", "鹰愁涧", "黑风寨", "白虎岭", "断魂坡", "苍岩关", "太行巅", "镇岳台" } },
            new ChapterDef { Name = "铁甲破金", Bg = "battle_bg_ch4", Boss = EnemyKind.HuYan, MidBoss = EnemyKind.HanTao, Mix = Mix1, Elites = new[] { EnemyKind.ChainHorse },
                Intro = "雁门朔风呼啸，拐子马与铁浮屠压阵",
                Levels = new[] { "雁门道", "飞狐口", "铁马坡", "拐子马", "狼烟台", "寒霜营", "朔风关", "玄甲阵", "铁浮关", "破金营" } },
            new ChapterDef { Name = "决战汴梁", Bg = "battle_bg_ch5", Boss = EnemyKind.GaoQiu, MidBoss = EnemyKind.Boss, Mix = Mix1, Elites = new[] { EnemyKind.IronPagoda },
                Intro = "兵临东京城下，禁军重甲与轰天车齐发",
                Levels = new[] { "陈留驿", "酸枣门", "樊楼街", "封丘门", "禁军营", "宣德门", "枢密院", "殿帅府", "艮岳台", "讨逆殿" } },
            new ChapterDef { Name = "奇门八阵", Bg = "battle_bg_ch3", Boss = EnemyKind.Luan, MidBoss = EnemyKind.ZengKui, Mix = Mix1, Elites = new[] { EnemyKind.HighPriest },
                Intro = "八门遁甲迷阵，妖师法火连环施压",
                Levels = new[] { "休门道", "生门谷", "伤门岭", "杜门林", "景门坡", "死门渊", "惊门寨", "开门坛", "八卦坛", "破天门" } },
            new ChapterDef { Name = "漠北扫穴", Bg = "battle_bg_ch4", Boss = EnemyKind.HuYan, MidBoss = EnemyKind.HanTao, Mix = Mix1, Elites = new[] { EnemyKind.ChainHorse },
                Intro = "直捣漠北狼庭，铁骑狂飙疾袭寨墙",
                Levels = new[] { "阴山道", "黑河渡", "狼居胥", "铁勒营", "苍狼坡", "朔漠关", "白雪营", "风沙岭", "汗庭门", "封狼台" } },
            new ChapterDef { Name = "剑指西夏", Bg = "battle_bg_ch2", Boss = EnemyKind.ShiWen, MidBoss = EnemyKind.ZhuChaofeng, Mix = Mix1, Elites = new[] { EnemyKind.FireCart },
                Intro = "贺兰烽火连天，铁鹞重炮轰城不止",
                Levels = new[] { "延安府", "绥德城", "横山关", "银州渡", "灵州寨", "贺兰道", "铁鹞营", "兴庆关", "镇西门", "定西夏" } },
            new ChapterDef { Name = "南海平波", Bg = "battle_bg", Boss = EnemyKind.LiuMenglong, MidBoss = EnemyKind.HeTao, Mix = Mix1, Elites = new[] { EnemyKind.WaterChief },
                Intro = "南海巨舰压境，水陆空三路齐攻",
                Levels = new[] { "泉州港", "湄洲湾", "飓风礁", "珊瑚岛", "伏波营", "蛟龙峡", "楼船阵", "镇南关", "沧海渊", "靖南溟" } },
            new ChapterDef { Name = "聚义问鼎", Bg = "battle_bg_ch3", Boss = EnemyKind.Luan, MidBoss = EnemyKind.ZengKui, Mix = Mix1, Elites = new[] { EnemyKind.GiantBrute },
                Intro = "群雄齐聚试剑，重甲猛将连番叩关",
                Levels = new[] { "聚义关", "忠义道", "替天台", "罡星阵", "煞星营", "聚星殿", "龙虎台", "九霄门", "问鼎坡", "天罡关" } },
            new ChapterDef { Name = "天罡绝巅", Bg = "battle_bg_ch5", Boss = EnemyKind.GaoQiu, MidBoss = EnemyKind.Boss, Mix = Mix1, Elites = new[] { EnemyKind.IronPagoda },
                Intro = "二百关终极试炼，百战精锐悉数登场",
                Levels = new[] { "玉枢门", "紫微道", "破军营", "七杀岭", "贪狼关", "天魁阵", "天罡殿", "群雄台", "梁山巅", "替天绝巅" } },
        };

        /// <summary>首领关（逢5/10）第 4 波出首领、第 9 波出精英；普通关（非5倍数）不出大首领，第 4 波守关主精英 + 第 9 波压轴精英双节点挑大梁！</summary>
        static readonly int[] BossStageEliteWaves = { 9 };
        static readonly int[] NormalStageEliteWaves = { 4, 9 };
        static readonly int[] Lv1EliteWaves = { 4 };
        static readonly int[] Lv2EliteWaves = { 4 };
        // v1.5.6 P0：拆除第 3 关第 6 波“狂暴+压轴精英”双叠暗雷（原 12-12~13 线上 L3 通关率从 83% 跌至 50%），保留第 4 波守关精英保爽感
        static readonly int[] Lv3EliteWaves = { 4 };
        static readonly int[] Lv4EliteWaves = { 4, 7 };
        public static float BossPace => Balance.Current.WaveStage.BossPace;
        static readonly Role[] BuffCycle = { Sim.Role.Mage, Sim.Role.Archer, Sim.Role.Fighter, Sim.Role.Bomber, Sim.Role.Control, Sim.Role.Archer, Sim.Role.Mage, Sim.Role.Fighter };

        /// <summary>中后期（51~200关）每 5 关鲜明兵种克制主题，推荐职业与本段小怪弱点一一呼应，引导玩家切换预设阵容破局。</summary>
        static Role StageCounterRole(int n, int c)
        {
            if (n <= 50) return BuffCycle[(n * 3 + c) % BuffCycle.Length];
            int block = ((n - 51) / 5) % 10; // 循环 10 套五关克制单元，覆盖至 200 关
            switch (block)
            {
                case 0: return n % 2 == 1 ? Role.Mage : Role.Bomber;     // 重甲破盾阵
                case 1: return n % 10 == 0 ? Role.Bomber : n % 2 == 0 ? Role.Archer : Role.Control; // 飞禽火器袭
                case 2: return n % 2 == 1 ? Role.Control : Role.Fighter; // 铁骑狂飙阵
                case 3: return n % 2 == 0 ? Role.Mage : Role.Archer;     // 天门妖道阵
                case 4: return Role.Archer;                              // 漫天飞雕阵
                case 5: return n % 2 == 0 ? Role.Fighter : Role.Bomber;  // 巨灵重锤阵
                case 6: return n % 2 == 1 ? Role.Bomber : Role.Control;  // 水陆奇袭阵
                case 7: return n % 2 == 0 ? Role.Mage : Role.Fighter;    // 重装投石阵
                case 8: return n % 2 == 1 ? Role.Archer : Role.Control;  // 八骠空地阵
                default: return n % 3 == 0 ? Role.Mage : n % 3 == 1 ? Role.Fighter : Role.Bomber; // 终局综合大考
            }
        }

        /// <summary>
        /// 第 n 关（1 起）的敌人血量倍率（对标《永远的蔚蓝星球》百关推进与卡点曲线）：
        /// 1. 开局第 1 关普通官兵约 175 血（1星射手需3箭、战士/炮手/法师需2击），彻底告别开场一刀秒；
        /// 2. 紧跟完整局外养成曲线 ExpectedPower(n) 并叠加关间压力斜率，前15关爽推破冰，中后期借克制换阵与稳步养成冲榜。
        /// </summary>
        static float SmoothStagePower(int n)
        {
            int maxLv = Chapters.Length * LevelsPerChapter;
            float p0 = Meta.ExpectedPower(System.Math.Max(1, n - 1)) * Meta.ExpectedRoster(System.Math.Max(1, n - 1));
            float p1 = Meta.ExpectedPower(n) * Meta.ExpectedRoster(n);
            float p2 = Meta.ExpectedPower(System.Math.Min(maxLv, n + 1)) * Meta.ExpectedRoster(System.Math.Min(maxLv, n + 1));
            return n == 1 ? p1 : (0.25f * p0 + 0.50f * p1 + 0.25f * p2);
        }

        static float StageHpRaw(int n)
        {
            float raw = HpTune(n) * SmoothStagePower(n) * StageEscalation(n);
            int idx = (n - 1) % LevelsPerChapter + 1;
            if (idx == 5) raw *= 1.09f;
            else if (idx == 10) raw *= 1.15f;
            return raw;
        }

        static float StageHpBase(int n)
        {
            var ws = Balance.Current.WaveStage;
            int target = System.Math.Max(1, n);
            float cur = StageHpRaw(1);
            for (int k = 2; k <= target; k++)
            {
                float minStep = k <= 5 ? ws.StageMinStep1To5 : k <= 15 ? ws.StageMinStep6To15 : k <= 100 ? ws.StageMinStep16Plus : ws.StageMinStep101Plus;
                cur = System.Math.Max(StageHpRaw(k), cur * minStep);
            }
            return cur;
        }

        public static float StageHp(int n) =>
            (Levels != null && n >= 1 && n <= Levels.Length)
                ? Levels[n - 1].HpMul
                : StageHpBase(n) * Balance.Current.WaveStage.GlobalHpMul;

        static float HpTune(int n)
        {
            var ws = Balance.Current.WaveStage;
            return Curve(n, ws.HpTuneStages, ws.HpTuneValues);
        }

        static float StageEscalation(int n) =>
            1f + 0.26f * System.Math.Min(1f, (n - 1) / 5f)
               + 0.005f * System.Math.Min(99, n - 1)
               + 0.0025f * System.Math.Max(0, n - 100);

        static float Curve(int n, float[] xs, float[] ys)
        {
            if (n <= xs[0]) return ys[0];
            for (int i = 1; i < xs.Length; i++)
                if (n <= xs[i]) return ys[i - 1] + (ys[i] - ys[i - 1]) * (n - xs[i - 1]) / (xs[i] - xs[i - 1]);
            return ys[ys.Length - 1];
        }

        public static float StageAtk(int n)
        {
            var ws = Balance.Current.WaveStage;
            float slope = 1.08f
                + 0.022f * System.Math.Min(49, n - 1)
                + 0.014f * System.Math.Min(50, System.Math.Max(0, n - 50))
                + 0.010f * System.Math.Max(0, n - 100);
            float a = Meta.ExpectedWall(n) * slope * ws.GlobalAtkMul;
            // v1.0.12 第2关压缩至 5 波爽局：拆墙伤害微调 0.86×，确保首抽花荣后的休闲新手稳健高血量通关直奔首日十连
            if (n == 2) a *= 0.86f;
            // v1.5.6 P0：第3关为跨过“通3关留存魔法线”关键关，拆墙伤害微调 0.90× 防连跪弃坑
            if (n == 3) a *= 0.90f;
            // 第4关移速放慢后，白板号会靠多出来的走位时间滚起阵容。拆墙伤害略抬，让摸到寨墙的官军能把这关压回去。
            if (n == 4) a *= 1.22f;
            return a;
        }

        /// <summary>v1.5.0「天罡外传」第 11~20 章专属天时词条与氛围色（1~10 章返回 null）。必须声明在 Levels 之前供 BuildLevels 静态初始化读取。</summary>
        public static readonly ChapterAffixDef[] Post100Affixes =
        {
            new ChapterAffixDef {
                Name = "潮汐奔涌", ShortTag = "水雷+65%", TintHex = "D4F0F6", GlowHex = "2EBCE8",
                Desc = "敌军移速 +15%，水雷感电反应伤害 +65%",
                Hint = "推荐配装：阮小七/武松 + 公孙胜/呼延灼打水雷感电",
                EnemySpeedMul = 1.15f, WaterThunderMul = 1.65f,
            },
            new ChapterAffixDef {
                Name = "峭壁狂风", ShortTag = "火风+65%", TintHex = "F6E4CE", GlowHex = "F09A3E",
                Desc = "飞禽与首领冲阵加速 +10%，火借风势反应伤害 +65%",
                Hint = "推荐配装：秦明/魏定国 + 戴宗/林冲打火借风势清屏",
                EnemySpeedMul = 1.10f, FireWindMul = 1.65f,
            },
            new ChapterAffixDef {
                Name = "玄甲铁阵", ShortTag = "雷火+65%", TintHex = "D8E4F4", GlowHex = "7CA4E8",
                Desc = "敌军物理减伤 +12%，雷火轰鸣与灼烧破甲 +65%",
                Hint = "推荐配装：炮手/火法 + 雷系破重甲铁阵",
                EnemyPhysResistAdd = 0.12f, FireThunderMul = 1.65f,
            },
            new ChapterAffixDef {
                Name = "汴京烽火", ShortTag = "暴伤+35%", TintHex = "F8D8C8", GlowHex = "FF6A2E",
                Desc = "每波追加 2 名快攻先遣；开局银两 +50，全军暴伤 +35%",
                Hint = "推荐配装：高暴击输出阵快节奏压制先遣奇兵",
                ExtraScoutsPerWave = 2, BonusStartCoins = 50, CritDmgAdd = 0.35f,
            },
            new ChapterAffixDef {
                Name = "八卦回响", ShortTag = "反应冷却-40%", TintHex = "E4D8F8", GlowHex = "9E62FF",
                Desc = "奇门灵气涌动：敌军气血 +20%；三系元素反应冷却 -40% 且增伤 +25%",
                Hint = "推荐配装：双元素混搭高频连爆水火风雷联招",
                EnemyHpMul = 1.20f, ReactCdMul = 0.60f, AllReactMul = 1.25f,
            },
            new ChapterAffixDef {
                Name = "朔漠风沙", ShortTag = "射手+35%", TintHex = "F4E2B8", GlowHex = "E0A638",
                Desc = "漠北风沙弥漫，敌军移速 +12%；射手伤害 +35% 且火借风势 +50%",
                Hint = "推荐配装：花荣/燕青/张清穿透狙杀配火风扩散",
                EnemySpeedMul = 1.12f, ArcherDmgAdd = 0.35f, FireWindMul = 1.50f,
            },
            new ChapterAffixDef {
                Name = "贺兰炮火", ShortTag = "炮手+35%", TintHex = "F4D6C2", GlowHex = "E85D2A",
                Desc = "西夏重炮压境，敌军气血 +12%；炮手伤害 +35% 且雷火轰鸣 +60%",
                Hint = "推荐配装：凌振/秦明/魏定国重火力轰炸配雷火",
                EnemyHpMul = 1.12f, BomberDmgAdd = 0.35f, FireThunderMul = 1.60f,
            },
            new ChapterAffixDef {
                Name = "沧海雷暴", ShortTag = "天雷感电+75%", TintHex = "CBE4F6", GlowHex = "46B6FF",
                Desc = "敌军气血 +15%；每 12 秒天降雷雾令全场感电，水雷感电伤害 +75%",
                Hint = "推荐配装：水寒控场 + 雷系连锁引爆全场雷暴",
                EnemyHpMul = 1.15f, StormShockPulse = true, WaterThunderMul = 1.75f,
            },
            new ChapterAffixDef {
                Name = "天罡试剑", ShortTag = "全军攻速+25%", TintHex = "F6EAC8", GlowHex = "F2C244",
                Desc = "精锐叩关物抗 +10%，全军攻速 +25% 助力 4★ 觉醒连斩",
                Hint = "推荐配装：主力 4★ 传说英雄与高攻速连击阵",
                EnemyPhysResistAdd = 0.10f, AllSpeedAdd = 0.25f,
            },
            new ChapterAffixDef {
                Name = "替天终章", ShortTag = "全反应+60%", TintHex = "E2D6FA", GlowHex = "B068FF",
                Desc = "终局决战敌军移速 +8%；三系元素反应伤害 +60% 且冷却 -30%",
                Hint = "推荐配装：全员满配神铸 + 双系以上元素反应冲刺 200 关",
                EnemySpeedMul = 1.08f, AllReactMul = 1.60f, ReactCdMul = 0.70f,
            },
        };

        public static ChapterAffixDef ChapterAffixOf(int chapter)
        {
            int idx = chapter - 11;
            return idx >= 0 && idx < Post100Affixes.Length ? Post100Affixes[idx] : null;
        }

        /// <summary>无尽守寨每周轮换的 6 套试炼主题词条。</summary>
        public static ChapterAffixDef EndlessAffixOf(int weekNo)
        {
            int[] pick = { 0, 2, 4, 5, 7, 9 };
            int idx = pick[((weekNo % pick.Length) + pick.Length) % pick.Length];
            return Post100Affixes[idx];
        }

        public static LevelDef[] Levels { get; private set; } = BuildLevels();
        public static int LevelCount => Levels.Length;
        public static LevelDef Level(int no) => Levels[System.Math.Max(1, System.Math.Min(no, Levels.Length)) - 1];

        /// <summary>
        /// v1.5.6 P1 零物理失真的中后期行军快拍系数：
        /// L5+ 主线及副副本在非教学期以 1.16× 实机节拍推进（不改刷怪间距、不畸变 AOE 密度或波次压墙，纯粹压缩 4~5 分钟单局疲劳）：
        /// 免费 1.5× 实效 1.74×（~2.2~2.5 分钟完赛），广告 2.0× 实效 2.32×（~1.7~1.9 分钟完赛），爽感与广告意愿同步拉升。
        /// </summary>
        public const float MidLateTempoScale = 1.16f;

        public static float EffectivePlaybackScale(float uiSpeed, LevelDef stage, bool tutorial)
        {
            if (tutorial || stage == null) return uiSpeed;
            bool midLate = stage.Mode != StageMode.Main || stage.No >= 5;
            return midLate ? uiSpeed * MidLateTempoScale : uiSpeed;
        }

        static Defs()
        {
            Balance.InitWithCodeDefaults();
        }

        internal static void EnsureInitialized() { _ = Heroes.Length; }

        /// <summary>当 BalanceConfig 参数变更时重算四技能说明、派生词条表与 50 关关卡表。</summary>
        public static void RebuildDerived()
        {
            HeroKits.RefreshAll();
            Perks = BuildPerks();
            Levels = BuildLevels();
        }

        static readonly int[] KegWavesShort5 = { 2, 4 };
        static readonly int[] KegWavesShort6 = { 2, 5 };
        static readonly int[] KegWavesShort7 = { 2, 4, 6 };
        static readonly int[] KegWavesRelief = { 2, 4, 6, 8 };
        static readonly int[] KegWavesStd = { 2, 5, 8 };

        static LevelDef[] BuildLevels()
        {
            var ws = Balance.Current.WaveStage;
            var eco = Balance.Current.Economy;
            var list = new List<LevelDef>(Chapters.Length * LevelsPerChapter);
            float prevHpBase = 0f;
            for (int c = 0; c < Chapters.Length; c++)
            {
                var ch = Chapters[c];
                for (int i = 1; i <= LevelsPerChapter; i++)
                {
                    int n = c * LevelsPerChapter + i;
                    float hpRaw = StageHpRaw(n);
                    float minStep = n <= 5 ? ws.StageMinStep1To5 : n <= 15 ? ws.StageMinStep6To15 : n <= 100 ? ws.StageMinStep16Plus : ws.StageMinStep101Plus;
                    float hpBase = n == 1 ? hpRaw : System.Math.Max(hpRaw, prevHpBase * minStep);
                    prevHpBase = hpBase;
                    bool chBoss = i == 5 || i == 10;
                    // 对标《永远的蔚蓝星球》双轨节奏：
                    // - 逢 5 / 10 首领关：第 4 波守关大首领亲自压阵（BossWave = 4），第 9 波出精英副将；
                    // - 普通关（非 5 倍数）：不出大首领（BossWave = 0），第 4 波由守关主精英领军（血量与赏银对齐原第 4 波统领节奏，掉唯一生辰纲），第 9 波再出压轴精英！
                    var elites = StageElites(n);
                    // 首领移速提升至对标《蔚蓝星球》（第4波出→第5波到路中→第7波压墙）后，按真实交战窗口校准第4波首领/统领血量倍率
                    var oldKind = i == 10 ? ch.Boss : i >= 5 || c == 0 ? ch.MidBoss : Chapters[c - 1].Boss;
                    float oldMul = i == 10 ? (c == 0 ? 1.24f : c >= 4 ? 0.40f : c >= 3 ? 0.50f : 0.70f)
                        : i == 5 ? (c == 0 ? 0.38f : 0.58f)
                        : c == 0 ? 0.76f : 0.58f;
                    var boss = i == 10 ? ch.Boss : ch.MidBoss;
                    var wave4Unit = chBoss ? boss : elites[0];
                    float bossMul = c >= 5 && i == 10
                        ? Enemy(EnemyKind.GaoQiu).Hp * 0.40f / Enemy(wave4Unit).Hp
                        : (wave4Unit == oldKind ? oldMul : Enemy(oldKind).Hp * oldMul / Enemy(wave4Unit).Hp);
                    int waves = n == 1 ? 5 : n == 2 ? 5 : n == 3 ? 6 : n == 4 ? 7 : 10;
                    // v1.5.6 P0：取消第 2、3 关末波狂暴，避免新手在 5/6 波短局末尾被狂暴偷家翻车（L4 起温和引入狂暴波）
                    int rageWave = n == 1 ? 5 : n == 2 ? 0 : n == 3 ? 0 : n == 4 ? 6 : ws.MainRageWave;
                    int[] eliteWaves = chBoss ? BossStageEliteWaves : n == 1 ? Lv1EliteWaves : n == 2 ? Lv2EliteWaves : n == 3 ? Lv3EliteWaves : n == 4 ? Lv4EliteWaves : NormalStageEliteWaves;
                    var d = new LevelDef
                    {
                        No = n, Chapter = c + 1, Index = i, Name = ch.Levels[i - 1], Bg = ch.Bg,
                        Intro = chBoss ? $"首领 {Enemy(boss).Name} 亲至，守住寨墙" : n == 1 ? "击退五波官军，守住寨墙" : n == 2 ? "击退五波官军，检验新将威力" : n == 3 ? "连破六波官军，解锁二倍极速特权" : ch.Intro,
                        Waves = waves,
                        BossWave = chBoss ? ws.MainBossWave : 0,
                        RageWave = rageWave,
                        EliteWaves = eliteWaves,
                        EliteKinds = elites, Troops = StageTroops(n),
                        BossKind = boss,
                        BossMul = bossMul,
                        HpMul = hpBase * ws.GlobalHpMul, AtkMul = StageAtk(n),
                        WallHp = ws.WallBaseHp,
                        // v1.0.12 P0-1：首关初始银两保底 165（3次召唤60 + 首次兵法强化100 = 160），彻底消灭前 30 秒干等银两死区！
                        StartCoins = n == 1 ? System.Math.Max(eco.StartCoins, 165) : eco.StartCoins,
                        CountMul = System.Math.Min(1.46f, 1f + 0.006f * System.Math.Min(49, n - 1) + 0.002f * System.Math.Min(50, System.Math.Max(0, n - 50)) + 0.001f * System.Math.Max(0, n - 100)) + (i == 10 ? 0.06f : 0f),
                        KegWaves = n == 6 ? KegWavesRelief : waves <= 5 ? KegWavesShort5 : waves == 6 ? KegWavesShort6 : waves == 7 ? KegWavesShort7 : KegWavesStd,
                        KegDmgMul = n == 4 ? 1.35f : 1f,
                        KegBonusCoin = n == 4 ? 25 : n == 6 ? 20 : 15,
                        StageTheme = n == 1 ? "初阵割草 · 点击火药桶瞬间清屏"
                            : n == 2 ? "铁骑袭寨 · 点爆火药桶一击清潮"
                            : n == 3 ? "火药连环 · 击杀火药兵引爆群敌"
                            : n == 4 ? "天火助阵 · 火药桶伤害+35%且多爆银两"
                            : n == 5 ? "首领激战 · 引爆火药桶重创何涛"
                            : n == 6 ? "割草狂欢 · 四轮火药连爆解压"
                            : n == 10 ? "章末决战 · 炸桶断鼓破黄安"
                            : null,
                    };
                    if (n > 1)
                    {
                        d.BuffRole = StageCounterRole(n, c);
                        d.BuffPct = chBoss ? ws.StageBuffBoss : ws.StageBuffNormal;
                    }
                    if (c >= 10)
                    {
                        var af = ChapterAffixOf(c + 1);
                        d.Affix = af;
                        if (af != null && af.BonusStartCoins > 0) d.StartCoins += af.BonusStartCoins;
                        if (af != null && af.EarlyRageShift > 0) d.RageWave = System.Math.Max(5, d.RageWave - af.EarlyRageShift);
                    }
                    list.Add(d);
                }
            }
            return list.ToArray();
        }

        /// <summary>校场演武：按当前进度出日常演武关（前 5 关平滑护航防新手劝退，中后期保持挑战），每天换增益。</summary>
        public static LevelDef DailyStage(int cleared, int day)
        {
            int n = System.Math.Max(1, System.Math.Min(LevelCount, cleared));
            var b = Level(n);
            var ws = Balance.Current.WaveStage;
            var eco = Balance.Current.Economy;
            bool early = cleared <= 5;
            var d = new LevelDef
            {
                No = n, Chapter = b.Chapter, Index = b.Index, Name = "校场演武", Bg = b.Bg, Intro = "守满十波，夺校场头名",
                Waves = 10,
                BossWave = ws.MainBossWave, RageWave = ws.MainRageWave,
                EliteWaves = BossStageEliteWaves, EliteKinds = new[] { b.EliteKinds[b.EliteKinds.Length - 1] }, Troops = b.Troops,
                BossKind = BossOrder[(day % BossOrder.Length + BossOrder.Length) % BossOrder.Length],
                BossMul = early ? 0.92f : 1.05f,
                HpMul = b.HpMul * (early ? 0.95f : 1.02f),
                AtkMul = b.AtkMul,
                CountMul = b.CountMul + (early ? 0f : 0.04f),
                WallHp = ws.WallBaseHp, StartCoins = eco.StartCoins,
                BuffRole = BuffCycle[(day % BuffCycle.Length + BuffCycle.Length) % BuffCycle.Length], BuffPct = 0.6f,
                Mode = StageMode.Daily,
            };
            return d;
        }

        /// <summary>劫生辰纲：六波，每波一串挑担的，打得越多铜钱越多。</summary>
        public static LevelDef EscortStage(int cleared)
        {
            int n = System.Math.Max(1, System.Math.Min(LevelCount, cleared));
            var b = Level(n);
            var ws = Balance.Current.WaveStage;
            var eco = Balance.Current.Economy;
            return new LevelDef
            {
                No = n, Chapter = b.Chapter, Index = b.Index, Name = "黄泥冈劫纲", Bg = "battle_bg", Intro = "截下生辰纲，挑担越多赏越多",
                Waves = 6, BossWave = 0, RageWave = 5, EliteWaves = new[] { 4 }, PorterWaves = new[] { 1, 2, 3, 4, 5, 6 }, PorterCount = 3,
                EliteKinds = b.EliteKinds, Troops = Mix1, HpMul = b.HpMul * 0.9f, AtkMul = b.AtkMul, CountMul = 0.6f,
                WallHp = ws.WallBaseHp, StartCoins = eco.StartCoins,
                Mode = StageMode.Escort,
            };
        }

        /// <summary>v1.4.0 Sprint D1：全 10 位传说好汉 + 6 位人气史诗共 16 位专属 4 星满星觉醒大形态贴图名（无则返回 null）。</summary>
        public static string Star4Art(HeroId h)
        {
            switch (h)
            {
                case HeroId.HuaRong:    return "hero_huarong_s4";
                case HeroId.WuSong:     return "hero_wusong_s4";
                case HeroId.LinChong:   return "hero_linchong_s4";
                case HeroId.GuanSheng:  return "hero_guansheng_s4";
                case HeroId.LingZhen:   return "hero_lingzhen_s4";
                case HeroId.GongSun:    return "hero_gongsun_s4";
                case HeroId.LuZhiShen:  return "hero_luzhishen_s4";
                case HeroId.YanQing:    return "hero_yanqing_s4";
                case HeroId.LuJunyi:    return "hero_lujunyi_s4";
                case HeroId.QinMing:    return "hero_qinming_s4";
                case HeroId.FanRui:     return "hero_fanrui_s4";
                case HeroId.HuSanniang: return "hero_husanniang_s4";
                case HeroId.AnDaoquan:  return "hero_andaoquan_s4";
                case HeroId.DaiZong:    return "hero_daizong_s4";
                case HeroId.LiKui:      return "hero_likui_s4";
                case HeroId.WuYong:     return "hero_wuyong_s4";
                default: return null;
            }
        }

        public static bool HasStar4Form(HeroId h) => Star4Art(h) != null;

        public static string Star4Title(HeroId h)
        {
            switch (h)
            {
                case HeroId.HuaRong:    return "金翎神臂 · 满星觉醒";
                case HeroId.WuSong:     return "醉拳伏虎 · 满星觉醒";
                case HeroId.LinChong:   return "风雪枪神 · 满星觉醒";
                case HeroId.GuanSheng:  return "青龙武圣 · 满星觉醒";
                case HeroId.LingZhen:   return "轰天雷尊 · 满星觉醒";
                case HeroId.GongSun:    return "紫微雷尊 · 满星觉醒";
                case HeroId.LuZhiShen:  return "金刚禅师 · 满星觉醒";
                case HeroId.YanQing:    return "天巧金弩 · 满星觉醒";
                case HeroId.LuJunyi:    return "金甲麒麟 · 满星觉醒";
                case HeroId.QinMing:    return "熔火炎尊 · 满星觉醒";
                case HeroId.FanRui:     return "玄风魔尊 · 满星觉醒";
                case HeroId.HuSanniang: return "绯凰武神 · 满星觉醒";
                case HeroId.AnDaoquan:  return "青囊济世 · 满星觉醒";
                case HeroId.DaiZong:    return "甲马神行 · 满星觉醒";
                case HeroId.LiKui:      return "狂风战煞 · 满星觉醒";
                case HeroId.WuYong:     return "天机八卦 · 满星觉醒";
                default: return "天罡满星觉醒";
            }
        }

        /// <summary>v1.4.0 Sprint D2：水浒三系元素反应联招（火借风势 / 雷火轰鸣 / 水雷感电）。</summary>
        public enum ElementReactKind { None = 0, FireWind = 1, FireThunder = 2, WaterThunder = 3 }

        public sealed class ElementReactDef
        {
            public ElementReactKind Kind;
            public string Name, Tag, Formula, Desc, ColorHex;
        }

        public static readonly ElementReactDef[] ElementReactions =
        {
            new ElementReactDef
            {
                Kind = ElementReactKind.FireWind,
                Name = "火借风势",
                Tag = "火 + 风",
                Formula = "火系灼烧 × 风系命中",
                Desc = "卷起烈焰旋风 +22% 范围伤并扩散灼烧至周边官军",
                ColorHex = "FF7A28",
            },
            new ElementReactDef
            {
                Kind = ElementReactKind.FireThunder,
                Name = "雷火轰鸣",
                Tag = "火 + 雷",
                Formula = "火系灼烧 × 雷系轰击",
                Desc = "引爆天雷超载 +27% 范围爆裂并震晕小怪 0.2 秒",
                ColorHex = "C864FF",
            },
            new ElementReactDef
            {
                Kind = ElementReactKind.WaterThunder,
                Name = "水雷感电",
                Tag = "水寒 + 雷",
                Formula = "水寒减速 × 雷系电弧",
                Desc = "激发 2 链跃动电弧 +20% 雷伤并附加 3 秒 10% 易伤",
                ColorHex = "2EB8FF",
            },
        };

        public static bool HeroHasFire(HeroId h)
        {
            var d = Hero(h);
            return d.Kind != Sim.Role.Support && d.Element == "火系";
        }

        public static bool HeroHasWind(HeroId h)
        {
            var d = Hero(h);
            return d.Kind != Sim.Role.Support && (d.Element == "风系" || d.Shot == ShotKind.Wind);
        }

        public static bool HeroHasThunder(HeroId h)
        {
            var d = Hero(h);
            return d.Kind != Sim.Role.Support && (d.Element == "雷系" || d.Shot == ShotKind.Lightning);
        }

        public static bool HeroHasWaterFrost(HeroId h)
        {
            var d = Hero(h);
            return d.Kind != Sim.Role.Support && (d.Element == "水系" || d.Shot == ShotKind.Frost || d.Slow > 0f || h == HeroId.RuanXiaoqi);
        }

        public static List<ElementReactDef> ActiveElementReactions(HeroId[] lineup)
        {
            var list = new List<ElementReactDef>();
            if (lineup == null || lineup.Length == 0) return list;
            bool fire = false, wind = false, thunder = false, water = false;
            for (int i = 0; i < lineup.Length; i++)
            {
                var h = lineup[i];
                if (HeroHasFire(h)) fire = true;
                if (HeroHasWind(h)) wind = true;
                if (HeroHasThunder(h)) thunder = true;
                if (HeroHasWaterFrost(h)) water = true;
            }
            if (fire && wind) list.Add(ElementReactions[0]);
            if (fire && thunder) list.Add(ElementReactions[1]);
            if (water && thunder) list.Add(ElementReactions[2]);
            return list;
        }

        public static ElementReactDef ElementReactionOf(ElementReactKind kind)
        {
            int idx = (int)kind - 1;
            return idx >= 0 && idx < ElementReactions.Length ? ElementReactions[idx] : null;
        }

        /// <summary>v1.2.0 Sprint B1：双寨联防异步合作本（6 波高密精英 + 借兄台两位 2★ 王牌直守右翼）。</summary>
        public static LevelDef CoopStage(int cleared, string allyName = "梁山兄台")
        {
            int n = System.Math.Max(5, System.Math.Min(LevelCount, cleared));
            var b = Level(n);
            var ws = Balance.Current.WaveStage;
            var eco = Balance.Current.Economy;
            return new LevelDef
            {
                No = n, Chapter = b.Chapter, Index = b.Index,
                Name = "双寨联防 · 借兄助阵", Bg = b.Bg,
                Intro = "借兄台王牌双核守满 6 波，赢神兵箱与洗炼石",
                Waves = 6, BossWave = 6, RageWave = 5,
                EliteWaves = new[] { 2, 4, 5 },
                EliteKinds = b.EliteKinds,
                Troops = b.Troops,
                BossKind = BossOrder[(n % BossOrder.Length + BossOrder.Length) % BossOrder.Length],
                BossMul = 1.05f,
                HpMul = b.HpMul * 1.02f,
                AtkMul = b.AtkMul,
                CountMul = b.CountMul + 0.14f,
                WallHp = ws.WallBaseHp * 1.15f,
                StartCoins = eco.StartCoins + 40,
                BuffRole = BuffCycle[(n % BuffCycle.Length + BuffCycle.Length) % BuffCycle.Length],
                BuffPct = 0.35f,
                Mode = StageMode.Coop,
            };
        }

        /// <summary>
        /// v1.5.0「梁山无尽守寨」全球统一难度无尽关卡（按周轮换主题与背景，保证周榜绝对公平）：
        /// 第 1 波从约第 18 关起步，每波平滑递增血量、逢 5 波出精英+生辰纲、逢 10 波降大首领！
        /// </summary>
        public static LevelDef EndlessStage(int weekNo)
        {
            var baseLv = Level(18);
            var ws = Balance.Current.WaveStage;
            var eco = Balance.Current.Economy;
            var af = EndlessAffixOf(weekNo);
            string[] bgs = { "battle_bg", "battle_bg_ch2", "battle_bg_ch3", "battle_bg_ch4", "battle_bg_ch5" };
            int bgIdx = ((weekNo % bgs.Length) + bgs.Length) % bgs.Length;
            var role = BuffCycle[((weekNo % BuffCycle.Length) + BuffCycle.Length) % BuffCycle.Length];
            return new LevelDef
            {
                No = 18,
                Chapter = 11 + (((weekNo % 10) + 10) % 10),
                Index = 10,
                Name = $"无尽守寨 · {af.Name}",
                Bg = bgs[bgIdx],
                Intro = $"本周天时「{af.Name}」：{af.Desc} · 守波冲刺全服周榜！",
                Waves = 999,
                BossWave = 10,
                RageWave = 15,
                EliteWaves = new[] { 5, 10 },
                EliteKinds = new[] { EnemyKind.IronPagoda, EnemyKind.FireCart, EnemyKind.WaterChief, EnemyKind.HighPriest, EnemyKind.GiantBrute },
                Troops = StageTroops(105 + (((weekNo % 10) + 10) % 10) * 10),
                BossKind = BossOrder[((weekNo % BossOrder.Length) + BossOrder.Length) % BossOrder.Length],
                BossMul = 0.72f,
                HpMul = baseLv.HpMul * 0.92f,
                AtkMul = baseLv.AtkMul * 0.92f,
                CountMul = 1.12f,
                WallHp = ws.WallBaseHp * 1.15f,
                StartCoins = eco.StartCoins + 60 + af.BonusStartCoins,
                BuffRole = role,
                BuffPct = 0.30f,
                Mode = StageMode.Endless,
                Affix = af,
                EndlessWeek = weekNo,
            };
        }

        /// <summary>每波的兵（不含精英、首领、生辰纲），按独立权重逐步混入，第1波纯基础步卒。</summary>
        public static List<EnemyKind> WaveTroops(LevelDef st, int wave, Rng rng)
        {
            var list = new List<EnemyKind>();
            int cappedWave = st.Mode == StageMode.Endless ? System.Math.Min(12, wave) : wave;
            int total = System.Math.Max(1, (int)System.Math.Round(WaveCount(cappedWave) * st.CountMul));
            if (st.Mode == StageMode.Endless && wave > 10)
                total = System.Math.Min(30, total + (wave - 10) / 3);
            if (st.Affix != null && st.Affix.ExtraScoutsPerWave > 0 && wave >= 2)
                for (int k = 0; k < st.Affix.ExtraScoutsPerWave; k++) list.Add(EnemyKind.Scout);
            for (int i = 0; i < total; i++)
            {
                float r = rng.F(), acc = 0f;
                EnemyKind k = EnemyKind.Soldier;
                foreach (var m in st.Troops)
                {
                    if (cappedWave < m.From) continue;
                    acc += m.Base + (cappedWave - m.From) * m.Grow;
                    if (r < acc) { k = m.Kind; break; }
                }
                list.Add(k);
            }
            return list;
        }
    }
}
