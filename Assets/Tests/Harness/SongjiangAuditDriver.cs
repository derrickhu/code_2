#if STUDIO_TEST_HARNESS
using System.Collections;
using System.Collections.Generic;
using Liangshan;
using Liangshan.Sim;
using Studio.TestHarness;
using UnityEngine;

namespace Songjiang.TestHarness
{
    /// <summary>
    /// 《宋江别慌张》全界面双分辨率 4 层 TDD 审美与体验巡检驱动（com.studio.test-harness v2.3）：
    /// - 仅在构建宏 STUDIO_TEST_HARNESS + 命令行 -studio-audit 激活，微信/抖音正式包 0 字节入侵；
    /// - 覆盖合规启动页、五大旗舰主界页签、4★天罡觉醒详情、6套装备披风、水泊元素联招图鉴、双轨混音设置与实机动态战斗舞台（0.35s 双帧像素活力核验）。
    /// </summary>
    public sealed class SongjiangAuditDriver : IAestheticAuditDriver
    {
        LoadingScreen _loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoAttachIfAuditMode()
        {
            if (!DualResAuditRunner.HasCliAuditFlag(out string outDir, out string profile, out bool capsule))
                return;
            DualResAuditRunner.StartAudit(new SongjiangAuditDriver(), outDir, profile, capsule);
        }

        public string ProjectName => "宋江别慌张 (code_2)";
        public float DesignWidth => Ui.W;
        public float DesignHeight => Ui.H;

        public ArtStyleProfile GetArtStyleProfile() => new ArtStyleProfile
        {
            styleName = "liangshan_warm_scroll",
            description = "水泊梁山古风厚涂羊皮卷 UI + 冷暖分层战场舞台（高可读暖金墨色对比）。",
            maxPureWhiteRatio = 0.22f,
            maxNeonGlareRatio = 0.12f,
            minStageLuminanceSpan = 0.30f,
            minStageFigureGroundSep = 0.04f,
            enforceTextContrast = true,
            minBareTextContrast = 2.65f,
            minLargeTextContrast = 2.35f,
        };

        public IEnumerator WaitUntilGameReady()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while ((Game.I == null || Ui.Root == null || Profile.S == null) && Time.realtimeSinceStartup < deadline)
                yield return null;

            // 构造丰富中后期活跃存档（全好汉解锁、第 18 关进度、全部系统开放、引导已完成、零 Debug GM 按钮）
            var s = Meta.ExpectedSave(18);
            s.Cleared = 18;
            s.Selected = 19;
            s.GuideStage = Meta.GuideLoopDone;
            s.TutorialDone = 1;
            s.GuideFlags = ~0;
            s.Stamina = Meta.StaminaMax;
            s.Ingots = 2680;
            s.Copper = 48500;
            for (int i = 0; i < Defs.HeroCount; i++)
                if (s.HeroLv[i] < 1) s.HeroLv[i] = 5;
            // 上阵水火风雷联动阵容（卢俊义/吴用/秦明/樊瑞），直观展示元素联招与 4★ 形态
            s.Lineup = new[] { (int)HeroId.LuJunyi, (int)HeroId.WuYong, (int)HeroId.QinMing, (int)HeroId.FanRui };
            Profile.Volatile = true;
            Gm.Force = false;
            Profile.Use(s);
            for (int f = 0; f < 6; f++) yield return null;
        }

        public RectTransform ResolvePhoneRoot() => Ui.Root;

        public void ConfigureResolutionProfile(string profileName, bool simulateCapsule, float simulatedCapsuleBottomPx)
        {
            if (simulateCapsule)
            {
                Ui.FakeSafeTopPx = simulatedCapsuleBottomPx;
                // Ui.MeasureSafe 对 FakeSafeBottomPx 取半，传 5.2% 精确对齐 2.6% 全面屏底部安全区
                Ui.FakeSafeBottomPx = Screen.height * 0.052f;
            }
            else
            {
                Ui.FakeSafeTopPx = 0f;
                Ui.FakeSafeBottomPx = 0f;
            }
            Ui.InvalidateSafeArea();
            if (Game.I != null) Game.I.RefreshViewport();
        }

