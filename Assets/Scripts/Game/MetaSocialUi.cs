using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// v1.5.2 Sprint E2 旗舰级宋韵轻社交中枢「聚义堂」（独立 QA 全面加固版）：
    /// - Tab 0：聚义借将 & 义气分红（服务端真值领分红 + 换将 + 4★ 神将破关）
    /// - Tab 1：三人聚义小队周宝箱（LS-XXXX 建队/输码/速配/退队 + 真实微信剪贴板复制 + 3 席位与进度条 1:1 对齐）
    /// - Tab 2：同袍互赞 & 荣耀战报（每日 5 次同袍互赞 + 合规自愿战报分享，零诱导分享话术、零强制分享墙）
    /// </summary>
    public static class MetaSocialUi
    {
        static int _tab;
        static Transform _layer;
        static RectTransform _modal;
        static Action _onClose;
        static int _likedDay = -1;
        static readonly HashSet<string> _likedTodaySession = new HashSet<string>();

        static SaveData S => Profile.S;

        static bool Alive(Transform layer) => layer != null && MetaUi.IsOpen(layer, "social_hall");

        public static void Open(Transform layer, int tab = -1, Action onClose = null)
        {
            if (layer == null) return;
            if (tab >= 0 && tab <= 3) _tab = tab;
            _layer = layer;
            _onClose = onClose;

            int localDay = Profile.Today;
            if (_likedDay != localDay)
            {
                _likedDay = localDay;
                _likedTodaySession.Clear();
            }
            // P0-2 修复：统一沿用 Profile.Today 做日切、Profile.TodayCst 做周切，绝不跨时区来回清零
            Meta.RollDay(S, localDay);
            Meta.EnsureSquadWeek(S, Profile.TodayCst);
            SocialService.PublishShowcaseIfReady(false);

            BuildModal(layer);

            if (!Profile.Volatile && !Application.isBatchMode)
            {
                if (_tab == 0)
                {
                    SocialService.RefreshAssistPool(() =>
                    {
                        if (Alive(_layer) && _tab == 0) BuildModal(_layer);
                    });
                }
                else if (_tab == 2)
                {
                    SocialService.RefreshSquadState(() =>
                    {
                        if (Alive(_layer) && _tab == 2) BuildModal(_layer);
                    });
                }
            }
        }

        static void BuildModal(Transform layer)
        {
            if (layer == null) return;
            int cstDay = Profile.TodayCst;
            Meta.EnsureSquadWeek(S, cstDay);
            _modal = MetaUi.Modal(layer, "social_hall", "聚义堂 · 义气江湖", new Vector2(960f, 1480f), out var p, null, 16f);

            BuildTabBar(layer, p, cstDay);

            var body = Ui.Rect(p, "socialBody");
            body.sizeDelta = new Vector2(904f, 1180f);
            body.anchoredPosition = new Vector2(0f, -44f);

            if (_tab == 0) BuildAssistTab(layer, body, cstDay);
            else if (_tab == 1) MetaUi.BuildCoopBody(layer, _modal, body, () => { if (Alive(layer)) BuildModal(layer); });
            else if (_tab == 2) BuildSquadTab(layer, body, cstDay);
            else BuildPeerTab(layer, body, cstDay);
        }

        static void BuildTabBar(Transform layer, RectTransform p, int cstDay)
        {
            string[] titles = { "借将分红", "双寨联防", "聚义小队", "同袍战报" };
            bool[] dots =
            {
                Meta.DividendClaimableNow(S) > 0,
                Meta.CoopBadge(S, Profile.Today),
                Meta.ClaimableSquadChestCount(S, cstDay) > 0 || (!Meta.HasSquad(S) && S.Cleared >= 3),
                Meta.PeerLikesLeft(S) > 0,
            };

            const float tabW = 214f, tabH = 68f, gap = 12f, barY = 594f;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                bool active = _tab == i;
                float x = (i - 1.5f) * (tabW + gap);
                var holder = Ui.Rect(p, "tab_" + i);
                holder.sizeDelta = new Vector2(tabW, tabH);
                holder.anchoredPosition = new Vector2(x, barY);

                var face = Ui.Pill(holder, new Vector2(tabW, tabH), Vector2.zero,
                    active ? Ui.PillStyle.Gold : Ui.PillStyle.Obsidian, "face");
                Ui.Outlined(holder, titles[i], active ? 27 : 25,
                    active ? Pal.Hex("FFFDF0") : Pal.Hex("CFE0F2"),
                    new Vector2(0f, 1f), new Vector2(tabW - 18f, 42f),
                    active ? Pal.Hex("4D2404") : Pal.Ink, active ? 2.1f : 1.5f);
                if (dots[i]) MetaUi.Dot(holder, new Vector2(tabW * 0.5f - 14f, tabH * 0.5f - 10f));

                Ui.Tap(face, () =>
                {
                    if (_tab == idx) return;
                    if (idx == 1 && !Meta.CoopUnlocked(S))
                    {
                        Ui.Toast($"通关第 {Meta.CoopUnlock} 关后开放双寨联防", 200f);
                        return;
                    }
                    _tab = idx;
                    Sfx.Play(Snd.Tab, 0.75f);
                    Open(layer, _tab, _onClose);
                }, holder);
            }
        }

        // ---------------- Tab 0: 聚义借将 & 义气分红 ----------------

        static void BuildAssistTab(Transform layer, RectTransform body, int cstDay)
        {
            var showcase = Meta.GetShowcaseHero(S);
            var shDef = Defs.Hero(showcase);
            int shLv = Math.Max(1, S.HeroLv != null && (int)showcase < S.HeroLv.Length ? S.HeroLv[(int)showcase] : 1);
            int claimable = Meta.DividendClaimableNow(S);
            int freeLeft = Meta.AssistFreeLeft(S);
            int adLeft = Meta.AssistAdLeft(S);

            // 1. 顶部豪华卡：我的助战王牌 + 义气分红箱
            var topCard = Ui.Skin(body, "gacha_dock_gold", new Vector2(894f, 198f), new Vector2(0f, 486f), 0.78f, null, "showcaseCard");
            topCard.raycastTarget = false;

            var shBox = Ui.Rect(topCard.transform, "showcaseSlot");
            shBox.sizeDelta = new Vector2(138f, 164f);
            shBox.anchoredPosition = new Vector2(-356f, 0f);
            var shFrame = MetaUi.EqCard(shBox, MetaUi.HeroTier(shDef.Rarity), new Vector2(132f, 152f), new Vector2(0f, 4f));
            Ui.Icon(shBox, shDef.Art, 108f, new Vector2(0f, 16f));
            var swapTag = Ui.Pill(shBox, new Vector2(114f, 32f), new Vector2(0f, -58f), Ui.PillStyle.Azure, "swapTag");
            Ui.Outlined(swapTag.transform, $"Lv.{shLv} 换将", 18, Color.white, Vector2.zero, new Vector2(104f, 26f), Pal.Ink, 1.4f);
            Ui.Tap(shFrame, () => OpenShowcasePicker(layer), shBox);

            Ui.GradOutlined(topCard.transform, $"助战王牌 · {shDef.Name}", 32, Pal.Hex("FFFDE6"), Pal.Hex("FFD258"),
                new Vector2(-44f, 56f), new Vector2(468f, 44f), Pal.Hex("3E1E04"), 2.4f, TextAnchor.MiddleLeft);
            Ui.Label(topCard.transform, $"好友借你破关，每次 +{Meta.DividendPerHelp} 元宝（日限 {Meta.DividendDailyCap}）",
                20, Pal.Hex("D6EAFA"), new Vector2(-44f, 12f), new Vector2(468f, 32f), TextAnchor.MiddleLeft, Fonts.Bold);

            var statA = Ui.Pill(topCard.transform, new Vector2(216f, 38f), new Vector2(-166f, -44f), Ui.PillStyle.Obsidian, "helpPill");
            Ui.Outlined(statA.transform, $"累计助战 {S.DividendTotalHelped} 次", 20, Pal.Hex("FFE694"),
                Vector2.zero, new Vector2(198f, 30f), Pal.Ink, 1.5f);

            var statB = Ui.Pill(topCard.transform, new Vector2(226f, 38f), new Vector2(68f, -44f),
                claimable > 0 ? Ui.PillStyle.Gold : Ui.PillStyle.Obsidian, "divPill");
            Ui.Outlined(statB.transform, claimable > 0 ? $"待领分红 +{claimable}" : $"今日已领 {S.DividendClaimedToday}/{Meta.DividendDailyCap}",
                20, claimable > 0 ? Pal.Hex("FFFBE0") : Pal.Hex("B8D2EC"),
                Vector2.zero, new Vector2(208f, 30f), Pal.Ink, 1.5f);

            var claimBtn = Ui.Btn(topCard.transform, claimable > 0 ? $"领分红+{claimable}" : "暂无分红",
                new Vector2(216f, 68f), new Vector2(318f, 38f),
                claimable > 0 ? Pal.Gold : Pal.Slate, () =>
                {
                    if (claimable <= 0)
                    {
                        Ui.Toast("把助战名帖发给好友，好友借将破关即可获赠元宝分红！", 220f);
                        return;
                    }
                    SocialService.ClaimDividendCloud((rw, errMsg) =>
                    {
                        if (!Alive(layer)) return;
                        if (rw == null)
                        {
                            Ui.Toast(string.IsNullOrEmpty(errMsg) ? "今日分红已达上限或已领完" : errMsg, 200f);
                            BuildModal(layer);
                            return;
                        }
                        Sfx.Play(Snd.Jackpot, 0.72f);
                        BuildModal(layer);
                        MetaUi.ShowRewards(layer, "义气分红入库", rw.Items);
                        _onClose?.Invoke();
                    });
                }, 24, null, claimable > 0 ? Pal.Hex("4D2404") : (Color?)null);
            if (claimable > 0)
            {
                Ui.AttachButtonSheen(claimBtn, 3.2f, 0.25f);
                MetaUi.Dot(claimBtn, new Vector2(96f, 26f));
            }

            Ui.Btn(topCard.transform, "邀友借将", new Vector2(216f, 64f), new Vector2(318f, -40f), Pal.Teal, () =>
            {
                string q = Meta.BuildAssistShareQuery(Backend.UserId, showcase, shLv, RankService.MyName);
                string title = $"卡关别慌！免费借走我的 Lv.{shLv} 4★{shDef.Name}，开局0秒助你破阵！";
                WxProfile.ShareSocialCard("social_assist", title, q, Meta.ShareAssistCreativeId, false, _ =>
                {
                    Ui.Toast($"助战名帖已准备就绪，好友点开即可借用你的 {shDef.Name}！", 210f);
                });
            }, 24);

            // 2. 当前借将状态条
            bool hasPending = Meta.HasPendingAssist(S);
            var barBg = Ui.Skin(body, hasPending ? "quest_tray" : "modal_well", new Vector2(894f, 80f), new Vector2(0f, 336f), 1f, null, "assistStatus");
            barBg.raycastTarget = false;
            if (hasPending)
            {
                var ph = Defs.Hero(Meta.PendingAssistHero(S));
                Ui.Icon(barBg.transform, ph.Art, 64f, new Vector2(-396f, 2f));
                Ui.Label(barBg.transform, $"已请出 <color=#C8481C>{Meta.PendingAssistSummary(S)}</color> · 下场主线 0 秒登场！",
                    24, Pal.Hex("3E2208"), new Vector2(-58f, 0f), new Vector2(564f, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
                var goBtn = Ui.Btn(barBg.transform, "立即出征", new Vector2(188f, 62f), new Vector2(332f, 0f), Pal.Gold, () =>
                {
                    MetaUi.Close(_modal);
                    Game.I.StartLevel(S.Selected);
                }, 26, null, Pal.Hex("4D2404"));
                Ui.AttachButtonSheen(goBtn, 3.0f, 0.2f);
            }
            else
            {
                Ui.Icon(barBg.transform, "ic_flag", 54f, new Vector2(-404f, 0f));
                Ui.Label(barBg.transform, $"主线卡关借 4★ 神将 · 免费 {freeLeft}/{Meta.AssistFreeDaily} · 广告增借 {adLeft}/{Meta.AssistAdDaily}",
                    23, Pal.Hex("3E2208"), new Vector2(-30f, 0f), new Vector2(676f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy);
                var qPill = Ui.Pill(barBg.transform, new Vector2(138f, 40f), new Vector2(362f, 0f),
                    freeLeft + adLeft > 0 ? Ui.PillStyle.Jade : Ui.PillStyle.Crimson, "qPill");
                Ui.Outlined(qPill.transform, $"余 {freeLeft + adLeft} 次", 21, Color.white, Vector2.zero, new Vector2(120f, 30f), Pal.Ink, 1.5f);
            }

            // 3. 助战名录滚动列表（P2-2 优化：扩展视口至 944px，消除底部留白）
            var listFrame = Ui.Rect(body, "assistScroll");
            listFrame.sizeDelta = new Vector2(898f, 944f);
            listFrame.anchoredPosition = new Vector2(0f, -184f);
            listFrame.gameObject.AddComponent<RectMask2D>();
            Ui.Fill(listFrame, new Color(0f, 0f, 0f, 0.001f), true, "dragHit");

            var content = Ui.Rect(listFrame, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);

            var sr = listFrame.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = listFrame;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 36f;

            var pool = SocialService.GetMergedAssistPool();
            const float rowH = 142f, rowGap = 12f;
            float totalH = Mathf.Max(946f, pool.Count * (rowH + rowGap) + 16f);
            content.sizeDelta = new Vector2(894f, totalH);
            content.anchoredPosition = Vector2.zero;

            for (int i = 0; i < pool.Count; i++)
            {
                var cand = pool[i];
                var hd = Defs.Hero(cand.Hero);
                bool isQueued = hasPending && S.AssistFriendUid == cand.Uid && S.AssistFriendHero == (int)cand.Hero + 1;

                var row = Ui.Skin(content, "modal_well", new Vector2(886f, rowH), Vector2.zero, 1f, null, "assistRow_" + i);
                var rrt = row.rectTransform;
                rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.anchoredPosition = new Vector2(0f, -(8f + i * (rowH + rowGap)));
                row.raycastTarget = false;

                var avBox = Ui.Rect(row.transform, "av");
                avBox.sizeDelta = new Vector2(114f, 122f);
                avBox.anchoredPosition = new Vector2(-366f, 0f);
                MetaUi.EqCard(avBox, MetaUi.HeroTier(hd.Rarity), new Vector2(108f, 116f), Vector2.zero).raycastTarget = false;
                Ui.Icon(avBox, hd.Art, 92f, new Vector2(0f, 8f));
                var starPill = Ui.Pill(avBox, new Vector2(86f, 28f), new Vector2(0f, -44f),
                    cand.Star >= 4 ? Ui.PillStyle.Gold : Ui.PillStyle.Azure, "starPill");
                Ui.Outlined(starPill.transform, $"{cand.Star}★神将", 17, Color.white, Vector2.zero, new Vector2(78f, 24f), Pal.Ink, 1.4f);

                string displayTitle = cand.Name.Contains(hd.Name) ? cand.Name : $"{cand.Name} · {hd.Name}";
                Ui.Label(row.transform, displayTitle, 27, Pal.Hex("2D1808"),
                    new Vector2(-118f, 38f), new Vector2(360f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy);

                var tagStyle = cand.Tag == "微信好友" ? Ui.PillStyle.Crimson
                    : cand.Tag == "全服榜首" ? Ui.PillStyle.Gold : Ui.PillStyle.Azure;
                var tagPill = Ui.Pill(row.transform, new Vector2(126f, 34f), new Vector2(124f, 38f), tagStyle, "tagPill");
                Ui.Outlined(tagPill.transform, cand.Tag, 18, Color.white, Vector2.zero, new Vector2(116f, 28f), Pal.Ink, 1.4f);

                Ui.Label(row.transform, $"Lv.{cand.Lv}  ·  战力 {Ui.Num(cand.Power)}  ·  {hd.Role}",
                    22, Pal.Hex("1A6638"), new Vector2(-56f, 0f), new Vector2(484f, 30f), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(row.transform, cand.IsRealPlayer
                        ? "借用赠对方 +30 元宝 · 主线 0 秒登场"
                        : "开局满星光环 · 0 秒助战直破首领",
                    20, Pal.Hex("6B4D28"), new Vector2(-56f, -34f), new Vector2(484f, 28f), TextAnchor.MiddleLeft, Fonts.Bold);

                bool needAd = !hasPending && freeLeft <= 0 && adLeft > 0;
                bool exhausted = !hasPending && freeLeft <= 0 && adLeft <= 0;
                string btnLbl = isQueued ? "已预约助战"
                    : hasPending ? "换借此将"
                    : freeLeft > 0 ? "免费借将"
                    : adLeft > 0 ? "广告借将" : "明日再来";
                Color btnCol = isQueued ? Pal.Green
                    : exhausted ? Pal.Slate
                    : needAd ? Pal.Teal : Pal.Gold;
                Color? txtCol = (btnCol == Pal.Gold) ? Pal.Hex("4D2404") : (Color?)null;

                var captured = cand;
                var actBtn = Ui.Btn(row.transform, btnLbl, new Vector2(198f, 76f), new Vector2(322f, 0f), btnCol, () =>
                {
                    if (isQueued)
                    {
                        MetaUi.Close(_modal);
                        Game.I.StartLevel(S.Selected);
                        return;
                    }
                    if (exhausted)
                    {
                        Ui.Toast("今日 5 次聚义借将已用完，明日零点刷新！", 210f);
                        return;
                    }
                    Action doBorrow = () =>
                    {
                        if (!Meta.QueueMainlineAssist(S, captured, needAd, Profile.TodayCst))
                        {
                            Ui.Toast("今日借将次数已用完", 200f);
                            return;
                        }
                        Profile.Save();
                        SocialService.NotifyBorrowCloud(captured);
                        SocialService.SyncSquadProgress(false);
                        Sfx.Play(Snd.Jackpot, 0.72f);
                        Ui.Toast($"已请出 {captured.Name} 的 {captured.Star}★{Defs.Hero(captured.Hero).Name}，下场主线 0 秒助战！", 230f);
                        if (Alive(layer)) BuildModal(layer);
                        _onClose?.Invoke();
                    };
                    if (needAd) Ads.Show("social_assist_borrow", doBorrow);
                    else doBorrow();
                }, 25, needAd ? "ic_ad" : null, txtCol);
                if (!isQueued && !exhausted && i == 0) Ui.AttachButtonSheen(actBtn, 3.6f, 0.35f);
            }
        }

        static void OpenShowcasePicker(Transform layer)
        {
            var owned = new List<HeroId>();
            for (int i = 0; i < Defs.HeroCount; i++)
                if (S.HeroLv != null && i < S.HeroLv.Length && S.HeroLv[i] > 0) owned.Add((HeroId)i);
            if (owned.Count <= 1) { Ui.Toast("招募更多好汉即可自由更换助战王牌！", 200f); return; }

            owned.Sort((a, b) =>
            {
                int rc = Defs.Hero(b).Rarity.CompareTo(Defs.Hero(a).Rarity);
                if (rc != 0) return rc;
                return S.HeroLv[(int)b].CompareTo(S.HeroLv[(int)a]);
            });
            var cur = Meta.GetShowcaseHero(S);
            int idx = owned.IndexOf(cur);
            var next = owned[(idx + 1) % owned.Count];
            Meta.SetShowcaseHero(S, next);
            Profile.Save();
            SocialService.PublishShowcaseIfReady(true);
            Sfx.Play(Snd.Swap, 0.8f);
            Ui.Toast($"已将助战王牌更换为：{Defs.Hero(next).Name}！", 210f);
            if (Alive(layer)) BuildModal(layer);
        }

        // ---------------- Tab 1: 三人聚义小队周宝箱 ----------------

        static void BuildSquadTab(Transform layer, RectTransform body, int cstDay)
        {
            bool inSquad = Meta.HasSquad(S);
            int teamValor = Meta.EffectiveSquadValor(S, cstDay);
            string code = inSquad ? S.SquadCode : "未结义";

            // 1. 顶部小队横幅（去重多余复制钮，保留纯展示小队码徽章，丝毫不挤底边金纹）
            var hdr = Ui.Skin(body, "gacha_dock_gold", new Vector2(894f, 162f), new Vector2(0f, 504f), 0.78f, null, "squadHdr");
            hdr.raycastTarget = false;

            Ui.GradOutlined(hdr.transform, inSquad ? $"三人聚义小队 · {code}" : "三人聚义小队 · 结义领周宝箱",
                31, Pal.Hex("FFFDE6"), Pal.Hex("FFD258"), new Vector2(-124f, 38f), new Vector2(580f, 42f), Pal.Hex("3E1E04"), 2.4f, TextAnchor.MiddleLeft);
            Ui.Label(hdr.transform, inSquad
                    ? $"本周全队义气：{teamValor} / 1200  ·  每周一零点重置"
                    : "3 人轻小队零负担 · 共闯主线白拿 4 档周豪礼",
                21, Pal.Hex("D6EAFA"), new Vector2(-124f, -2f), new Vector2(580f, 30f), TextAnchor.MiddleLeft, Fonts.Bold);

            var statusPill = Ui.Pill(hdr.transform, new Vector2(308f, 38f), new Vector2(-260f, -44f),
                inSquad ? Ui.PillStyle.Jade : Ui.PillStyle.Obsidian, "squadCodePill");
            Ui.Outlined(statusPill.transform, inSquad ? $"小队口令 {code}" : "建队 · 速配 · 输码",
                19, Color.white, Vector2.zero, new Vector2(288f, 30f), Pal.Ink, 1.4f);

            if (inSquad)
            {
                var invBtn = Ui.Btn(hdr.transform, "邀友入队", new Vector2(216f, 84f), new Vector2(316f, 0f), Pal.Gold, () =>
                {
                    string q = Meta.BuildSquadShareQuery(Backend.UserId, code, RankService.MyName);
                    string title = $"梁山聚义小队（口令 {code}）三缺一！本周一起共冲 4 档周宝箱！";
                    WxProfile.ShareSocialCard("social_squad", title, q, Meta.ShareSquadCreativeId, false, _ =>
                    {
                        Ui.Toast($"小队邀请帖已就绪（口令 {code}），邀兄弟一起冲宝箱！", 210f);
                    });
                }, 26, null, Pal.Hex("4D2404"));
                Ui.AttachButtonSheen(invBtn, 3.2f, 0.25f);
            }
            else
            {
                var createBtn = Ui.Btn(hdr.transform, "一键建队", new Vector2(216f, 84f), new Vector2(316f, 0f), Pal.Gold, () =>
                {
                    SocialService.CreateSquad((ok, msg) =>
                    {
                        Sfx.Play(ok ? Snd.Jackpot : Snd.Deny, 0.7f);
                        Ui.Toast(msg, 220f);
                        if (Alive(layer)) BuildModal(layer);
                        _onClose?.Invoke();
                    });
                }, 26, null, Pal.Hex("4D2404"));
                Ui.AttachButtonSheen(createBtn, 3.0f, 0.2f);
            }

            // 2. 三席位聚义英雄台（3 席位义气之和严格等于全队义气进度条）
            var members = SocialService.BuildSquadDisplayMembers();
            const float seatW = 282f, seatH = 314f, seatGap = 20f, seatY = 250f;
            for (int i = 0; i < 3; i++)
            {
                var m = members[i];
                var hd = Defs.Hero(m.Hero);
                float sx = (i - 1) * (seatW + seatGap);
                var seat = Ui.Skin(body, "modal_well", new Vector2(seatW, seatH), new Vector2(sx, seatY), 1f, null, "seat_" + i);
                seat.raycastTarget = false;

                string roleTxt = m.IsMe ? "我 · 义军队长" : m.IsNpc ? "义兄助跑 · 待邀" : "梁山同袍";
                var rStyle = m.IsMe ? Ui.PillStyle.Gold : m.IsNpc ? Ui.PillStyle.Obsidian : Ui.PillStyle.Jade;
                var rPill = Ui.Pill(seat.transform, new Vector2(214f, 34f), new Vector2(0f, 128f), rStyle, "rolePill");
                Ui.Outlined(rPill.transform, roleTxt, 18, Color.white, Vector2.zero, new Vector2(198f, 28f), Pal.Ink, 1.4f);

                MetaUi.EqCard(seat.transform, MetaUi.HeroTier(hd.Rarity), new Vector2(118f, 126f), new Vector2(0f, 44f)).raycastTarget = false;
                Ui.Icon(seat.transform, hd.Art, 96f, new Vector2(0f, 50f));

                Ui.Label(seat.transform, m.Name, 22, Pal.Hex("2D1808"), new Vector2(0f, -38f), new Vector2(258f, 30f), TextAnchor.MiddleCenter, Fonts.Heavy);
                Ui.Label(seat.transform, $"本周义气 +{m.Valor}", 21, Pal.Hex("1A6638"), new Vector2(0f, -68f), new Vector2(258f, 28f), TextAnchor.MiddleCenter, Fonts.Heavy);

                if (m.IsNpc)
                {
                    Ui.Btn(seat.transform, inSquad ? "邀好友顶替" : "一键速配", new Vector2(198f, 56f), new Vector2(0f, -118f), Pal.Teal, () =>
                    {
                        if (!inSquad)
                        {
                            SocialService.JoinSquad("", true, (ok, msg) =>
                            {
                                Ui.Toast(msg, 210f);
                                if (Alive(layer)) BuildModal(layer);
                                _onClose?.Invoke();
                            });
                        }
                        else
                        {
                            string q = Meta.BuildSquadShareQuery(Backend.UserId, S.SquadCode, RankService.MyName);
                            string title = $"梁山小队 {S.SquadCode} 虚位以待！进来同冲每周 1200 义气大宝箱！";
                            WxProfile.ShareSocialCard("social_squad", title, q, Meta.ShareSquadCreativeId, false, _ =>
                            {
                                Ui.Toast("已生成小队招贤帖，好友入队即刻叠加真实周义气！", 210f);
                            });
                        }
                    }, 21);
                }
            }

            // 3. 四档周宝箱进度轨道（150 / 400 / 800 / 1200）
            var chestPanel = Ui.Skin(body, "quest_tray", new Vector2(894f, 404f), new Vector2(0f, -124f), 1f, null, "squadChests");
            chestPanel.raycastTarget = false;

            Ui.Label(chestPanel.transform, "本周聚义里程碑宝箱（独狼有义兄助跑 · 真人 3 排直通满档）",
                23, Pal.Hex("4D2404"), new Vector2(0f, 168f), new Vector2(840f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
            MetaUi.Bar(chestPanel.transform, new Vector2(0f, 124f), new Vector2(820f, 34f),
                Mathf.Clamp01(teamValor / 1200f), Pal.Gold, $"全队义气 {teamValor} / 1200");

            const float cw = 204f, ch = 252f, cGap = 12f;
            for (int t = 0; t < Meta.SquadChests.Length; t++)
            {
                int tier = t;
                var def = Meta.SquadChests[t];
                bool claimed = Meta.IsSquadChestClaimed(S, cstDay, t);
                bool canClaim = Meta.CanClaimSquadChest(S, cstDay, t);
                float cx = (t - 1.5f) * (cw + cGap);

                var card = Ui.Skin(chestPanel.transform, "modal_well", new Vector2(cw, ch), new Vector2(cx, -44f), 1f, null, "chest_" + t);
                card.raycastTarget = false;

                var needPill = Ui.Pill(card.transform, new Vector2(126f, 30f), new Vector2(0f, 102f),
                    canClaim ? Ui.PillStyle.Gold : claimed ? Ui.PillStyle.Jade : Ui.PillStyle.Obsidian, "need");
                Ui.Outlined(needPill.transform, $"{def.NeedValor} 义气", 18, Color.white, Vector2.zero, new Vector2(114f, 24f), Pal.Ink, 1.4f);

                Ui.Icon(card.transform, "ic_chest_gold", 64f, new Vector2(0f, 48f));
                if (canClaim) MetaUi.Dot(card.transform, new Vector2(44f, 70f));

                Ui.Label(card.transform, def.Title, 22, Pal.Hex("2D1808"), new Vector2(0f, -2f), new Vector2(188f, 28f), TextAnchor.MiddleCenter, Fonts.Heavy);

                string rwDesc = FormatCompactReward(def.Rewards);
                Ui.Label(card.transform, rwDesc, 19, Pal.Hex("A84210"), new Vector2(0f, -34f), new Vector2(188f, 26f), TextAnchor.MiddleCenter, Fonts.Heavy);

                string bTxt = claimed ? "已领取" : canClaim ? "领取" : !inSquad ? "先建队" : "冲刺中";
                Color bCol = claimed ? Pal.Slate : canClaim ? Pal.Gold : Pal.Hex("3B5A76");
                Ui.Btn(card.transform, bTxt, new Vector2(168f, 56f), new Vector2(0f, -88f), bCol, () =>
                {
                    if (!inSquad)
                    {
                        Ui.Toast("点击上方「一键建队」或「一键速配」即可解锁周宝箱！", 210f);
                        return;
                    }
                    if (!canClaim)
                    {
                        Ui.Toast(claimed ? "本周该档宝箱已领取！" : $"全队义气达到 {def.NeedValor} 即可开启！", 200f);
                        return;
                    }
                    var rw = Meta.ClaimSquadChest(S, cstDay, tier);
                    if (rw == null) return;
                    Profile.Save();
                    Sfx.Play(Snd.Jackpot, 0.75f);
                    BuildModal(layer);
                    MetaUi.ShowRewards(layer, $"聚义宝箱 · {def.Title}", rw.Items);
                    _onClose?.Invoke();
                }, 22, null, canClaim ? Pal.Hex("4D2404") : (Color?)null);
            }

            // 4. 义气获取指引 + 底部行动栏（已入队提供 联防 / 真微信复制口令 / 退出小队 三联钮，绝不锁死）
            var tipBox = Ui.Skin(body, "modal_well", new Vector2(894f, 74f), new Vector2(0f, -384f), 1f, null, "valorTip");
            tipBox.raycastTarget = false;
            Ui.Label(tipBox.transform, "主线胜 +30 · 联防 +45 · 无尽 +25 · 借将 +20",
                22, Pal.Hex("4D2404"), Vector2.zero, new Vector2(840f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);

            if (inSquad)
            {
                var coopBtn = Ui.Btn(body, "双寨联防 (+45)", new Vector2(338f, 88f), new Vector2(-278f, -492f), Pal.Gold, () =>
                {
                    if (!Meta.CoopUnlocked(S)) { Ui.Toast($"通关第 {Meta.CoopUnlock} 关后开放双寨联防", 200f); return; }
                    _tab = 1;
                    Sfx.Play(Snd.Tab, 0.75f);
                    Open(layer, 1, _onClose);
                }, 26, "ic_flag", Pal.Hex("4D2404"));
                Ui.AttachButtonSheen(coopBtn, 3.6f, 0.3f);

                Ui.Btn(body, "复制小队口令", new Vector2(292f, 88f), new Vector2(56f, -492f), Pal.Teal, () =>
                {
                    // P0-3 修复：走真机微信 WxClipboard.Copy（wx.setClipboardData），不再用空转的 GUIUtility.systemCopyBuffer
                    WxProfile.CopyText(S.SquadCode, () => Ui.Toast($"复制失败，请手动记录口令：{S.SquadCode}", 220f));
                    Sfx.Play(Snd.Tap, 0.75f);
                    Ui.Toast($"小队口令 {S.SquadCode} 已复制，发给好友即可入队！", 210f);
                }, 26);

                Ui.Btn(body, "退出小队", new Vector2(226f, 88f), new Vector2(334f, -492f), Pal.Slate, () =>
                {
                    MetaUi.Confirm(layer, $"确认退出聚义小队 {S.SquadCode}？（个人本周义气保留，可随时加入好友小队）", () =>
                    {
                        SocialService.LeaveSquad((ok, msg) =>
                        {
                            Ui.Toast(msg, 210f);
                            if (Alive(layer)) BuildModal(layer);
                            _onClose?.Invoke();
                        });
                    });
                }, 25);
            }
            else
            {
                var coopBtn = Ui.Btn(body, "前往双寨联防 (+45义气)", new Vector2(432f, 92f), new Vector2(-228f, -492f), Pal.Gold, () =>
                {
                    if (!Meta.CoopUnlocked(S)) { Ui.Toast($"通关第 {Meta.CoopUnlock} 关后开放双寨联防", 200f); return; }
                    _tab = 1;
                    Sfx.Play(Snd.Tab, 0.75f);
                    Open(layer, 1, _onClose);
                }, 28, "ic_flag", Pal.Hex("4D2404"));
                Ui.AttachButtonSheen(coopBtn, 3.6f, 0.3f);

                Ui.Btn(body, "输码加入好友小队", new Vector2(432f, 92f), new Vector2(228f, -492f), Pal.Teal, () =>
                {
                    OpenJoinCodeModal(layer);
                }, 28);
            }
        }

        /// <summary>跨端小队口令输入弹窗（微信唤起原生键盘 + 桌面端 Unity InputField + 手动粘贴 + 一键速配，双端零死键）。</summary>
        static void OpenJoinCodeModal(Transform layer)
        {
            var m = MetaUi.Modal(layer, "squad_join_code", "加入好友聚义小队", new Vector2(820f, 520f), out var p, null, 20f);
            Ui.Label(p, "输入好友的 4 位小队口令（示例：LS-8K9M）", 24, Pal.Hex("4D2404"),
                new Vector2(0f, 152f), new Vector2(720f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);

            var well = Ui.Skin(p, "modal_well", new Vector2(520f, 90f), new Vector2(-88f, 64f), 1f, null, "codeWell");
            var field = Ui.Rect(well.transform, "field");
            field.sizeDelta = new Vector2(480f, 70f);

            var shown = Ui.Label(field, "", 34, Pal.Hex("2D1808"), Vector2.zero, new Vector2(460f, 64f), TextAnchor.MiddleLeft, Fonts.Heavy);
            var ph = Ui.Label(field, "点击输入 LS-XXXX", 28, Pal.Hex("8A7860"), Vector2.zero, new Vector2(460f, 64f), TextAnchor.MiddleLeft, Fonts.Bold);
            ph.raycastTarget = false;

            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = shown;
            input.placeholder = ph;
            input.characterLimit = 8;
            input.lineType = InputField.LineType.SingleLine;
            input.caretColor = Pal.Hex("4E2C06");

            var hintLbl = Ui.Label(p, "加入 3 人小队即可共享每周 4 档义气宝箱", 21, Pal.Hex("6B4D28"),
                new Vector2(0f, -14f), new Vector2(720f, 34f), TextAnchor.MiddleCenter, Fonts.Bold);

            void TryJoin()
            {
                WxProfile.CloseWxKeyboard();
                string norm = Meta.NormalizeSquadCode(input.text);
                if (string.IsNullOrEmpty(norm))
                {
                    hintLbl.text = "口令格式应为 LS-XXXX（4位字母或数字）";
                    hintLbl.color = Pal.Hex("C0392B");
                    return;
                }
                SocialService.JoinSquad(norm, false, (ok, msg) =>
                {
                    Ui.Toast(msg, 220f);
                    if (ok)
                    {
                        if (m) MetaUi.Close(m);
                        if (Alive(layer)) BuildModal(layer);
                        _onClose?.Invoke();
                    }
                    else if (hintLbl)
                    {
                        hintLbl.text = msg;
                        hintLbl.color = Pal.Hex("C0392B");
                    }
                });
            }

            if (WxProfile.CanAsk)
            {
                var wxHit = Ui.Box(well.transform, new Vector2(520f, 90f), Vector2.zero, new Color(1f, 1f, 1f, 0f), null, "wxKbHit");
                Ui.Tap(wxHit, () =>
                {
                    WxProfile.OpenWxKeyboard(input.text, 8,
                        v => { if (input) input.text = v ?? ""; },
                        v => { if (input) input.text = v ?? ""; TryJoin(); });
                }, null, false);
            }
            else
            {
                input.ActivateInputField();
            }

            Ui.Btn(p, "粘贴", new Vector2(168f, 88f), new Vector2(276f, 64f), Pal.Azure, () =>
            {
                WxProfile.ReadClipboard(clip =>
                {
                    string norm = Meta.NormalizeSquadCode(clip);
                    if (string.IsNullOrEmpty(norm))
                    {
                        if (hintLbl) hintLbl.text = "剪贴板暂无有效小队口令，请手动输入";
                        Ui.Toast("剪贴板暂无有效小队口令", 190f);
                        return;
                    }
                    if (input) input.text = norm;
                    if (hintLbl) hintLbl.text = $"已粘贴口令 {norm}，点击确认加入！";
                });
            }, 30);

            Ui.Btn(p, "一键速配", new Vector2(310f, 86f), new Vector2(-176f, -124f), Pal.Teal, () =>
            {
                WxProfile.CloseWxKeyboard();
                SocialService.JoinSquad("", true, (ok, msg) =>
                {
                    Ui.Toast(msg, 220f);
                    if (m) MetaUi.Close(m);
                    if (Alive(layer)) BuildModal(layer);
                    _onClose?.Invoke();
                });
            }, 28);

            var okBtn = Ui.Btn(p, "确认加入", new Vector2(310f, 86f), new Vector2(176f, -124f), Pal.Gold, TryJoin, 28, null, Pal.Hex("4D2404"));
            Ui.AttachButtonSheen(okBtn, 3.0f, 0.2f);
        }

        // ---------------- Tab 2: 同袍互赞 & 荣耀战报 ----------------

        static void BuildPeerTab(Transform layer, RectTransform body, int cstDay)
        {
            var showcase = Meta.GetShowcaseHero(S);
            var shDef = Defs.Hero(showcase);

            // 1. 梁山荣耀战报卡片（P1-1 合规：纯自愿晒图，严禁「发微信群领元宝」诱导分享话术）
            var card = Ui.Skin(body, "gacha_dock_gold", new Vector2(894f, 266f), new Vector2(0f, 448f), 0.78f, null, "groupCard");
            card.raycastTarget = false;

            MetaUi.EqCard(card.transform, MetaUi.HeroTier(shDef.Rarity), new Vector2(142f, 162f), new Vector2(-346f, 12f)).raycastTarget = false;
            Ui.Icon(card.transform, shDef.Art, 118f, new Vector2(-346f, 22f));

            Ui.GradOutlined(card.transform, "梁山荣耀战报 · 分享战绩", 32, Pal.Hex("FFFDE6"), Pal.Hex("FFD258"),
                new Vector2(68f, 86f), new Vector2(640f, 42f), Pal.Hex("3E1E04"), 2.4f, TextAnchor.MiddleLeft);
            Ui.Label(card.transform, $"主线第 {S.Cleared} 关  ·  战力 {Ui.Num(Meta.TeamPower(S))}  ·  无尽第 {S.EndlessAllTimeWave} 波",
                23, Pal.Hex("FFE89E"), new Vector2(68f, 40f), new Vector2(640f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(card.transform, $"王牌挂将：{shDef.Name} · 好友点卡即可免费借将助阵",
                21, Pal.Hex("D6EAFA"), new Vector2(68f, -2f), new Vector2(640f, 32f), TextAnchor.MiddleLeft, Fonts.Bold);

            var shareBtn = Ui.Btn(card.transform, "晒梁山荣耀战报",
                new Vector2(420f, 74f), new Vector2(-30f, -76f), Pal.Gold, () =>
                {
                    int shLv = Math.Max(1, S.HeroLv != null && (int)showcase < S.HeroLv.Length ? S.HeroLv[(int)showcase] : 1);
                    string q = Meta.BuildAssistShareQuery(Backend.UserId, showcase, shLv, RankService.MyName, "group_brag", Meta.ShareGroupBragCreativeId);
                    string title = Meta.BuildGroupVictoryCopy(S, S.Cleared, S.EndlessAllTimeWave);
                    WxProfile.ShareSocialCard("group_brag", title, q, Meta.ShareGroupBragCreativeId, false, _ =>
                    {
                        var rw = Meta.ClaimGroupShareReward(S, Profile.TodayCst);
                        if (rw != null)
                        {
                            Profile.Save();
                            SocialService.SyncSquadProgress(false);
                            Sfx.Play(Snd.Jackpot, 0.72f);
                            if (Alive(layer)) BuildModal(layer);
                            Ui.Toast($"荣耀战报已分享！附赠每日礼遇 +{Meta.GroupShareDailyIngots} 元宝！", 230f);
                            _onClose?.Invoke();
                        }
                        else
                        {
                            Ui.Toast("荣耀战报已分享给好友！", 200f);
                        }
                    });
                }, 26, null, Pal.Hex("4D2404"));
            Ui.AttachButtonSheen(shareBtn, 3.0f, 0.25f);

            Ui.Btn(card.transform, "全服榜单", new Vector2(204f, 74f), new Vector2(316f, -76f), Pal.Teal, () =>
            {
                MetaUi.Close(_modal);
                RankUi.Open(layer, -1, _onClose);
            }, 25);

            // 2. 同袍每日互赞送体力（5次/日，零强制分享）
            int likesLeft = Meta.PeerLikesLeft(S);
            var likeHdr = Ui.Skin(body, "quest_tray", new Vector2(894f, 68f), new Vector2(0f, 266f), 1f, null, "likeHdr");
            likeHdr.raycastTarget = false;
            Ui.Label(likeHdr.transform, $"同袍互赞 · 余 {likesLeft}/{Meta.PeerLikeDailyMax}（每次+{Meta.PeerLikeStamina}体力+{Meta.PeerLikeCopper}铜）",
                23, Pal.Hex("4D2404"), Vector2.zero, new Vector2(850f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);

            var peers = SocialService.GetMergedAssistPool();
            int showCnt = Math.Min(5, peers.Count);
            const float pH = 126f, pGap = 12f, startY = 152f;
            for (int i = 0; i < showCnt; i++)
            {
                var peer = peers[i];
                var hd = Defs.Hero(peer.Hero);
                bool liked = _likedTodaySession.Contains(peer.Uid);
                float py = startY - i * (pH + pGap);

                var row = Ui.Skin(body, "modal_well", new Vector2(894f, pH), new Vector2(0f, py), 1f, null, "peerRow_" + i);
                row.raycastTarget = false;

                MetaUi.EqCard(row.transform, MetaUi.HeroTier(hd.Rarity), new Vector2(96f, 104f), new Vector2(-374f, 0f)).raycastTarget = false;
                Ui.Icon(row.transform, hd.Art, 82f, new Vector2(-374f, 4f));

                Ui.Label(row.transform, peer.Name, 26, Pal.Hex("2D1808"), new Vector2(-80f, 24f), new Vector2(440f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(row.transform, $"王牌 {hd.Name} Lv.{peer.Lv}  ·  战力 {Ui.Num(peer.Power)}",
                    21, Pal.Hex("1A6638"), new Vector2(-80f, -22f), new Vector2(440f, 32f), TextAnchor.MiddleLeft, Fonts.Heavy);

                bool canClick = !liked && likesLeft > 0;
                var captured = peer;
                Ui.Btn(row.transform, liked ? "已互赞" : likesLeft > 0 ? "互赞+5体力" : "今日已满",
                    new Vector2(210f, 68f), new Vector2(316f, 0f),
                    canClick ? Pal.Gold : Pal.Slate, () =>
                    {
                        if (!canClick)
                        {
                            Ui.Toast(liked ? "今日已向这位同袍致敬过啦！" : "今日 5 次同袍互赞已领满，明日再来！", 200f);
                            return;
                        }
                        var rw = Meta.TryPeerLike(S, Profile.TodayCst);
                        if (rw == null) return;
                        _likedTodaySession.Add(captured.Uid);
                        Profile.Save();
                        SocialService.SyncSquadProgress(false);
                        Sfx.Play(Snd.Coin, 0.75f);
                        Ui.Toast($"向 {captured.Name} 抱拳致敬！+{Meta.PeerLikeStamina}体力 +{Meta.PeerLikeCopper}铜钱 +{Meta.ValorPeerLike}义气", 220f);
                        if (Alive(layer)) BuildModal(layer);
                        _onClose?.Invoke();
                    }, 23, null, canClick ? Pal.Hex("4D2404") : (Color?)null);
            }
        }

        static string FormatCompactReward(Item[] items)
        {
            if (items == null || items.Length == 0) return "";
            var it = items[0];
            string name = it.Cur == Cur.Token ? "招募令"
                : it.Cur == Cur.Hammer ? "寻宝锤"
                : it.Cur == Cur.ForgeStone ? "炼器石"
                : it.Cur == Cur.AnyShard ? "万能碎片"
                : it.Cur == Cur.Ingot ? "元宝" : "豪礼";
            return items.Length > 1 ? $"{name}×{it.N} 等" : $"{name}×{it.N}";
        }
    }
}
