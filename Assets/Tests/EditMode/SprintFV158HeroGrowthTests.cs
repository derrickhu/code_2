using System.Linq;
using Liangshan.Sim;
using NUnit.Framework;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.5.8 Sprint F1 回归门禁（对标《永远的蔚蓝星球》好汉养成解放与局内形态质变）：
    /// 1. 通关第 1 关即开放传说池、首橙 10 抽必出，首日迎新十连 100% 破冰传说且附赠 4 碎片立升 2 级开大招；
    /// 2. 技能突破前移至 Lv.2(大招/奥义+爆发) / Lv.5(本命绝技+20%伤) / Lv.8(独门强化+冷却-10%) / Lv.12(专属质变+免负面)；
    /// 3. 合成升星肉眼提速（StarSpeed 1.12/1.22/1.34）且 2★ 初始好汉立获弹幕/范围/弹跳质变；
    /// 4. 全对局前两次三选一必保底形态质变/大招/多发/连锁卡，告别三张纯数值白板发牌。
    /// </summary>
    public class SprintFV158HeroGrowthTests
    {
        [Test]
        public void Day1TenPullAfterStage1GuaranteesLegendaryWithInstantUltShards()
        {
            Assert.AreEqual(1, Meta.OrangeOpen, "通第 1 关即应开放传说池");
            Assert.AreEqual(10, Meta.FirstOrangePity, "首橙小保底应压至 10 抽，首日十连必破冰");

            for (int seed = 1; seed <= 30; seed++)
            {
                var s = Meta.NewSave(10000);
                s.Cleared = 1;
                Assert.IsTrue(Meta.OrangeOpened(s));

                var pulls = Meta.Recruit(s, 10, new Rng(seed * 73 + 11));
                Assert.AreEqual(10, pulls.Count);
                var legendPull = pulls.FirstOrDefault(p => Defs.Hero(p.Hero).Rarity == 4);
                Assert.IsNotNull(legendPull, $"seed={seed} 首日十连必须 100% 破冰传说好汉");
                Assert.AreEqual(4, Defs.Hero(pulls[9].Hero).Rarity, "十连压轴卡位应展示最高稀有度传说");
                Assert.GreaterOrEqual(s.Shards[(int)legendPull.Hero], Meta.ShardCost(1),
                    $"seed={seed} 首张破冰传说应附赠足够碎片，拿到即刻可升至 2 级解锁天罡大招");
                Assert.IsTrue(Meta.LevelUp(s, legendPull.Hero), "拿到首日传说后应立刻能升至 2 级");
                Assert.AreEqual(Meta.UltLv, s.HeroLv[(int)legendPull.Hero]);
            }
        }

        [Test]
        public void HeroSkillUnlocksAreFrontLoadedToDay1AndEarlyGrowthIsTangible()
        {
            Assert.AreEqual(2, Meta.UltLv);
            Assert.AreEqual(2, Meta.SurgeLv);
            Assert.AreEqual(5, Meta.PassiveLv);
            Assert.AreEqual(8, Meta.Opt15Lv);
            Assert.AreEqual(12, Meta.TopLv);
            Assert.AreEqual(12, Meta.NoPenaltyLv);

            // 前期每级 +16%，5 级绝技触发 +20% 爆发，Lv.5 伤害接近 Lv.1 的两倍
            Assert.AreEqual(1.16f, Meta.HeroDmg(2), 1e-4f);
            Assert.AreEqual(1.64f * 1.2f, Meta.HeroDmg(5), 1e-4f);

            // Lv.2 的好汉即可在战中刷出大招/奥义，Lv.5 自动拥有本命绝技，Lv.12 激活 HasLv20 专属质变
            var lu = new[] { HeroId.GongSun, HeroId.HuaRong, HeroId.ShiXiu, HeroId.KongLiang };
            var lo = Loadout.Plain(lu);
            lo.Lv[(int)HeroId.GongSun] = 2;
            lo.Lv[(int)HeroId.HuaRong] = 5;
            lo.Lv[(int)HeroId.ShiXiu] = 12;
            var b = new Battle(19, lu, Defs.Level(2), lo);
            Assert.IsTrue(b.HasSig(HeroId.HuaRong), "5 级即自动解锁本命绝技");
            Assert.IsTrue(b.HasLv20(HeroId.ShiXiu), "12 级即激活专属机制质变");
            Assert.IsFalse(b.HasLv20(HeroId.HuaRong));

            b.Slots[0].Unit = new Unit { Id = 1, Hero = HeroId.GongSun, Star = 2 };
            bool sawUlt = false;
            for (int k = 0; k < 40 && !sawUlt; k++)
            {
                b.Coins = 1000000;
                if (!b.Enhance()) break;
                if (b.Choices.Any(p => p.Ult && p.Hero == HeroId.GongSun)) sawUlt = true;
                b.Pick(0);
            }
            Assert.IsTrue(sawUlt, "2 级传说好汉必须能在局内刷出大招卡");
        }

        [Test]
        public void TwoStarMergeDeliversVisibleProjectileAndSpeedLeaps()
        {
            Assert.GreaterOrEqual(Defs.StarSpeed[1], 1.10f, "2★ 攻速须明显提感（>=1.10×）");
            Assert.GreaterOrEqual(Defs.StarSpeed[2], 1.16f, "3★ 攻速须 >=1.16×");

            // 解珍 2★ 双矢连发（无免费穿透，肉眼可见双箭齐发）
            var xz2 = StarTraits.Fx(Defs.Hero(HeroId.XieZhen), 2);
            Assert.AreEqual(1, xz2.Shots, "解珍 2★ 应立即获得双矢齐发质变");
            Assert.AreEqual(0, xz2.Pierce, "狙杀型射手 2★ 严禁偷塞免费穿透");

            // 孔亮 2★ 重装爆裂 +35% 范围；石秀 2★ 破势横扫 +40% 范围；马灵 2★ 扩印震慑 +40% 范围且附带眩晕
            Assert.GreaterOrEqual(StarTraits.Fx(Defs.Hero(HeroId.KongLiang), 2).Area, 0.34f);
            Assert.GreaterOrEqual(StarTraits.Fx(Defs.Hero(HeroId.ShiXiu), 2).Area, 0.39f);
            Assert.GreaterOrEqual(StarTraits.Fx(Defs.Hero(HeroId.MaLing), 2).Area, 0.39f);
            Assert.Greater(StarTraits.Fx(Defs.Hero(HeroId.MaLing), 2).StunP, 0f);
        }

        [Test]
        public void FirstTwoEnhancesInAnyBattleGuaranteeFormMutationCards()
        {
            var lu = new[] { HeroId.XieZhen, HeroId.ShiXiu, HeroId.KongLiang, HeroId.MaLing };
            for (int seed = 1; seed <= 25; seed++)
            {
                var lo = Loadout.Plain(lu);
                for (int i = 0; i < lu.Length; i++) lo.Lv[(int)lu[i]] = 2;
                var b = new Battle(seed * 31 + 7, lu, Defs.Level(2), lo);
                b.Slots[0].Unit = new Unit { Id = 1, Hero = lu[0], Star = 2 };
                b.Slots[1].Unit = new Unit { Id = 2, Hero = lu[1], Star = 1 };
                b.Slots[2].Unit = new Unit { Id = 3, Hero = lu[2], Star = 1 };

                for (int round = 0; round < 2; round++)
                {
                    b.Coins = 100000;
                    Assert.IsTrue(b.Enhance(), $"seed={seed} round={round} 应正常进入三选一");
                    Assert.IsTrue(b.Choices.Any(Battle.IsFormMutationPerk),
                        $"seed={seed} 第 {round + 1} 次强化必须至少包含 1 张形态质变/弹幕/大招卡");
                    b.Pick(0);
                }
            }
        }

        [Test]
        public void SprintF2_SwarmVanguardSurgeAndL1ToL10HandcraftedBeatsWork()
        {
            // 1) 开波前锋涌入：开局 1.5s 内至少 3 名先锋官军冲出城门告别空场
            var b1 = new Battle(11, Meta.Starters, Defs.Level(1));
            for (int i = 0; i < 30; i++) b1.Update(0.05f);
            Assert.GreaterOrEqual(b1.Enemies.Count, 3, "第1波前1.5s必须已有成群先锋涌出城门");

            // 2) L3 提前引入自爆火药兵，L4 启用天火助阵，L6 启用四轮割草狂欢，L1~L100 严格保持 Post100 Affix 为空
            Assert.IsTrue(Defs.Level(3).Troops.Any(t => t.Kind == EnemyKind.FireBomb), "第3关应提前引入火药兵连环爆破爽点");
            Assert.Greater(Defs.Level(4).KegDmgMul, 1.3f, "第4关应启用天火助阵火药桶增伤主题");
            Assert.GreaterOrEqual(Defs.Level(6).KegWaves.Length, 4, "第6关解压狂欢应配置4轮火药桶");
            Assert.IsNull(Defs.Level(4).Affix, "前100关不得污染 Post-100 天时词条字段");
        }

        [Test]
        public void SprintF2_InteractivePowderKegsDetonateChainAndChunkBosses()
        {
            var b = new Battle(42, Meta.Starters, Defs.Level(5));
            var k1 = b.SpawnPowderKeg(new V2(0f, 1.2f));
            var k2 = b.SpawnPowderKeg(new V2(1.4f, 1.3f));
            Assert.AreEqual(2, b.Kegs.Count);

            var minion = new Enemy { Id = 801, Def = Defs.Enemy(EnemyKind.Soldier), Hp = 200f, MaxHp = 200f, Pos = new V2(0.4f, 1.2f) };
            var boss = new Enemy { Id = 802, Def = Defs.Enemy(EnemyKind.HeTao), Hp = 10000f, MaxHp = 10000f, Pos = new V2(-0.5f, 1.4f) };
            b.Enemies.Add(minion);
            b.Enemies.Add(boss);
            int coinsBefore = b.Coins;

            Assert.IsTrue(b.DetonateKeg(k1.Id), "点击火药桶应立即引爆");
            Assert.IsTrue(k1.Exploded);
            Assert.IsTrue(k2.Exploded, "邻近火药桶应被连锁引爆");
            Assert.IsTrue(minion.Dead, "双桶连爆应瞬间清灭范围内小兵");
            Assert.LessOrEqual(boss.Hp, 8000f, "火药桶连爆应重创范围内首领至少 ~20% 血量");
            Assert.Greater(boss.Stun, 0f, "火药桶爆炸应短眩晕首领");
            Assert.Greater(b.Coins, coinsBefore, "引爆火药桶应奖励额外银两");
            Assert.GreaterOrEqual(b.Events.Count(e => e.Type == Ev.KegExplode), 2, "双桶连锁应发出2次火药引爆事件");
        }

        [Test]
        public void SprintF2_OpticalVfxAndPowderKegAssetsExistOnDisk()
        {
            string[] req =
            {
                "Assets/Resources/Art/fx_explode.png",
                "Assets/Resources/Art/fx_arrow_blast.png",
                "Assets/Resources/Art/fx_keg_blast.png",
                "Assets/Resources/Art/fx_keg_ring.png",
                "Assets/Resources/Art/prop_powder_keg.png",
            };
            foreach (var p in req)
                Assert.IsTrue(System.IO.File.Exists(p), $"缺失 Sprint F2 核心视觉资产：{p}");
        }
    }
}
