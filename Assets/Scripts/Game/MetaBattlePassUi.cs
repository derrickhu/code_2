using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// v1.5.8 Wave A：14 日纯 IAA「聚义战令」双轨界面（零内购合规 · 免费基础轨 + 观影 3 次/畅玩卡直领解锁进阶轨）。
    /// 复用既有手绘木栓挂板（quest_tray）、九宫格凹槽（modal_well）与三态横条（row / row_claim / row_done），零新增贴图包体。
    /// </summary>
    public static partial class MetaUi
    {
        public static void BattlePass(Transform layer)
        {
            int today = Profile.Today;
            Meta.RollDay(S, today);
            const float ph = 1320f;
            var m = Modal(layer, "battle_pass", "聚义战令", new Vector2(940f, ph), out var p, Pal.Hex("2C6E9E"), 24f);

            int lv = Meta.PassLevel(S);
            int curExp = Meta.PassLevelExp(S);
            int daysLeft = Meta.PassDaysLeft(S, today);
            bool advOn = Meta.IsPassAdvUnlocked(S);
            int adsLeft = Meta.PassAdvAdsLeft(S);
            int badge = Meta.PassBadge(S);

            // 1. 顶部 14 日战令概览挂板（左等级大勋章 + 中经验进度条 + 右一键全领 / 看视频解锁进阶）
            var head = Ui.Rect(p, "passHead");
            head.sizeDelta = new Vector2(856f, 256f);
            head.anchoredPosition = new Vector2(0f, 448f);
            Ui.Skin(head, "gacha_dock_gold", new Vector2(856f, 256f), Vector2.zero, 0.85f, null, "bg").raycastTarget = false;

            var lvBox = Ui.Rect(head, "lvBadge");
            lvBox.sizeDelta = new Vector2(150f, 150f);
            lvBox.anchoredPosition = new Vector2(-334f, 4f);
            Ui.Box(lvBox, new Vector2(156f, 156f), Vector2.zero, Pal.Gold.A(0.32f), Art.SoftDot).raycastTarget = false;
            Ui.Icon(lvBox, "ic_crown", 104f, new Vector2(0f, 18f)).raycastTarget = false;
            Ui.Outlined(lvBox, $"Lv.{lv}", 34, Pal.Hex("FFF6C4"), new Vector2(0f, -44f), new Vector2(140f, 44f), Pal.Hex("2C1404"), 2.2f).raycastTarget = false;

            Ui.Outlined(head, $"14 日聚义战令 · 剩 {daysLeft} 天", 32, Pal.Hex("FFE99C"),
                new Vector2(28f, 84f), new Vector2(540f, 42f), Pal.Hex("241206"), 2.0f, TextAnchor.MiddleLeft);
            string subDesc = advOn
                ? "进阶已激活 · 出征/观影自动升级领双轨"
                : $"累计观影 {Meta.PassAdvNeedAds} 次即解锁全周期 3 倍进阶豪礼！";
            var subLbl = Ui.Label(head, subDesc, 22, Pal.Hex("D6E6F4"),
                new Vector2(28f, 44f), new Vector2(540f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy);
            subLbl.raycastTarget = false;

            float expFrac = lv >= Meta.PassMaxLv ? 1f : curExp / (float)Meta.PassExpPerLv;
            string expTxt = lv >= Meta.PassMaxLv ? "已满级 10/10" : $"战令经验 {curExp}/{Meta.PassExpPerLv}";
            Bar(head, new Vector2(-62f, -2f), new Vector2(356f, 28f), expFrac, Pal.Hex("4AD874"), expTxt);

            // 右下角核心行动按钮：优先解锁进阶（或一键全领）
            if (!advOn)
            {
                var unlockBtn = Ui.Btn(head, $"解锁进阶({Meta.PassAdvNeedAds - adsLeft}/{Meta.PassAdvNeedAds})",
                    new Vector2(264f, 76f), new Vector2(276f, -56f), Pal.Green, () =>
                    {
                        Ads.Show("pass_unlock", () =>
                        {
                            Save();
                            Sfx.Play(Meta.IsPassAdvUnlocked(S) ? Snd.Jackpot : Snd.Coin, 0.85f);
                            if (layer != null) BattlePass(layer);
                            if (Meta.IsPassAdvUnlocked(S))
                                Ui.Toast("已解锁本轮 14 日进阶聚义战令！快领取全套进阶豪礼！", 240f);
                            else
                                Ui.Toast($"战令经验 +35！再看 {Meta.PassAdvAdsLeft(S)} 次即可解锁全部进阶奖励", 220f);
                        });
                    }, 24, "ic_ad");
                Dot(unlockBtn, new Vector2(118f, 26f));
            }
            else if (badge > 0)
            {
                var allBtn = Ui.Btn(head, $"一键全领 ({badge})", new Vector2(252f, 76f), new Vector2(282f, -56f), Pal.Gold, () =>
                {
                    var got = Meta.ClaimAllPass(S);
                    if (got == null || got.Count == 0) return;
                    Save();
                    Sfx.Play(Snd.Jackpot, 0.85f);
                    BattlePass(layer);
                    ShowRewards(layer, "聚义战令奖励", got);
                }, 26, null, Pal.Hex("4D2404"));
                Dot(allBtn, new Vector2(112f, 26f));
            }
            else
            {
                var stPill = Ui.Pill(head, new Vector2(236f, 52f), new Vector2(282f, -56f), Ui.PillStyle.Jade, "advOnPill");
                stPill.raycastTarget = false;
                Ui.Outlined(stPill.transform, "✓ 进阶战令生效中", 21, Pal.Hex("FFFBE0"),
                    new Vector2(0, 1), new Vector2(216f, 36f), Pal.Hex("10221A"), 1.6f).raycastTarget = false;
            }

            if (badge > 0 && !advOn)
            {
                var freeAll = Ui.Btn(head, $"先领免费 ({badge})", new Vector2(220f, 64f), new Vector2(-130f, -72f), Pal.Gold, () =>
                {
                    var got = Meta.ClaimAllPass(S);
                    if (got == null || got.Count == 0) return;
                    Save();
                    Sfx.Play(Snd.Coin, 0.85f);
                    BattlePass(layer);
                    ShowRewards(layer, "聚义战令奖励", got);
                }, 23, null, Pal.Hex("4D2404"));
                Dot(freeAll, new Vector2(96f, 20f));
            }

            // 2. 双轨列头（免费基础轨 | 等级 | 进阶豪礼轨）
            Ui.Label(p, "免费基础轨", 24, WarmTitle, new Vector2(-300f, 294f), new Vector2(220f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Label(p, "战令等级", 24, WarmSub, new Vector2(-114f, 294f), new Vector2(120f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Label(p, advOn ? "进阶豪礼轨 · 已激活" : "进阶豪礼轨 · 3次观影解锁", 24,
                advOn ? Pal.Hex("1A7A3A") : Pal.Hex("B8520E"), new Vector2(180f, 294f), new Vector2(420f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 3. 10 级双轨滚动列表（视口精确容纳 5 整行，底缘零半截裁切）
            const float rowH = 136f, rowGap = 12f, listW = 846f;
            float contentH = Meta.PassMaxLv * (rowH + rowGap) + 20f;
            var content = ScrollList(p, listW, 268f, -482f, contentH);

            for (int k = 1; k <= Meta.PassMaxLv; k++)
            {
                int rowLv = k;
                float ry = -10f - (k - 1) * (rowH + rowGap) - rowH * 0.5f;
                var row = TopChild(content, "passRow" + k, ry, new Vector2(listW, rowH));
                bool reached = lv >= rowLv;
                bool canF = Meta.CanClaimPassFree(S, rowLv);
                bool takenF = Meta.PassFreeTaken(S, rowLv);
                bool canA = Meta.CanClaimPassAdv(S, rowLv);
                bool takenA = Meta.PassAdvTaken(S, rowLv);

                string skin = (canF || canA) ? "row_claim" : (reached && takenF && (!advOn || takenA)) ? "row_done" : "row";
                Ui.Skin(row, skin, new Vector2(listW, rowH), Vector2.zero, 1f, null, "bg").raycastTarget = false;

                // 左侧：免费基础轨
                var fItems = Meta.PassFreeReward(rowLv);
                bool twoFree = fItems.Length > 1;
                float fx = twoFree ? -368f : -352f;
                float fSize = twoFree ? 78f : 84f;
                float fStep = twoFree ? 86f : 96f;
                for (int i = 0; i < fItems.Length; i++)
                {
                    var tl = ItemTile(row, fItems[i], new Vector2(fx + i * fStep, 0f), fSize, false, layer);
                    if (takenF) foreach (var img in tl.GetComponentsInChildren<Image>()) img.color = img.color.Mul(0.75f);
                }
                if (takenF) Check(row, new Vector2(-246f, 0f), 34f);
                else if (canF)
                {
                    Vector2 fbSize = twoFree ? new Vector2(72f, 64f) : new Vector2(106f, 64f);
                    Vector2 fbPos = twoFree ? new Vector2(-202f, 0f) : new Vector2(-238f, 0f);
                    var fb = Ui.Btn(row, twoFree ? "领" : "领取", fbSize, fbPos, Claim, () =>
                    {
                        var got = Meta.ClaimPassFree(S, rowLv);
                        if (got == null) return;
                        Save();
                        Sfx.Play(Snd.Coin, 0.85f);
                        BattlePass(layer);
                        ShowRewards(layer, $"战令 Lv.{rowLv} 免费奖励", new List<Item>(got));
                    }, 24);
                    Dot(fb, new Vector2(fbSize.x * 0.5f - 10f, 22f));
                }

                // 中列：等级胶囊
                var lvPill = Ui.Pill(row, new Vector2(96f, 48f), new Vector2(-114f, 0f),
                    reached ? (rowLv == Meta.PassMaxLv ? Ui.PillStyle.Gold : Ui.PillStyle.Jade) : Ui.PillStyle.Obsidian, "lv");
                lvPill.raycastTarget = false;
                Ui.Outlined(lvPill.transform, $"Lv.{rowLv}", 24, reached ? Pal.Hex("FFFBE0") : Pal.Hex("C8D6E4"),
                    new Vector2(0f, 1f), new Vector2(88f, 36f), Pal.Hex("141C28"), 1.6f).raycastTarget = false;

                // 右侧：进阶轨奖励格 + 状态按钮
                var aItems = Meta.PassAdvReward(rowLv);
                float ax0 = aItems.Length >= 3 ? -18f : 20f;
                float aStep = aItems.Length >= 3 ? 90f : 98f;
                for (int i = 0; i < aItems.Length; i++)
                {
                    var tl = ItemTile(row, aItems[i], new Vector2(ax0 + i * aStep, 0f), aItems.Length >= 3 ? 82f : 86f, false, layer);
                    if (takenA || !advOn)
                        foreach (var img in tl.GetComponentsInChildren<Image>()) img.color = img.color.Mul(takenA ? 0.72f : 0.86f);
                }

                var rightPos = new Vector2(324f, 0f);
                if (takenA)
                {
                    Ui.Icon(row, "ic_check", 38f, new Vector2(280f, 0f));
                    Ui.Label(row, "已领", 24, Pal.Hex("8A8276"), new Vector2(340f, 0f), new Vector2(80f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else if (canA)
                {
                    var ab = Ui.Btn(row, "领取", new Vector2(146f, 74f), rightPos, Claim, () =>
                    {
                        var got = Meta.ClaimPassAdv(S, rowLv);
                        if (got == null) return;
                        Save();
                        Sfx.Play(Snd.Jackpot, 0.85f);
                        BattlePass(layer);
                        ShowRewards(layer, $"战令 Lv.{rowLv} 进阶豪礼", new List<Item>(got));
                    }, 30);
                    Dot(ab, new Vector2(62f, 28f));
                }
                else if (!advOn)
                {
                    Ui.Btn(row, "待解锁", new Vector2(146f, 68f), rightPos, Pal.Slate, () =>
                        Ui.Toast($"本轮再看 {Meta.PassAdvAdsLeft(S)} 次视频即可激活进阶战令！", 210f), 24);
                }
                else
                {
                    Ui.Label(row, "未达级", 24, WarmSub, rightPos, new Vector2(130f, 40f), TextAnchor.MiddleCenter, Fonts.Heavy);
                }
            }

            // 4. 底部返回每日福利提示条（与底按钮保留充足呼吸间距）
            Ui.Label(p, "出征、通关、招募、看视频均自动涨战令经验 · 每 14 天轮换新一期", 21, WarmSub,
                new Vector2(0f, -526f), new Vector2(840f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Btn(p, "返回每日福利", new Vector2(300f, 72f), new Vector2(0f, -600f), Pal.Azure, () =>
            {
                Close(m);
                Welfare(layer);
            }, 26);
        }
    }
}
