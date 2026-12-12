using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    public static partial class MetaUi
    {
        /// <summary>
        /// v1.5.4 系统 UI 调优版「双寨联防 · 借兄破阵」：
        /// - 独立弹窗与聚义堂「双寨联防」页签共用同一套极简高定三分区排版（零文字堆叠、零按钮碰撞）
        /// - 双王牌头像底部直挂「2★武松 / 2★林冲」金标，砍掉冗余助阵文案行，中区 390px 宽绰呼吸
        /// </summary>
        public static void CoopHub(Transform layer)
        {
            int today = Profile.Today;
            Meta.RollDay(S, today);
            var m = Modal(layer, "coop", "双寨联防 · 借兄破阵", new Vector2(960f, 1460f), out var p, null, 16f);
            var body = Ui.Rect(p, "coopBody");
            body.sizeDelta = new Vector2(904f, 1220f);
            body.anchoredPosition = new Vector2(0f, -14f);
            BuildCoopBody(layer, m, body, () => CoopHub(layer));
        }

        /// <summary>供独立 CoopHub 弹窗与聚义堂「双寨联防」页签复用的极简无重叠内容体（904×1180）。</summary>
        public static void BuildCoopBody(Transform layer, RectTransform hostModal, RectTransform body, Action onRefresh)
        {
            int today = Profile.Today;
            Meta.RollDay(S, today);

            int triesLeft = Meta.CoopTriesLeft(S);
            int triesMax = Meta.CoopTriesMax + S.AdCoopTries;
            bool canAdTry = Meta.CanAddAdCoopTry(S);
            bool canDiv = Meta.CanClaimChivalryDividend(S, today);
            int borrowed = Meta.ChivalryBorrowCount(S, today);

            // 1. 顶部玄墨鎏金总览卡（中区右缘 +132，与右侧按钮左缘 +220 留足 88px 呼吸间隙，绝不撞字）
            var head = Ui.Skin(body, "gacha_dock_gold", new Vector2(894f, 168f), new Vector2(0f, 500f), 0.78f, null, "coopHead");
            head.raycastTarget = false;
            Ui.Icon(head.transform, "ic_flag", 72f, new Vector2(-384f, 4f));
            Ui.GradOutlined(head.transform, "0 秒联防 · 借双核守右翼", 30, Pal.Hex("FFFDE6"), Pal.Hex("FFD258"),
                new Vector2(-96f, 42f), new Vector2(456f, 42f), Pal.Hex("3E1E04"), 2.2f, TextAnchor.MiddleLeft);
            Ui.Label(head.transform, "免等组队 · 稳掉神兵箱与洗炼石", 21, Pal.Hex("D6EAFA"),
                new Vector2(-96f, 2f), new Vector2(456f, 30f), TextAnchor.MiddleLeft, Fonts.Bold);

            var tryPill = Ui.Pill(head.transform, new Vector2(214f, 36f), new Vector2(-216f, -44f),
                triesLeft > 0 ? Ui.PillStyle.Jade : Ui.PillStyle.Crimson, "tryPill");
            Ui.Outlined(tryPill.transform, $"今日次数 {triesLeft}/{triesMax}", 19, Color.white,
                Vector2.zero, new Vector2(194f, 28f), Pal.Ink, 1.4f);

            var clearPill = Ui.Pill(head.transform, new Vector2(204f, 36f), new Vector2(6f, -44f),
                Ui.PillStyle.Obsidian, "clearPill");
            Ui.Outlined(clearPill.transform, $"累计联防 {S.CoopClears} 场", 19, Pal.Hex("FFE694"),
                Vector2.zero, new Vector2(184f, 28f), Pal.Ink, 1.4f);

            Ui.Btn(head.transform, "摇人助战", new Vector2(200f, 76f), new Vector2(320f, 0f), Pal.Teal, () =>
            {
                string shareTitle = "高俅打上山了！借兄弟的王牌好汉顶 2 分钟，双寨联防赢神兵箱！";
                WxProfile.SharePromo("coop_call", shareTitle, Meta.ShareBragCreativeId, false, _ =>
                {
                    Ui.Toast("已发出聚义帖，挑一位兄台王牌立即开战！", 210f);
                });
            }, 26);

            // 2. 每日侠义分红暖金横卡（严格两行结构 + 右侧独立大钮，零折行碰撞）
            var divCard = Ui.Skin(body, "quest_tray", new Vector2(894f, 132f), new Vector2(0f, 336f), 1f, null, "divCard");
            divCard.raycastTarget = false;
            var divTag = Ui.Pill(divCard.transform, new Vector2(168f, 36f), new Vector2(-342f, 28f),
                canDiv ? Ui.PillStyle.Gold : Ui.PillStyle.Obsidian, "divTag");
            Ui.Outlined(divTag.transform, "每日侠义分红", 19, Color.white, Vector2.zero, new Vector2(150f, 28f), Pal.Hex("4A2406"), 1.4f);

            Ui.Label(divCard.transform, canDiv
                    ? $"昨夜有 {borrowed} 位兄台借用你守寨成功"
                    : $"今日已领（昨夜助战 {borrowed} 次）",
                23, Pal.Hex("3E2208"), new Vector2(-42f, 28f), new Vector2(416f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);

            var divRw = Meta.ChivalryDividendReward(S, today);
            Ui.Label(divCard.transform, $"分红：招募令×{divRw[0].N}  ·  元宝×{divRw[1].N}  ·  洗炼石×{divRw[2].N}",
                22, Pal.Hex("A84210"), new Vector2(-126f, -26f), new Vector2(584f, 32f), TextAnchor.MiddleLeft, Fonts.Heavy);

            var divBtn = Ui.Btn(divCard.transform, canDiv ? "领取分红" : "今日已领", new Vector2(200f, 76f), new Vector2(320f, 0f),
                canDiv ? Claim : Pal.Slate, () =>
                {
                    if (!canDiv) { Ui.Toast("今日侠义分红已领取，明日再来！", 200f); return; }
                    var got = Meta.ClaimChivalryDividend(S, today);
                    if (got == null) return;
                    Save();
                    Sfx.Play(Snd.Jackpot, 0.72f);
                    onRefresh?.Invoke();
                    ShowRewards(layer, "侠义分红", new List<Item>(got));
                }, 26, null, canDiv ? Pal.Hex("542F06") : (Color?)null);
            if (canDiv)
            {
                Ui.AttachButtonSheen(divBtn, 3.2f, 0.25f);
                Dot(divBtn, new Vector2(82f, 24f));
            }

            // 3. 列表顶栏（左标题胶囊 + 中极速跃迁大热区按钮 + 右简短掉落提示，互不拥挤）
            bool canLeap = Meta.CanWaveLeapCoop(S);
            bool leapOn = canLeap && PlayerPrefs.GetInt("wave_leap_coop", 1) != 0;
            var secTag = Ui.Pill(body, new Vector2(204f, 40f), new Vector2(-345f, 232f), Ui.PillStyle.Azure, "allySec");
            Ui.Outlined(secTag.transform, "今日在线兄台", 20, Color.white, Vector2.zero, new Vector2(184f, 30f), Pal.Ink, 1.4f);

            if (canLeap)
            {
                Ui.Btn(body, leapOn ? "跃迁3波·开" : "跃迁3波·关", new Vector2(210f, 56f), new Vector2(-116f, 232f),
                    leapOn ? Pal.Hex("1D9E6E") : Pal.Slate, () =>
                    {
                        PlayerPrefs.SetInt("wave_leap_coop", leapOn ? 0 : 1);
                        PlayerPrefs.Save();
                        Sfx.Play(Snd.Tap, 0.72f);
                        Ui.Toast(leapOn ? "已关闭极速跃迁：第 1 波起打" : "已开启极速跃迁：直冲第 3 波开打！", 200f);
                        onRefresh?.Invoke();
                    }, 21);
                Ui.Label(body, "稳掉：神兵箱·洗炼石·寻宝锤", 20, Pal.Hex("6B4D28"),
                    new Vector2(226f, 232f), new Vector2(410f, 32f), TextAnchor.MiddleRight, Fonts.Heavy);
            }
            else
            {
                Ui.Label(body, "通关稳掉：神兵箱×1 · 洗炼石×2 · 寻宝锤×1", 21, Pal.Hex("6B4D28"),
                    new Vector2(138f, 232f), new Vector2(600f, 32f), TextAnchor.MiddleRight, Fonts.Heavy);
            }

            // 4. 兄台助阵名录（极简 3 分区卡片：左双王牌带名徽 | 中 2 行宽敞信息 | 右借兄出战大钮）
            var allies = Meta.CoopAllies(S, today);
            const float rowH = 152f, rowGap = 12f;
            float viewH = 744f;
            var listFrame = Ui.Rect(body, "coopScroll");
            listFrame.sizeDelta = new Vector2(898f, viewH);
            listFrame.anchoredPosition = new Vector2(0f, -172f);
            listFrame.gameObject.AddComponent<RectMask2D>();
            Ui.Fill(listFrame, new Color(0f, 0f, 0f, 0.001f), true, "dragHit");

            var content = Ui.Rect(listFrame, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(894f, Mathf.Max(viewH + 2f, allies.Count * (rowH + rowGap) + 16f));
            content.anchoredPosition = Vector2.zero;

            var sr = listFrame.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = listFrame;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 36f;

            for (int i = 0; i < allies.Count; i++)
            {
                var ally = allies[i];
                var row = Ui.Skin(content, "modal_well", new Vector2(886f, rowH), Vector2.zero, 1f, null, "ally_" + i);
                var rrt = row.rectTransform;
                rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.anchoredPosition = new Vector2(0f, -(8f + i * (rowH + rowGap)));
                row.raycastTarget = false;

                // 左区：双王牌带名徽（直接看清哪两位 2★ 助阵，彻底省去重叠文字行！）
                DrawCoopAceAvatar(row.transform, ally.Ace1, new Vector2(-374f, 0f));
                DrawCoopAceAvatar(row.transform, ally.Ace2, new Vector2(-260f, 0f));

                // 中区（x=-194..+196，390px 充裕留白）：仅保留「名号」+「战力与流派」清爽两行
                Ui.Label(row.transform, ally.Name, 28, Pal.Hex("2D1808"),
                    new Vector2(2f, 30f), new Vector2(384f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy);

                Ui.Icon(row.transform, "ic_sword", 26f, new Vector2(-176f, -24f));
                Ui.Label(row.transform, $"战力 {Ui.Num(ally.Power)}", 22, Pal.Hex("1A6638"),
                    new Vector2(-72f, -24f), new Vector2(174f, 32f), TextAnchor.MiddleLeft, Fonts.Heavy);

                var tagPill = Ui.Pill(row.transform, new Vector2(182f, 34f), new Vector2(104f, -24f), Ui.PillStyle.Azure, "tPill");
                int dotIdx = ally.Title.IndexOf('·');
                string shortTitle = (dotIdx > 0 ? ally.Title.Substring(0, dotIdx) : ally.Title).Trim();
                if (shortTitle.Length > 7) shortTitle = shortTitle.Substring(0, 7);
                Ui.Outlined(tagPill.transform, shortTitle, 18, Color.white, Vector2.zero, new Vector2(166f, 28f), Pal.Ink, 1.4f);

                // 右区：借兄出战大按钮
                var capAlly = ally;
                string ctaLabel = triesLeft > 0 ? "借兄出战" : canAdTry ? "加次出战" : "今日已满";
                Color ctaCol = triesLeft > 0 ? Pal.Gold : canAdTry ? Pal.Green : Pal.Slate;
                var cta = Ui.Btn(row.transform, ctaLabel, new Vector2(196f, 78f), new Vector2(320f, 0f), ctaCol, () =>
                {
                    if (Meta.CoopTriesLeft(S) > 0)
                    {
                        if (hostModal) Close(hostModal);
                        Game.I.StartCoop(capAlly, leapOn);
                        return;
                    }
                    if (Meta.CanAddAdCoopTry(S))
                    {
                        Ads.Show("coop_extra_try", () =>
                        {
                            if (Meta.AddAdCoopTry(S))
                            {
                                Save();
                                if (hostModal) Close(hostModal);
                                Game.I.StartCoop(capAlly, leapOn);
                            }
                        });
                        return;
                    }
                    Ui.Toast("今日双寨联防次数已用完，明日零点重置！", 200f);
                }, 26, triesLeft <= 0 && canAdTry ? "ic_ad" : null, triesLeft > 0 ? Pal.Hex("4D2404") : (Color?)null);
                if (i == 0 && triesLeft > 0) Ui.AttachButtonSheen(cta, 3.6f, 0.3f);
            }

            // 5. 底部精简一句话提示
            Ui.Label(body, "助阵好汉可与同名同星直接合成 4★ 觉醒", 22, Pal.Hex("6B4D28"),
                new Vector2(0f, -568f), new Vector2(820f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        static void DrawCoopAceAvatar(Transform parent, HeroId h, Vector2 pos)
        {
            var d = Defs.Hero(h);
            var cell = Ui.Rect(parent, "ace_" + h);
            cell.anchoredPosition = pos;
            cell.sizeDelta = new Vector2(106f, 124f);
            EqCard(cell, HeroTier(d.Rarity), new Vector2(104f, 118f), Vector2.zero).raycastTarget = false;
            Ui.Icon(cell, d.Art, 82f, new Vector2(0f, 8f));
            var starTag = Ui.Pill(cell, new Vector2(46f, 24f), new Vector2(-24f, 44f), Ui.PillStyle.Gold, "star");
            Ui.Outlined(starTag.transform, "2★", 15, Pal.Hex("FFFBE0"), Vector2.zero, new Vector2(40f, 22f), Pal.Hex("542B04"), 1.3f);
            var namePill = Ui.Pill(cell, new Vector2(98f, 28f), new Vector2(0f, -44f), Ui.PillStyle.Obsidian, "nm");
            Ui.Outlined(namePill.transform, d.Name, 17, Pal.Hex("FFF8DC"), Vector2.zero, new Vector2(90f, 24f), Pal.Ink, 1.4f);
        }
    }
}