        public IReadOnlyList<AuditScenario> BuildScenarios() => new List<AuditScenario>
        {
            new AuditScenario
            {
                Id = "loading_boot",
                Label = "合规统一启动 Loading 页",
                IsLoadingScreen = true,
                SettleFrames = 8,
                ExtraWaitSec = 0.20f,
                EnterRoutine = EnterLoading,
                ExitRoutine = ExitLoading,
            },
            new AuditScenario
            {
                Id = "home_battle",
                Label = "主界面 · 出征页（旗舰底栏）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabBattle),
            },
            new AuditScenario
            {
                Id = "home_hero",
                Label = "主界面 · 好汉页（6预设阵容）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabHero),
            },
            new AuditScenario
            {
                Id = "modal_hero_s4",
                Label = "好汉详情 · 4★天罡觉醒形态",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterHeroDetailStar4,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "modal_bond_tip",
                Label = "水泊元素联招图鉴弹窗",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterBondTip,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "home_forge",
                Label = "主界面 · 寨主锻造页",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabForge),
            },
            new AuditScenario
            {
                Id = "modal_cloak",
                Label = "披风洗炼弹窗（6套装备预设）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterCloakModal,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "home_fort",
                Label = "主界面 · 山寨经营页",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabFort),
            },
            new AuditScenario
            {
                Id = "home_shop",
                Label = "主界面 · 坊市招募页",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = () => OpenHomeTab(HomeScreen.TabShop),
            },
            new AuditScenario
            {
                Id = "modal_settings",
                Label = "设置与双轨混音器弹窗",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSettings,
                ExitRoutine = CloseModals,
            },
            new AuditScenario
            {
                Id = "home_battle_s101",
                Label = "主界面 · 第101关天时词条（破界篇）",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterHomeBattleStage101,
                ExitRoutine = RestoreMidgameSave,
            },
            new AuditScenario
            {
                Id = "modal_centurion",
                Label = "破百飞升大捷卷轴（101-200关启幕）",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterCenturionBanner,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_endless_hub",
                Label = "梁山无尽守寨 · 每周重置大厅",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterEndlessHub,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_lord_skin_v150",
                Label = "破百华服 · 平辽大元帅（120关免费）",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterLordSkinMarshal,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_weapon_skin_v150",
                Label = "破百武器幻化 · 天罡太阿剑（150关免费）",
                SettleFrames = 10,
                ExtraWaitSec = 0.30f,
                EnterRoutine = EnterWeaponSkinTaiE,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_rank_endless",
                Label = "全服排行榜 · 无尽周榜4页签",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterRankEndless,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_social_hall",
                Label = "聚义堂 · 聚义借将与义气分红",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSocialAssist,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_social_coop",
                Label = "聚义堂 · 双寨联防 借兄破阵",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSocialCoop,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_social_squad",
                Label = "聚义堂 · 三人聚义小队周宝箱",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSocialSquad,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_social_peers",
                Label = "聚义堂 · 同袍互赞与荣耀战报",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterSocialPeers,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_escort",
                Label = "水寨 · 智取生辰纲镖队",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterEscort,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_daily",
                Label = "校场 · 校场演武",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterDaily,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_idle",
                Label = "金库 · 巡山奖励",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterIdle,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_welfare_v158",
                Label = "每日福利 · 首看破冰礼与14日战令入口",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterWelfareV158,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "modal_battle_pass_v158",
                Label = "14日聚义战令 · 纯IAA双轨界面",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterBattlePassV158,
                ExitRoutine = CloseModalsAndRestoreMidgame,
            },
            new AuditScenario
            {
                Id = "battle_live",
                Label = "实机战斗舞台 · 金沙滩暗青石板与火药桶割草",
                IsGameplayStage = true,
                CheckMotionVitality = true,
                MotionSampleDelaySec = 0.35f,
                StageViewportBox = new NormalizedRect { x = 0.05f, y = 0.14f, w = 0.90f, h = 0.50f },
                SettleFrames = 12,
                ExtraWaitSec = 0.35f,
                EnterRoutine = EnterLiveBattle,
            },
            new AuditScenario
            {
                Id = "battle_cards_f1",
                Label = "局内三选一 · 形态质变与联动徽标卡面",
                SettleFrames = 10,
                ExtraWaitSec = 0.25f,
                EnterRoutine = EnterBattleCardsF1,
                ExitRoutine = () => OpenHomeTab(HomeScreen.TabBattle),
            },
        };

        IEnumerator EnterLoading()
        {
            if (Game.I != null) Game.I.ShowHome(HomeScreen.TabBattle);
            yield return null;
            _loading = LoadingScreen.Open(true);
            _loading.SetProgressForInspect(0.68f, "正在进入水泊梁山…");
            yield return null;
        }

        IEnumerator ExitLoading()
        {
            if (_loading != null)
            {
                _loading.HideImmediate();
                _loading = null;
            }
            yield return null;
        }

        IEnumerator OpenHomeTab(int tab)
        {
            if (Game.I == null) yield break;
            if (Game.I.Home == null)
                Game.I.ShowHome(tab);
            else
            {
                CloseAllLayerModals();
                Game.I.Home.SetTab(tab);
            }
            yield return null;
        }

        IEnumerator EnterHeroDetailStar4()
        {
            yield return OpenHomeTab(HomeScreen.TabHero);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.HeroDetail(Game.I.Home.Layer, HeroId.LuJunyi, true);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterBondTip()
        {
            yield return OpenHomeTab(HomeScreen.TabHero);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.BondTip(Game.I.Home.Layer, Meta.Lineup(Profile.S));
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterCloakModal()
        {
            yield return OpenHomeTab(HomeScreen.TabForge);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Cloak(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterSettings()
        {
            yield return OpenHomeTab(HomeScreen.TabBattle);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Settings(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterHomeBattleStage101()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 125;
                s.Selected = 101;
                s.GuideFlags = ~0;
            }
            CloseAllLayerModals();
            if (Game.I != null) Game.I.ShowHome(HomeScreen.TabBattle);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterCenturionBanner()
        {
            var s = Profile.S;
            if (s != null) { s.Cleared = 100; s.Selected = 101; s.GuideFlags = ~0; }
            yield return OpenHomeTab(HomeScreen.TabBattle);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.ShowCenturionBanner(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterEndlessHub()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 125;
                Meta.EnsureEndlessWeek(s, Profile.TodayCst);
                s.EndlessBestWave = 18;
                s.EndlessBestKills = 240;
                s.EndlessAllTimeWave = 24;
                s.EndlessClaimed = 1; // Wave 5 claimed, Waves 10 & 15 ready to claim
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.EndlessHub(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterLordSkinMarshal()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 155;
                Meta.UnlockLordSkin(s, 4);
                Meta.EquipLordSkin(s, 4);
                Meta.UnlockWeaponSkin(s, 4);
                Meta.EquipWeaponSkin(s, 4);
            }
            yield return OpenHomeTab(HomeScreen.TabForge);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.LordAppearance(Game.I.Home.Layer, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterWeaponSkinTaiE()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 155;
                Meta.UnlockWeaponSkin(s, 4);
                Meta.EquipWeaponSkin(s, 4);
            }
            yield return OpenHomeTab(HomeScreen.TabForge);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.WeaponSword(Game.I.Home.Layer, null, 1);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterRankEndless()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 125;
                Meta.EnsureEndlessWeek(s, Profile.TodayCst);
                s.EndlessBestWave = 18;
                s.EndlessBestKills = 240;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                RankUi.Open(Game.I.Home.Layer, RankService.BoardEndless, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterSocialAssist()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.DividendPending = 90;
                s.DividendTotalHelped = 6;
                s.SquadCode = "LS-8K9M";
                s.SquadValorSelf = 420;
                s.SquadValorTeam = 860;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaSocialUi.Open(Game.I.Home.Layer, 0, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterSocialCoop()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.CoopClears = 5;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaSocialUi.Open(Game.I.Home.Layer, 1, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterSocialSquad()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.SquadCode = "LS-8K9M";
                s.SquadWeek = Meta.EndlessWeekOf(Profile.TodayCst);
                s.SquadValorSelf = 420;
                s.SquadValorTeam = 860;
                s.SquadChestMask = 1;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaSocialUi.Open(Game.I.Home.Layer, 2, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterSocialPeers()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.EndlessAllTimeWave = 18;
                s.PeerLikesToday = 1;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaSocialUi.Open(Game.I.Home.Layer, 3, null);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterEscort()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.BestEscortStage = 18;
                s.BestEscortPorters = 14;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Escort(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterDaily()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.DailyWonDay = Profile.Today + 1;
            }
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Daily(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterIdle()
        {
            yield return OpenHomeTab(HomeScreen.TabFort);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Idle(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterWelfareV158()
        {
            var s = Profile.S;
            if (s != null)
            {
                Meta.RollDay(s, Profile.Today);
                if (s.Task != null && (int)Act.Ad < s.Task.Length) s.Task[(int)Act.Ad] = 0;
                s.PassExp = 240;
                s.PassFreeBits = 1;
                s.PassAdCount = 1;
                s.PassAdvUnlocked = 0;
            }
            yield return OpenHomeTab(HomeScreen.TabBattle);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.Welfare(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator EnterBattlePassV158()
        {
            var s = Profile.S;
            if (s != null)
            {
                Meta.RollDay(s, Profile.Today);
                if (s.Task != null && (int)Act.Ad < s.Task.Length) s.Task[(int)Act.Ad] = 1;
                s.PassExp = 360;
                s.PassFreeBits = 1;
                s.PassAdCount = 1;
                s.PassAdvUnlocked = 0;
            }
            yield return OpenHomeTab(HomeScreen.TabBattle);
            yield return null;
            if (Game.I?.Home?.Layer != null)
                MetaUi.BattlePass(Game.I.Home.Layer);
            yield return new WaitForSecondsRealtime(0.25f);
        }

        IEnumerator RestoreMidgameSave()
        {
            var s = Profile.S;
            if (s != null)
            {
                s.Cleared = 18;
                s.Selected = 19;
                s.LordSkin = 0;
                s.WeaponSkin = 0;
                s.GuideFlags = ~0;
            }
            yield return null;
        }

        IEnumerator CloseModalsAndRestoreMidgame()
        {
            CloseAllLayerModals();
            yield return RestoreMidgameSave();
        }

        IEnumerator EnterLiveBattle()
        {
            if (Game.I == null) yield break;
            // 进入第 2 关（金沙滩暗青石板路 + 骑兵/火药兵群潮 + 战场可点爆火药桶），验证 F2 割草与对比度升级
            Game.I.StartLevel(2, false, false, false);
            float wait = Time.realtimeSinceStartup + 8f;
            while (Game.I.CurrentBattle == null && Time.realtimeSinceStartup < wait)
                yield return null;
            var bv = Game.I.CurrentBattle;
            if (bv != null)
            {
                bv.Speed = 1.5f;
                bv.Auto = new Bot(42);
                if (bv.B != null && bv.B.Kegs.Count == 0)
                    bv.B.SpawnPowderKeg(new V2(0.15f, 1.35f));
                float minRunUntil = Time.realtimeSinceStartup + 4.8f;
                float maxRunUntil = Time.realtimeSinceStartup + 11.0f;
                while (Time.realtimeSinceStartup < maxRunUntil && bv != null && bv.B != null)
                {
                    if (bv.B.Kegs.Count == 0 && bv.B.Phase == Phase.Running)
                        bv.B.SpawnPowderKeg(new V2(0.15f, 1.35f));
                    if (Time.realtimeSinceStartup >= minRunUntil && bv.B.Phase == Phase.Running && bv.B.Enemies.Count >= 6 && bv.B.Shots.Count > 0)
                        break;
                    yield return null;
                }
                // 再推进 0.20s 让齐射弹道与命中特效铺满舞台
                float settle = Time.realtimeSinceStartup + 0.20f;
                while (Time.realtimeSinceStartup < settle && bv != null && bv.B != null)
                    yield return null;
            }
        }

        IEnumerator EnterBattleCardsF1()
        {
            var bv = Game.I != null ? Game.I.CurrentBattle : null;
            if (bv == null || bv.B == null) yield break;
            bv.Auto = null;
            bv.B.Coins = 10000;
            bv.B.Enhances = 0;
            if (bv.B.Phase == Phase.Running)
                bv.B.Enhance();
            yield return new WaitForSecondsRealtime(0.45f);
        }

        IEnumerator CloseModals()
        {
            CloseAllLayerModals();
            yield return null;
        }

        static void CloseAllLayerModals()
        {
            var layer = Game.I?.Home?.Layer;
            if (layer == null) return;
            for (int i = layer.childCount - 1; i >= 0; i--)
                Object.Destroy(layer.GetChild(i).gameObject);
        }
    }
}
#endif
