using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>每日任务（活跃宝箱）、七日目标、招募冲刺、每日福利（v2 旗舰重构：木栓暖米黄挂板 + 等大活跃方块 + 清爽胶囊条 + 立体三态横条 + 侧边书签）。</summary>
    public static partial class MetaUi
    {
        static readonly Color Claim = Pal.Gold;
        static readonly Color Grass = Pal.Green;
        static readonly Color WarmTitle = Pal.Hex("443322");
        static readonly Color WarmSub = Pal.Hex("7C6852");

        // ---------------- 通用部件 ----------------

        /// <summary>可上下拖的列表：well 为 true 时在视口外包一层微凹暖米槽底（modal_well），让横条队列层次清晰如参考图。</summary>
        static RectTransform ScrollList(Transform p, float w, float top, float bottom, float contentH, float cx = 0f, bool well = true)
        {
            float h = top - bottom;
            Vector2 center = new Vector2(cx, (top + bottom) * 0.5f);
            if (well)
            {
                var wellBg = Ui.Skin(p, "modal_well", new Vector2(w + 20f, h + 18f), center, 1f, null, "listWell");
                wellBg.raycastTarget = false;
            }
            var view = Ui.Rect(p, "view");
            view.sizeDelta = new Vector2(w, h);
            view.anchoredPosition = center;
            view.gameObject.AddComponent<RectMask2D>();
            var content = Ui.Rect(view, "content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(w, Mathf.Max(h, contentH));
            content.anchoredPosition = Vector2.zero;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.scrollSensitivity = 40f;
            Ui.Fill(view, new Color(0, 0, 0, 0.001f), true, "hit").transform.SetAsFirstSibling();
            return content;
        }

        static RectTransform TopChild(Transform content, string name, float y, Vector2 size)
        {
            var r = Ui.Rect(content, name);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0, y);
            r.sizeDelta = size;
            return r;
        }

        /// <summary>与道具方格 100% 等大对齐的活跃度/积分奖励格（复刻参考图 1 左侧并列蓝色活跃牌 + 道具框的工整阵列）。</summary>
        static RectTransform PointsTile(Transform p, int points, Vector2 pos, float size, string tipTitle, string tipBody)
        {
            var t = Ui.Rect(p, "ptsTile");
            t.anchoredPosition = pos;
            t.sizeDelta = Vector2.one * size;
            var face = Slot(t, "slot_blue", size + 6f, Vector2.zero);
            Ui.Icon(t, "ic_active", size * 0.68f, new Vector2(0, size * 0.05f));
            Ui.Outlined(t, points.ToString(), Mathf.Max(22, Mathf.RoundToInt(size * 0.205f)), Color.white,
                new Vector2(-size * 0.10f, -size * 0.29f), new Vector2(size * 0.84f, size * 0.28f),
                Pal.Hex("18222E"), 1.8f, TextAnchor.MiddleRight);
            Ui.Tap(face, () => Ui.Hint(t, tipTitle, tipBody), t);
            return t;
        }

        enum RowState { Go, Claim, Taken, Locked }

        /// <summary>对标参考图 1 的标准任务横条：左侧等大方格阵列（道具 + 积分卡），中部暖棕标题 + 清爽胶囊进度条，右侧琥珀金领取 / 青翠前往立体按钮。</summary>
        static void ProgressRow(RectTransform r, float w, IList<Item> rewards, string title, int cur, int need, RowState st,
            Action claim, Action go, Transform tipLayer, int points = 0, string ptsTitle = "活跃度", string ptsDesc = "完成日常任务获取，集满可开启上方活跃宝箱", string claimAnchor = null)
        {
            string rowSkin = st == RowState.Claim ? "row_claim" : (st == RowState.Taken || st == RowState.Locked) ? "row_done" : "row";
            Ui.Skin(r, rowSkin, new Vector2(w, 134f), Vector2.zero, 1f, null, "card");

            const float tileSz = 92f;
            const float tileStep = 100f;
            float x = -w * 0.5f + 66f;
            int slotCount = (rewards?.Count ?? 0) + (points > 0 ? 1 : 0);

            if (rewards != null)
            {
                foreach (var it in rewards)
                {
                    var tl = ItemTile(r, it, new Vector2(x, 1f), tileSz, false, tipLayer);
                    if (st == RowState.Taken)
                        foreach (var img in tl.GetComponentsInChildren<Image>()) img.color = img.color.Mul(0.82f);
                    x += tileStep;
                }
            }
            if (points > 0)
            {
                var pt = PointsTile(r, points, new Vector2(x, 1f), tileSz, ptsTitle, ptsDesc);
                if (st == RowState.Taken)
                    foreach (var img in pt.GetComponentsInChildren<Image>()) img.color = img.color.Mul(0.82f);
                x += tileStep;
            }

            // 中部标题与清爽窄胶囊进度条严格同左沿对齐
            float textLeft = x - tileSz * 0.5f + (slotCount <= 1 ? 26f : 18f);
            float btnW = 176f;
            float btnCenterX = w * 0.5f - btnW * 0.5f - 22f;
            float textRight = btnCenterX - btnW * 0.5f - 20f;
            float midW = Mathf.Max(180f, textRight - textLeft);
            float midCenterX = textLeft + midW * 0.5f;

            Color titleCol = st == RowState.Taken ? Pal.Hex("8C8274") : WarmTitle;
            Fit(Ui.Label(r, title, 30, titleCol, new Vector2(midCenterX, 24f), new Vector2(midW, 44f), TextAnchor.MiddleLeft, Fonts.Heavy), 22);

            float frac = cur / (float)Mathf.Max(1, need);
            Color barFill = st == RowState.Claim || cur >= need ? Pal.Hex("58C2EE") : Grass;
            Bar(r, new Vector2(midCenterX, -24f), new Vector2(midW, 24f), frac, barFill, $"{Mathf.Min(cur, need)}/{need}");

            var bpos = new Vector2(btnCenterX, 1f);
            switch (st)
            {
                case RowState.Taken:
                    // 勾与「已领取」合成一组，居中落在「前往」同一列。勾右缘到字左缘留 16，避免绿圈压住「已」。
                    const float mark = 40f, gap = 16f, wordW = 112f;
                    float left = btnCenterX - (mark + gap + wordW) * 0.5f;
                    Ui.Icon(r, "ic_check", mark, new Vector2(left + mark * 0.5f, 1f));
                    var done = Ui.Label(r, "已领取", 26, Pal.Hex("8A8276"),
                        new Vector2(left + mark + gap + wordW * 0.5f, 1f), new Vector2(wordW, 44f), TextAnchor.MiddleLeft, Fonts.Heavy);
                    done.horizontalOverflow = HorizontalWrapMode.Overflow;
                    break;
                case RowState.Claim:
                    var cb = Ui.Btn(r, "领取", new Vector2(btnW, 80f), bpos, Claim, claim, 32);
                    Dot(cb, new Vector2(btnW * 0.5f - 10f, 32f));
                    if (!string.IsNullOrEmpty(claimAnchor)) GuideAnchor.Bind(cb, claimAnchor);
                    break;
                case RowState.Locked:
                    Ui.Btn(r, "未开启", new Vector2(btnW, 78f), bpos, Pal.Slate, () => Ui.Toast("还没到这一天", 200), 28);
                    break;
                default:
                    if (go != null) Ui.Btn(r, "前往", new Vector2(btnW, 80f), bpos, Pal.Teal, go, 32);
                    else Ui.Label(r, "进行中", 28, WarmSub, bpos, new Vector2(btnW, 52), TextAnchor.MiddleCenter, Fonts.Heavy);
                    break;
            }
        }

        /// <summary>复刻参考图 1 顶部木栓暖米黄积分挂板：左侧大积分徽章 + 等间距一字排开的奖励箱（绝不再按非线性比例挤成一团！）。</summary>
        static void BoxBar(Transform p, float y, float w, int points, int[] need, Func<int, bool> opened, Func<int, bool> can,
            Action<int> open, string[] icons, Func<int, IList<Item>> preview, Transform tipLayer, string boxAnchor = null,
            string badgeIcon = "ic_active", string unitSuffix = "", string previewFmt = "积分达到 {0} 即可开启领取")
        {
            const float trayH = 186f;
            var tray = Ui.Rect(p, "boxTray");
            tray.anchoredPosition = new Vector2(0, y);
            tray.sizeDelta = new Vector2(w, trayH);
            Ui.Skin(tray, "quest_tray", new Vector2(w, trayH), Vector2.zero, 1f, null, "trayBg");

            int count = need.Length;
            float leftBadgeX = -w * 0.5f + 78f;
            float firstX = leftBadgeX + 144f;
            float lastX = w * 0.5f - 70f;
            float span = Mathf.Max(200f, lastX - firstX);
            float trackStart = leftBadgeX + 46f;
            float trackW = lastX - trackStart;

            // 分段计算视觉进度（因为宝箱等距排列，按当前积分落在哪两个门槛之间插值，视觉 100% 精准对应每个宝箱节点！）
            float segProg = 0f;
            for (int k = 0; k < count; k++)
            {
                int prevNeed = k == 0 ? 0 : need[k - 1];
                float nodeFrac0 = k == 0 ? 0f : (firstX + span * (k - 1) / Mathf.Max(1, count - 1) - trackStart) / trackW;
                float nodeFrac1 = (firstX + span * k / Mathf.Max(1, count - 1) - trackStart) / trackW;
                if (points >= need[k])
                {
                    segProg = nodeFrac1;
                }
                else if (points > prevNeed)
                {
                    float localT = (points - prevNeed) / (float)Mathf.Max(1, need[k] - prevNeed);
                    segProg = Mathf.Lerp(nodeFrac0, nodeFrac1, localT);
                    break;
                }
                else break;
            }

            // 贯穿各节点的清爽胶囊进度连接轨道
            Bar(tray, new Vector2(trackStart + trackW * 0.5f, 4f), new Vector2(trackW, 20f), segProg, Claim);

            // 左侧当前总活跃/总积分/观影次数花瓣圆章（压在轨道起点之上）
            var badge = Ui.Rect(tray, "curPts");
            badge.anchoredPosition = new Vector2(leftBadgeX, 6f);
            badge.sizeDelta = new Vector2(112, 128);
            Slot(badge, "slot_orange", 96f, new Vector2(0, 10f));
            Ui.Icon(badge, string.IsNullOrEmpty(badgeIcon) ? "ic_active" : badgeIcon, 70f, new Vector2(0, 12f));
            Ui.Outlined(badge, points + unitSuffix, 26, Color.white, new Vector2(0, -48f), new Vector2(110, 36), Pal.Hex("4A2E14"), 2.2f);

            // 等间距排布阶段宝箱
            bool boundBox = false;
            for (int k = 0; k < count; k++)
            {
                int kk = k;
                float bx = count == 1 ? (firstX + lastX) * 0.5f : firstX + span * k / (count - 1);
                var c = Ui.Rect(tray, "box" + k);
                c.anchoredPosition = new Vector2(bx, 10f);
                c.sizeDelta = new Vector2(108, 128);

                bool o = opened(k), ok = can(k);
                if (ok && !boundBox && !string.IsNullOrEmpty(boxAnchor)) { GuideAnchor.Bind(c, boxAnchor); boundBox = true; }
                string boxSlot = k >= count - 1 ? "slot_orange" : k >= count - 2 ? "slot_purple" : k >= 1 ? "slot_blue" : "slot_wood";
                var slotImg = Slot(c, boxSlot, 90f, new Vector2(0, 8f));
                if (o) slotImg.color = new Color(0.84f, 0.84f, 0.84f, 0.85f);

                if (ok)
                {
                    var glow = Ui.Box(c, new Vector2(138, 138), new Vector2(0, 8f), Pal.Gold.A(0.48f), Art.SoftDot);
                    glow.transform.SetAsFirstSibling();
                    Tween.Run(glow, 999f, t => { if (glow) glow.color = Pal.Gold.A(0.28f + 0.22f * Mathf.Sin(t * 999f * 5f)); });
                }

                string closedIc = icons[Mathf.Min(k, icons.Length - 1)];
                var ic = Ui.Icon(c, o ? ChestOpenArt(closedIc) : closedIc, 74f, new Vector2(0, 10f));
                if (o) ic.color = new Color(0.9f, 0.9f, 0.9f, 0.72f);

                if (o)
                {
                    Check(c, new Vector2(28f, -18f), 30f);
                    Ui.Label(c, "已领", 22, WarmSub, new Vector2(0, -52f), new Vector2(96, 30), TextAnchor.MiddleCenter, Fonts.Heavy);
                }
                else
                {
                    Ui.Label(c, need[k] + unitSuffix, 24, ok ? Pal.Hex("B85C08") : WarmTitle,
                        new Vector2(0, -52f), new Vector2(96, 30), TextAnchor.MiddleCenter, Fonts.Heavy);
                }

                if (ok)
                {
                    Dot(c, new Vector2(36f, 44f));
                    var t0 = ic.transform;
                    Tween.Run(ic, 999f, t => { if (t0) t0.localRotation = Quaternion.Euler(0, 0, 6.5f * Mathf.Sin(t * 999f * 8.5f)); });
                }

                var hit = Ui.Box(c, new Vector2(104, 124), Vector2.zero, new Color(0, 0, 0, 0), Art.White, "hit");
                Ui.Tap(hit, () =>
                {
                    if (can(kk)) open(kk);
                    else if (opened(kk)) Ui.Toast("已经领过了", 200);
                    else BoxPreview(tipLayer, preview(kk), string.Format(previewFmt, need[kk]));
                }, c);
            }
        }

        /// <summary>宝箱没到门槛时看一眼里面有什么。</summary>
        static void BoxPreview(Transform layer, IList<Item> items, string hint)
        {
            var m = Modal(layer, "boxPreview", "宝箱奖励预览", new Vector2(820, 540), out var p, Pal.Gold);
            ItemRow(p, new List<Item>(items), new Vector2(0, 48), 128);
            Ui.Label(p, hint, 28, WarmSub, new Vector2(0, -148), new Vector2(740, 42), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Btn(p, "知道了", new Vector2(240, 86), new Vector2(0, -214), Pal.Teal, () => Close(m), 34);
        }

        static readonly string[] ChestIcons = { "ic_chest_wood", "ic_chest_silver", "ic_chest_silver", "ic_chest_gold", "ic_chest" };

        // ---------------- 每日任务 ----------------

        public static void Tasks(Transform layer)
        {
            float ph = Mathf.Min(1380f, Ui.Height - Ui.SafeTop - 220f);
            var m = Modal(layer, "tasks", "每日任务", new Vector2(960, ph), out var p);
            float top = ph * 0.5f;

            // 1. 顶部木栓暖米黄活跃宝箱挂板（贴近卷轴下方，干脆利落不啰嗦）
            BoxBar(p, top - 162f, 876f, Meta.ActPoints(S), Meta.ActBoxNeed, k => (S.ActBox & (1 << k)) != 0, k => Meta.CanActBox(S, k), k =>
            {
                var got = Meta.OpenActBox(S, k);
                if (got == null) return;
                if (!Meta.HasGuideFlag(S, Meta.GF_DailyUnlock) && S.Cleared >= 2) GuideCtrl.NotifySoftAction(Meta.GF_DailyUnlock);
                Save();
                Tasks(layer);
                ShowRewards(layer, "活跃宝箱", new List<Item>(got));
            }, ChestIcons, Meta.ActBoxReward, layer, "quest_box_btn");

            // 2. 下部微凹槽包裹的任务卡片列表
            var order = new List<int>();
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < Meta.Tasks.Length; i++)
                {
                    bool taken = Meta.TaskTaken(S, i), done = Meta.TaskDone(S, i);
                    if ((pass == 0 && done && !taken) || (pass == 1 && !done) || (pass == 2 && taken)) order.Add(i);
                }

            float listTop = top - 274f;
            float listBot = -top + 54f;
            const float step = 146f;
            var content = ScrollList(p, 876f, listTop, listBot, order.Count * step + 14f);
            bool boundTaskClaim = false;
            for (int n = 0; n < order.Count; n++)
            {
                int i = order[n];
                var t = Meta.Tasks[i];
                var r = TopChild(content, "task" + i, -74f - n * step, new Vector2(860, 134));
                var st = Meta.TaskTaken(S, i) ? RowState.Taken : Meta.TaskDone(S, i) ? RowState.Claim : RowState.Go;
                Action go = t.Kind == Act.Login ? null : (Action)(() => { Close(m); Game.I.Home?.Goto(t.Kind); });
                string anchor = (st == RowState.Claim && !boundTaskClaim) ? "quest_claim_btn" : null;
                if (anchor != null) boundTaskClaim = true;
                ProgressRow(r, 860f, new[] { t.Reward }, t.Name, Meta.TaskCount(S, i), t.Need, st, () =>
                {
                    if (!Meta.ClaimTask(S, i)) return;
                    if (!Meta.HasGuideFlag(S, Meta.GF_DailyUnlock) && S.Cleared >= 2) GuideCtrl.NotifySoftAction(Meta.GF_DailyUnlock);
                    Save();
                    Tasks(layer);
                    ShowRewards(layer, $"任务奖励 · 活跃度 +{t.Points}", new List<Item> { t.Reward });
                }, go, layer, t.Points, "活跃度", "完成日常任务获取，集满可开启上方活跃宝箱", anchor);
            }
        }

        // ---------------- 七日目标 ----------------

        static int _sevenDay;

        public static void Seven(Transform layer, int day = 0)
        {
            int today = Profile.Today, now = Mathf.Clamp(Meta.DayNo(S, today), 1, Meta.SevenDays);
            if (day <= 0) day = _sevenDay > 0 ? _sevenDay : FirstSevenDay(today, now);
            _sevenDay = day;

            float ph = Mathf.Min(1440f, Ui.Height - Ui.SafeTop - 200f);
            var m = Modal(layer, "seven", "七日目标", new Vector2(1000, ph), out var p, Pal.Gold);
            float top = ph * 0.5f;

            var hd = Defs.Hero(Meta.SevenHero);
            Ui.Label(p, $"完成目标攒积分，集满 350 积分迎取传说猛将 <color=#C85A14>{hd.Nick}·{hd.Name}</color>", 26, WarmTitle,
                new Vector2(0, top - 82f), new Vector2(900, 38), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 1. 顶部木栓暖米黄七日积分挂板（50 / 100 / 175 / 250 / 350 等间距大气排布！）
            BoxBar(p, top - 204f, 916f, Meta.SevenPointsOf(S), Meta.SevenBoxNeed, k => (S.SevenBox & (1 << k)) != 0, k => Meta.CanSevenBox(S, k), k =>
            {
                var got = Meta.OpenSevenBox(S, k, out var unlock);
                if (got == null) return;
                if (!Meta.HasGuideFlag(S, Meta.GF_DailyUnlock) && S.Cleared >= 2) GuideCtrl.NotifySoftAction(Meta.GF_DailyUnlock);
                Save();
                Seven(layer);
                ShowRewards(layer, "七日积分宝箱", new List<Item>(got), unlock);
            }, ChestIcons, Meta.SevenBoxReward, layer, "quest_box_btn");

            // 2. 左侧 7 枚高清立体三态日签（选中青翠、可切暖白、未开冷灰蓝，彻底告别发灰糊边！）
            float bodyTop = top - 318f;
            float bodyBot = -top + 96f;
            float tabSpan = bodyTop - bodyBot;
            float tabStep = tabSpan / Meta.SevenDays;
            float tabH = Mathf.Clamp(tabStep - 10f, 102f, 118f);

            for (int d = 1; d <= Meta.SevenDays; d++)
            {
                int dd = d;
                bool open = d <= now, on = d == day;
                float ty = bodyTop - (d - 0.5f) * tabStep;
                var tab = Ui.Rect(p, "day" + d);
                tab.anchoredPosition = new Vector2(-392f, ty);
                tab.sizeDelta = new Vector2(142f, tabH);

                string vSkin = on ? "vtab_on" : open ? "vtab_off" : "vtab_lock";
                var face = Ui.Skin(tab, vSkin, new Vector2(142f, tabH), Vector2.zero, 1f, null, "face");

                if (on)
                {
                    Ui.Outlined(tab, $"第{d}天", 29, Color.white, new Vector2(0, d == now ? 14f : 2f), new Vector2(132, 40), Pal.Hex("0E4440"), 2.0f);
                    if (d == now)
                        Ui.Outlined(tab, "今天", 20, Pal.Hex("FFF3A8"), new Vector2(0, -22f), new Vector2(110, 28), Pal.Hex("0E4440"), 1.5f);
                }
                else if (open)
                {
                    Ui.Label(tab, $"第{d}天", 28, WarmTitle, new Vector2(0, d == now ? 14f : 2f), new Vector2(132, 40), TextAnchor.MiddleCenter, Fonts.Heavy);
                    if (d == now)
                        Ui.Label(tab, "今天", 20, Pal.Hex("C86E14"), new Vector2(0, -22f), new Vector2(110, 28), TextAnchor.MiddleCenter, Fonts.Heavy);
                }
                else
                {
                    Ui.Label(tab, $"第{d}天", 26, Pal.Hex("586878"), new Vector2(0, 16f), new Vector2(132, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
                    var lk = Ui.Icon(tab, "ic_lock", 34f, new Vector2(0, -20f));
                    lk.color = new Color(1f, 1f, 1f, 0.88f);
                }

                int badge = open ? Meta.DayBadge(S, d, today) : 0;
                if (badge > 0) Dot(tab, new Vector2(54f, tabH * 0.5f - 12f), badge);
                Ui.Tap(face, () => Seven(layer, dd), tab);
            }

            // 3. 右侧微凹槽包裹的当日 5 项任务卡片列表
            bool dayOpen = day <= now;
            var dayGoals = new List<int>();
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < Meta.Goals.Length; i++)
                {
                    if (Meta.Goals[i].Day != day) continue;
                    bool taken = Meta.GoalTaken(S, i), done = Meta.GoalDone(S, i);
                    if (!dayOpen) { if (pass == 0) dayGoals.Add(i); }
                    else if ((pass == 0 && done && !taken) || (pass == 1 && !done) || (pass == 2 && taken)) dayGoals.Add(i);
                }

            const float gStep = 146f;
            const float loginCardH = 148f;
            var content = ScrollList(p, 748f, bodyTop, bodyBot, loginCardH + dayGoals.Count * gStep + 18f, 84f, true);

            bool boundGoalClaim = false;
            // 顶部：当日「无条件登录直领」迎新豪礼横条（零肝门槛，直接拉高次留与 7 留！）
            {
                bool lgTaken = Meta.LoginGiftTaken(S, day);
                bool lgCan = Meta.CanClaimLoginGift(S, day, today);
                var lgRow = TopChild(content, "loginGift_" + day, -76f, new Vector2(734f, 136f));
                Ui.Skin(lgRow, lgCan ? "gacha_dock_gold" : "row", new Vector2(734f, 136f), Vector2.zero, lgCan ? 0.68f : 1f, null, "lgBg").raycastTarget = false;

                var lgItems = Meta.LoginGiftRewards(day);
                for (int k = 0; k < lgItems.Length && k < 2; k++)
                    ItemTile(lgRow, lgItems[k], new Vector2(-304f + k * 96f, 0f), 84f, false, layer);

                float txtX = lgItems.Length > 1 ? 26f : -20f;
                float txtW = lgItems.Length > 1 ? 304f : 386f;
                if (lgCan)
                {
                    Fit(Ui.Outlined(lgRow, Meta.LoginGiftTitle(day), 25, Pal.Hex("FFE99C"),
                        new Vector2(txtX, 24f), new Vector2(txtW, 38f), Pal.Hex("241206"), 1.8f, TextAnchor.MiddleLeft), 19);
                    var subLg = Ui.Label(lgRow, day == 1 ? "通关第 1 关即可领 · 立刻十连" : "无条件登录直领 · 即刻入伙",
                        20, Pal.Hex("D2E6F6"), new Vector2(txtX, -22f), new Vector2(txtW, 32f), TextAnchor.MiddleLeft, Fonts.Heavy);
                    subLg.raycastTarget = false;
                    Fit(subLg, 16);
                }
                else
                {
                    Fit(Ui.Label(lgRow, Meta.LoginGiftTitle(day), 25, WarmTitle,
                        new Vector2(txtX, 24f), new Vector2(txtW, 38f), TextAnchor.MiddleLeft, Fonts.Heavy), 19);
                    string lgSub = lgTaken ? "今日迎新登录礼已入账"
                        : !dayOpen ? $"第 {day} 天登录无条件直接领取"
                        : "通关第 1 关后即可一键领取";
                    var subLg = Ui.Label(lgRow, lgSub, 20, WarmSub, new Vector2(txtX, -22f), new Vector2(txtW, 32f), TextAnchor.MiddleLeft, Fonts.Heavy);
                    subLg.raycastTarget = false;
                    Fit(subLg, 16);
                }

                int capturedDay = day;
                if (lgCan)
                {
                    var lgBtn = Ui.Btn(lgRow, "立即领取", new Vector2(158f, 66f), new Vector2(268f, 0f), Claim, () =>
                    {
                        var got = Meta.ClaimLoginGift(S, capturedDay, today, out var unlock);
                        if (got == null) return;
                        if (!Meta.HasGuideFlag(S, Meta.GF_DailyUnlock) && S.Cleared >= 2) GuideCtrl.NotifySoftAction(Meta.GF_DailyUnlock);
                        Save();
                        Seven(layer, capturedDay);
                        if (got.Length > 0 || unlock.HasValue)
                        {
                            Action afterUnlock = null;
                            if (unlock.HasValue && Array.IndexOf(S.Lineup, (int)unlock.Value) < 0)
                            {
                                var uh = unlock.Value;
                                afterUnlock = () =>
                                {
                                    if (layer == null) return;
                                    HeroDetail(layer, uh);
                                    Ui.Toast($"获得猛将【{Defs.Hero(uh).Name}】！点击下方【上阵】立刻出战！", 260);
                                };
                            }
                            ShowRewards(layer, Meta.LoginGiftTitle(capturedDay), new List<Item>(got), unlock, afterUnlock);
                        }
                    }, 26, null, Pal.Hex("542F06"));
                    Dot(lgBtn, new Vector2(70f, 26f));
                    GuideAnchor.Bind(lgBtn, "quest_claim_btn");
                    boundGoalClaim = true;
                }
                else
                {
                    var stLbl = Ui.Box(lgRow, new Vector2(146f, 54f), new Vector2(268f, 0f),
                        (lgTaken ? Pal.Hex("607284") : Pal.Hex("4D5E70")).A(0.88f), Art.Pill);
                    stLbl.raycastTarget = false;
                    Ui.Outlined(stLbl.transform, lgTaken ? "已领取" : !dayOpen ? $"第{day}天领" : "待通1关",
                        22, Color.white, Vector2.zero, new Vector2(138f, 44f), Pal.Ink, 1.5f);
                }
            }
            for (int rIdx = 0; rIdx < dayGoals.Count; rIdx++)
            {
                int i = dayGoals[rIdx];
                var g = Meta.Goals[i];
                var r = TopChild(content, "goal" + i, -loginCardH - 74f - rIdx * gStep, new Vector2(734, 134));
                int idx = i;
                var st = !dayOpen ? RowState.Locked : Meta.GoalTaken(S, i) ? RowState.Taken : Meta.GoalDone(S, i) ? RowState.Claim : RowState.Go;
                string anchor = (st == RowState.Claim && !boundGoalClaim) ? "quest_claim_btn" : null;
                if (anchor != null) boundGoalClaim = true;
                ProgressRow(r, 734f, g.Reward, g.Name, Meta.GoalValue(S, g), g.Need, st, () =>
                {
                    var got = Meta.ClaimGoal(S, idx, today);
                    if (got == null) return;
                    if (!Meta.HasGuideFlag(S, Meta.GF_DailyUnlock) && S.Cleared >= 2) GuideCtrl.NotifySoftAction(Meta.GF_DailyUnlock);
                    Save();
                    Seven(layer);
                    ShowRewards(layer, $"七日目标 · 积分 +{Meta.SevenPoints}", new List<Item>(got));
                }, () => { Close(m); Game.I.Home?.Goto(g.Act); }, layer, 0, "活跃度", "完成日常任务获取，集满可开启上方活跃宝箱", anchor);
            }

            string tip = dayOpen ? $"每完成 1 个目标 +{Meta.SevenPoints} 积分，后续天数的目标也可提前累积进度" : $"第 {day} 天零点解锁领取，当前可提前累积任务进度";
            Ui.Label(p, tip, 24, WarmSub, new Vector2(84f, -top + 52f), new Vector2(748, 36), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        /// <summary>打开时先跳到有奖可领的那天，没有就跳今天。</summary>
        static int FirstSevenDay(int today, int now)
        {
            for (int d = 1; d <= now; d++) if (Meta.DayBadge(S, d, today) > 0) return d;
            return now;
        }

        // ---------------- 招募冲刺 ----------------

        public static void Sprint(Transform layer, int tab = 0)
        {
            int today = Profile.Today;
            float ph = Mathf.Min(1420f, Ui.Height - Ui.SafeTop - 200f);
            var m = Modal(layer, "sprint", "招募冲刺", new Vector2(980, ph), out var p, Pal.Gold);
            float top = ph * 0.5f;

            // 顶部深海石青横幅展示舞台
            var stage = Ui.Rect(p, "sprintStage");
            stage.anchoredPosition = new Vector2(0, top - 148f);
            stage.sizeDelta = new Vector2(896, 148);
            Ui.Skin(stage, "dark", new Vector2(896, 148), Vector2.zero, 1f);
            Ui.Icon(stage, "tab_sprint", 122, new Vector2(-364, 2));
            // 图标右缘 -303，按钮左缘 230：三行各占一条，避免副标题折行后压到标题上。
            const float textLeft = -286f, textRight = 214f;
            float textW = textRight - textLeft;
            float textX = (textLeft + textRight) * 0.5f;
            var title = Ui.GradOutlined(stage, $"本轮已招募 {Meta.SprintPulls(S)} 次", 34, Color.white, Pal.Hex("FFE692"),
                new Vector2(textX, 36), new Vector2(textW, 36), Pal.Ink, 2.2f, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            var days = Ui.Label(stage, $"每轮 {Meta.SprintDays} 天 · 剩余 <color=#FFE074>{Meta.SprintDaysLeft(S, today)}</color> 天", 24, Pal.Hex("D2E6F8"),
                new Vector2(textX, -4), new Vector2(textW, 28), TextAnchor.MiddleLeft, Fonts.Heavy);
            days.horizontalOverflow = HorizontalWrapMode.Overflow;
            var tip = Ui.Label(stage, "招募越多返利越丰厚", 22, Pal.Hex("9EC4E4"),
                new Vector2(textX, -38), new Vector2(textW, 26), TextAnchor.MiddleLeft, Fonts.Heavy);
            tip.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Btn(stage, "去招募", new Vector2(196, 82), new Vector2(328, 0), Pal.Gold, () => { Close(m); Game.I.Home?.Goto(Act.Recruit); }, 32);

            // 双段式胶囊切换栏（冲刺目标 / 冲刺任务）
            float segY = top - 270f;
            var segBg = Ui.Skin(p, "modal_well", new Vector2(896, 82), new Vector2(0, segY), 1f, null, "segTrack");
            segBg.raycastTarget = true;
            string[] tabs = { "冲刺目标", "冲刺任务" };
            int[] badges = { Meta.SprintTierBadge(S), Meta.SprintTaskBadge(S) };
            for (int i = 0; i < 2; i++)
            {
                int ti = i;
                bool on = i == tab;
                float sx = (i - 0.5f) * 438f;
                if (on)
                {
                    var pill = Ui.Skin(p, "vtab_on", new Vector2(436, 68), new Vector2(sx, segY + 1f), 0.72f, null, "seg" + i);
                    Ui.Outlined(p, tabs[i], 32, Color.white, new Vector2(sx, segY + 2f), new Vector2(400, 56), Pal.Hex("0E4440"), 2.0f);
                    Ui.Tap(pill, () => Sprint(layer, ti));
                    if (badges[i] > 0) Dot(pill.transform, new Vector2(196, 24), badges[i]);
                }
                else
                {
                    var hit = Ui.Box(p, new Vector2(436, 68), new Vector2(sx, segY), new Color(0, 0, 0, 0), Art.White, "seg" + i);
                    Ui.Label(p, tabs[i], 30, WarmSub, new Vector2(sx, segY), new Vector2(400, 56), TextAnchor.MiddleCenter, Fonts.Heavy);
                    Ui.Tap(hit, () => Sprint(layer, ti));
                    if (badges[i] > 0) Dot(hit.transform, new Vector2(196, 24), badges[i]);
                }
            }

            int n = tab == 0 ? Meta.SprintTierNeed.Length : Meta.SprintTasks.Length;
            var order = new List<int>();
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < n; i++)
                {
                    bool taken = tab == 0 ? (S.SprintTier & (1 << i)) != 0 : Meta.SprintTaskTaken(S, i);
                    bool can = tab == 0 ? Meta.CanSprintTier(S, i) : Meta.CanSprintTask(S, i);
                    if ((pass == 0 && can) || (pass == 1 && !can && !taken) || (pass == 2 && taken)) order.Add(i);
                }

            float listTop = top - 332f;
            float listBot = -top + 54f;
            const float step = 146f;
            var content = ScrollList(p, 896f, listTop, listBot, order.Count * step + 14f);
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k];
                var r = TopChild(content, "row" + i, -74f - k * step, new Vector2(880, 134));
                if (tab == 0)
                {
                    int need = Meta.SprintTierNeed[i];
                    var st = (S.SprintTier & (1 << i)) != 0 ? RowState.Taken : Meta.CanSprintTier(S, i) ? RowState.Claim : RowState.Go;
                    ProgressRow(r, 880f, Meta.SprintTierReward(i), $"本轮累计招募 {need} 次", Meta.SprintPulls(S), need, st, () =>
                    {
                        var got = Meta.ClaimSprintTier(S, i);
                        if (got == null) return;
                        Save();
                        Sprint(layer, 0);
                        ShowRewards(layer, "冲刺奖励", new List<Item>(got));
                    }, () => { Close(m); Game.I.Home?.Goto(Act.Recruit); }, layer);
                }
                else
                {
                    var t = Meta.SprintTasks[i];
                    var st = Meta.SprintTaskTaken(S, i) ? RowState.Taken : Meta.CanSprintTask(S, i) ? RowState.Claim : RowState.Go;
                    ProgressRow(r, 880f, new[] { t.Reward }, t.Name, Meta.SprintTaskCount(S, i), t.Need, st, () =>
                    {
                        var got = Meta.ClaimSprintTask(S, i);
                        if (got == null) return;
                        Save();
                        Sprint(layer, 1);
                        ShowRewards(layer, "冲刺任务", new List<Item> { got.Value });
                    }, () => { Close(m); Game.I.Home?.Goto(t.Kind); }, layer);
                }
            }
        }

        static readonly string[] AdChestIcons = { "ic_chest_wood", "ic_chest_silver", "ic_chest_gold", "ic_chest" };

        // ---------------- 每日福利（含每日观影豪礼 1/3/6/10 次宝箱 + 梁山畅玩特权 / 微信畅玩卡适配） ----------------

        public static void Welfare(Transform layer)
        {
            int today = Profile.Today;
            Meta.RollDay(S, today);
            const float ph = 1360f;
            float top = ph * 0.5f;
            Modal(layer, "welfare", "每日福利", new Vector2(940f, ph), out var p, Pal.Gold, 24f);
            WelfareBottomTabs(p, layer, top, 0);

            bool can = Meta.CanWelfare(S, today);
            bool canAd = Meta.CanAdWelfare(S, today);

            // 1. 上半区：梁山每日军需犒赏（左钱袋徽章 + 右标题与 3 格军需奖励，整洁大气）
            Ui.Skin(p, "quest_tray", new Vector2(856f, 276f), new Vector2(0f, 446f), 1f, null, "dailyTray");
            Ui.Box(p, new Vector2(198f, 180f), new Vector2(-288f, 446f), Pal.Gold.A(0.30f), Art.SoftDot);
            Ui.Icon(p, "tab_welfare", 158f, new Vector2(-288f, 448f));

            Ui.Label(p, "梁山每日军需犒赏", 32, WarmTitle, new Vector2(96f, 534f), new Vector2(540f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, canAd ? "今日免费份已领 · 看视频可再领一份" : can ? "每日零点准时刷新 · 免费立领军需" : "今日军需已全部领取 · 明日再来",
                23, canAd ? Pal.Hex("B85C08") : WarmSub, new Vector2(96f, 496f), new Vector2(540f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);
            ItemRow(p, new List<Item>(Meta.WelfareReward(S)), new Vector2(72f, 394f), 104f);

            string btnTxt = can ? "免费领取" : canAd ? "视频再领" : "明日再来";
            Color btnCol = can ? Claim : canAd ? Pal.Green : Pal.Slate;
            var btn = Ui.Btn(p, btnTxt, new Vector2(360f, 88f), new Vector2(0f, 240f), btnCol, () =>
            {
                if (can)
                {
                    var got = Meta.ClaimWelfare(S, today);
                    if (got == null) return;
                    Save();
                    Welfare(layer);
                    ShowRewards(layer, "每日福利", new List<Item>(got));
                    return;
                }
                if (!canAd) { Ui.Toast("今天已经领过了", 200); return; }
                Ads.Show("welfare_double", () =>
                {
                    var got = Meta.ClaimAdWelfare(S, today);
                    if (got == null) return;
                    Save();
                    if (layer != null)
                    {
                        Welfare(layer);
                        ShowRewards(layer, "福利加赠", new List<Item>(got));
                    }
                });
            }, canAd ? 35 : 38, canAd ? "ic_ad" : null);
            if (can) Dot(btn, new Vector2(162f, 34f));

            // 雅致手绘国风鎏金分割线 1
            var div = Ui.Box(p, new Vector2(780f, 20f), new Vector2(0f, 170f), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider");
            div.raycastTarget = false;

            // 2. 中段：每日观影豪礼（1 / 3 / 6 / 10 次里程碑宝箱 · v1.5.8 零广首看破冰礼升级）
            int adCnt = Meta.AdWatchToday(S);
            int adClaimable = Meta.AdBoxBadge(S);
            bool firstAdAvail = Meta.IsDailyFirstAdAvailable(S);
            Ui.Label(p, firstAdAvail ? "每日观影豪礼 · 首看破冰" : "每日观影豪礼", 33, WarmTitle, new Vector2(-176f, 126f), new Vector2(480f, 42f), TextAnchor.MiddleLeft, Fonts.Heavy);
            var cntCap = Ui.Pill(p, new Vector2(246f, 46f), new Vector2(298f, 126f), Ui.PillStyle.Obsidian, "adCntCap");
            cntCap.raycastTarget = false;
            Ui.Outlined(cntCap.transform, $"今日观影 {adCnt} 次", 23, Pal.Hex("FFE9A6"), new Vector2(0, 1), new Vector2(226f, 38f), Pal.Hex("1A2636"), 1.6f);

            string adHintTxt = firstAdAvail
                ? "今日首看 1 次视频即领：万能碎片×3 + 招募令×1 + 50元宝！"
                : Meta.AdBoxProgressHint(S);
            Ui.Label(p, adHintTxt, 23, (adClaimable > 0 || firstAdAvail) ? Pal.Hex("B85C08") : WarmSub,
                new Vector2(0f, 82f), new Vector2(830f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);

            BoxBar(p, -48f, 856f, adCnt, Meta.AdBoxNeed,
                k => (S.AdBox & (1 << k)) != 0,
                k => Meta.CanAdBox(S, k),
                k =>
                {
                    var got = Meta.OpenAdBox(S, k);
                    if (got == null) return;
                    Save();
                    Welfare(layer);
                    ShowRewards(layer, $"观影豪礼 · {Meta.AdBoxNeed[k]} 次宝箱", new List<Item>(got));
                },
                AdChestIcons,
                Meta.AdBoxReward,
                layer,
                "welfare_ad_box",
                "ic_ad",
                "次",
                "今日观影满 {0} 次即可开启领取");

            // 雅致手绘国风鎏金分割线 2
            var div2 = Ui.Box(p, new Vector2(780f, 20f), new Vector2(0f, -174f), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider2");
            div2.raycastTarget = false;

            // 3. 下半区（v1.3.0 C2）：梁山畅玩特权（微信畅玩卡免广告直领无缝适配 · 3/6/10 深度权益梯队）
            int passTier = Meta.PlayPassTier(S);
            Ui.Icon(p, "ic_crown", 36f, new Vector2(-404f, -218f)).raycastTarget = false;
            Ui.Label(p, "梁山畅玩特权 · 微信畅玩卡适配", 29, WarmTitle,
                new Vector2(-100f, -218f), new Vector2(560f, 40f), TextAnchor.MiddleLeft, Fonts.Heavy);

            var helpPill = Ui.Pill(p, new Vector2(174f, 58f), new Vector2(340f, -218f), Ui.PillStyle.Ivory, "playPassHelp");
            Ui.Label(helpPill.transform, "畅玩说明 ?", 21, Pal.Hex("6B4416"), new Vector2(0, 0.5f), new Vector2(148f, 38f), TextAnchor.MiddleCenter, Fonts.Heavy).raycastTarget = false;
            Ui.Tap(helpPill, () => Ui.Hint(helpPill.transform, "梁山畅玩特权与微信畅玩卡",
                "1. 开通微信官方「小游戏畅玩卡」可免看视频直领全部激励奖励，且每次直领均照常累计今日观影进度！\n"
                + "2. 今日累计满 3 / 6 / 10 次观影或直领，自动生效：\n"
                + "   · 青铜畅玩（3次）：今日全天免费 2× 极速\n"
                + "   · 白银畅玩（6次）：今日全天吴用智囊托管\n"
                + "   · 黄金畅玩（10次）：今日免插屏 + 巡山扫荡+2次\n"
                + "3. 全部特权达档即生效，无需手动领取，每日零点重置。"), helpPill.transform);

            var tierStyles = new[] { Ui.PillStyle.Jade, Ui.PillStyle.Azure, Ui.PillStyle.Gold };
            var tierIcons = new[] { "ic_speed_2x", "hero_wuyong", "ic_crown" };
            var tierShort = new[] { "全天 2× 极速", "全天吴用托管", "免插屏+2扫荡" };
            for (int i = 0; i < 3; i++)
            {
                int need = Meta.PlayPassNeeds[i];
                bool unlocked = passTier >= i + 1;
                var card = Ui.Rect(p, "playPassCard" + i);
                card.sizeDelta = new Vector2(272f, 192f);
                card.anchoredPosition = new Vector2((i - 1) * 290f, -354f);
                Ui.Skin(card, unlocked ? "row_claim" : "row", new Vector2(272f, 192f), Vector2.zero, 0.85f, null, "bg").raycastTarget = false;

                var topPill = Ui.Pill(card, new Vector2(228f, 40f), new Vector2(0f, 58f), unlocked ? tierStyles[i] : Ui.PillStyle.Obsidian, "tierTag");
                topPill.raycastTarget = false;
                Ui.Outlined(topPill.transform, $"{need}次 · {Meta.PlayPassTierNames[i]}", 20, unlocked ? Pal.Hex("FFFBE0") : Pal.Hex("DCE8F4"),
                    new Vector2(0, 1), new Vector2(204f, 34f), Pal.Hex("141C28"), 1.6f).raycastTarget = false;

                Ui.Icon(card, tierIcons[i], i == 1 ? 66f : 44f, new Vector2(-88f, i == 1 ? 1f : -2f)).raycastTarget = false;
                var benLbl = Ui.Label(card, tierShort[i], 22, WarmTitle, new Vector2(28f, -2f), new Vector2(174f, 38f), TextAnchor.MiddleCenter, Fonts.Heavy);
                benLbl.raycastTarget = false;

                var stPill = Ui.Pill(card, new Vector2(216f, 38f), new Vector2(0f, -62f), unlocked ? tierStyles[i] : Ui.PillStyle.Ivory, "stateTag");
                stPill.raycastTarget = false;
                if (unlocked)
                    Ui.Outlined(stPill.transform, "✓ 今日已生效", 20, Pal.Hex("FFFBE0"), new Vector2(0, 1), new Vector2(190f, 32f), Pal.Hex("10221A"), 1.6f).raycastTarget = false;
                else
                    Ui.Label(stPill.transform, $"再看 {Mathf.Max(0, need - adCnt)} 次解锁", 19, Pal.Hex("6B563E"), new Vector2(0, 0.5f), new Vector2(190f, 32f), TextAnchor.MiddleCenter, Fonts.Heavy).raycastTarget = false;
            }

            Ui.Label(p, "任意观影或微信畅玩卡免广告直领均可累计 · 达档自动生效 · 零点刷新", 20, WarmSub,
                new Vector2(0f, -476f), new Vector2(840f, 32f), TextAnchor.MiddleCenter, Fonts.Heavy);

            // 4. 底部直达条（v1.5.8 Wave A）：14 日纯 IAA「聚义战令」双轨入口（零内购合规 · 3次观影解锁进阶领传说碎片×20）
            int bpLv = Meta.PassLevel(S);
            int bpDays = Meta.PassDaysLeft(S, today);
            int bpBadge = Meta.PassBadge(S);
            bool bpAdv = Meta.IsPassAdvUnlocked(S);
            var bpCard = Ui.Rect(p, "battlePassEntry");
            bpCard.sizeDelta = new Vector2(856f, 126f);
            bpCard.anchoredPosition = new Vector2(0f, -568f);
            Ui.Skin(bpCard, bpBadge > 0 ? "row_claim" : "gacha_dock_gold", new Vector2(856f, 126f), Vector2.zero, 0.85f, null, "bg").raycastTarget = false;

            Ui.Icon(bpCard, "ic_crown", 76f, new Vector2(-366f, 0f)).raycastTarget = false;
            Color bpTitleCol = bpBadge > 0 ? WarmTitle : Pal.Hex("FFE99C");
            Color bpSubCol = bpBadge > 0 ? Pal.Hex("8A4A10") : Pal.Hex("D6E6F4");
            Ui.Label(bpCard, $"14 日聚义战令 · Lv.{bpLv}/{Meta.PassMaxLv}（剩 {bpDays} 天）", 27, bpTitleCol,
                new Vector2(-46f, 22f), new Vector2(520f, 38f), TextAnchor.MiddleLeft, Fonts.Heavy).raycastTarget = false;
            string bpSub = bpAdv
                ? "进阶已生效 · 满级领万能碎片×20 + 200元宝"
                : $"看视频 3 次解锁进阶（已看 {Mathf.Min(Meta.PassAdvNeedAds, S.PassAdCount)}/3）";
            var bpSubLbl = Ui.Label(bpCard, bpSub, 22, bpSubCol,
                new Vector2(-46f, -22f), new Vector2(520f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy);
            bpSubLbl.raycastTarget = false;

            var bpBtn = Ui.Btn(bpCard, bpBadge > 0 ? $"领取 ({bpBadge})" : "查看战令", new Vector2(210f, 76f), new Vector2(302f, 0f),
                bpBadge > 0 ? Claim : Pal.Gold, () =>
                {
                    CloseIfOpen(layer, "welfare");
                    BattlePass(layer);
                }, 28, null, Pal.Hex("4D2404"));
            if (bpBadge > 0) Dot(bpBtn, new Vector2(92f, 30f));
        }

        // ---------------- 微信下拉 / 我的小程序复访特权礼（V9-1，全手绘九宫格旗舰级工艺） ----------------

        public static void RevisitGift(Transform layer)
        {
            int today = Profile.Today;
            Meta.RollDay(S, today);
            bool fromShortcut = WxProfile.IsFromRevisitShortcut;
            bool claimed = Meta.RevisitClaimedToday(S, today);
            bool canClaim = Meta.CanClaimRevisit(S, today, fromShortcut);
            bool firstTime = S.RevisitCount <= 0;

            const float ph = 1010f;
            float top = ph * 0.5f;
            var m = Modal(layer, "revisit", "下拉复访礼", new Vector2(940f, ph), out var p, Pal.Gold, 24f);
            WelfareBottomTabs(p, layer, top, 2);

            // 1. 顶部宋风鎏金深蓝展示台（100% 手绘 gacha_dock_gold + 精绘 3D 荣誉勋章 ic_medal + 金属状态胶囊 h_capsule）
            var stage = Ui.Rect(p, "revisitStage");
            stage.sizeDelta = new Vector2(856f, 232f);
            stage.anchoredPosition = new Vector2(0f, 300f);
            Ui.Skin(stage, "gacha_dock_gold", new Vector2(856f, 232f), Vector2.zero, 0.85f, null, "stageBg").raycastTarget = false;

            var halo = Ui.Icon(stage, "ui/fx_halo_ring", 204f, new Vector2(-296f, 0f), "halo");
            halo.color = Pal.Gold.A(canClaim ? 0.62f : 0.42f);
            halo.raycastTarget = false;
            var medal = Ui.Icon(stage, "ic_medal", 148f, new Vector2(-296f, 2f), "medal");
            medal.raycastTarget = false;
            if (canClaim)
                Tween.Run(medal, 999f, t => { if (medal) medal.rectTransform.anchoredPosition = new Vector2(-296f, 2f + 4f * Mathf.Sin(t * 999f * 3.6f)); });

            Ui.Outlined(stage, firstTime ? "微信下拉 · 首日豪礼" : "微信下拉 · 每日军需",
                39, Pal.Hex("FFE99C"), new Vector2(92f, 54f), new Vector2(548f, 52f), Pal.Hex("241206"), 2.2f, TextAnchor.MiddleLeft);
            Ui.Label(stage, firstTime
                    ? "首次下拉即领 · 100元宝 + 2招募令 + 20体力"
                    : "每日下拉重返 · 立领 60元宝 + 20体力",
                23, Pal.Hex("D2E2F2"), new Vector2(92f, 2f), new Vector2(548f, 36f), TextAnchor.MiddleLeft, Fonts.Heavy).raycastTarget = false;

            var statusCap = Ui.Skin(stage, "h_capsule", new Vector2(448f, 44f), new Vector2(42f, -56f), -1f, null, "statusCap");
            statusCap.raycastTarget = false;
            string statusText = claimed
                ? "今日复访礼已领 · 明日下拉继续领"
                : fromShortcut
                    ? "已识别微信下拉入口 · 立即领奖"
                    : "当前非下拉进入 · 按下方两步操作";
            Color statusCol = claimed ? Pal.Hex("B8C8D8") : fromShortcut ? Pal.Hex("98FFB4") : Pal.Hex("FFE699");
            Ui.Outlined(statusCap.transform, statusText, 22, statusCol, new Vector2(0f, 1f), new Vector2(432f, 38f), Pal.Hex("121E2C"), 1.5f);

            // 2. 中段两张手绘羊皮纸步骤横条（复用全游统一 row 九宫格皮肤 + 篆风壹/贰玉印方格）
            BuildRevisitStepCard(p, 108f, "slot_orange", "壹",
                "点右上角「···」→ 添加到「我的小程序」",
                "常驻微信顶部收藏栏，告别翻找，次日一点秒回梁山");
            BuildRevisitStepCard(p, -18f, "slot_blue", "贰",
                "微信聊天界面下拉 → 点《宋江别慌张》进入",
                "系统自动识别下拉复访身份，回到本页即可一键免费领奖");

            // 3. 手绘国风分割线 + 今日复访奖励阵列
            var div = Ui.Box(p, new Vector2(740f, 22f), new Vector2(0f, -96f), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider");
            div.raycastTarget = false;

            Ui.Label(p, firstTime ? "首次复访专属礼" : "今日复访军需礼", 25, Pal.Hex("8A4E16"),
                new Vector2(0f, -128f), new Vector2(480f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
            ItemRow(p, new List<Item>(Meta.RevisitReward(S)), new Vector2(0f, -214f), 104f, true);

            // 4. 唯一全宽主焦行动钮（可领态鎏金高亮 + 红点 / 非入口态青瓷温润 / 已领态沉稳灰）
            string ctaText = canClaim ? "立即领取复访礼" : claimed ? "今日已领 · 明日再来" : "知道了 · 稍后下拉进入";
            Color ctaCol = canClaim ? Claim : claimed ? Pal.Slate : Pal.Teal;
            Color? ctaInk = canClaim ? (Color?)Pal.Hex("542F06") : null;
            var cta = Ui.Btn(p, ctaText, new Vector2(520f, 96f), new Vector2(0f, -364f), ctaCol, () =>
            {
                if (canClaim)
                {
                    var got = Meta.ClaimRevisit(S, Profile.Today, fromShortcut);
                    if (got == null) return;
                    Save();
                    RevisitGift(layer);
                    ShowRewards(layer, "下拉复访礼", new List<Item>(got));
                    return;
                }
                if (claimed)
                {
                    Ui.Toast("今日复访礼已领，明日下拉再领 60 元宝 + 20 体力！", 220f);
                    return;
                }
                Close(m);
                Ui.Toast("从微信聊天界面下拉点《宋江别慌张》进入即可立领！", 240f);
            }, canClaim ? 38 : 34, null, ctaInk);
            if (canClaim) Dot(cta, new Vector2(244f, 38f));

            Ui.Label(p, "每日零点刷新 · 支持微信下拉 / 我的小程序 / 桌面图标入口", 21, WarmSub,
                new Vector2(0f, -442f), new Vector2(830f, 32f), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        static void BuildRevisitStepCard(Transform p, float y, string slotSkin, string numSeal, string title, string sub)
        {
            const float w = 856f, h = 112f;
            var r = Ui.Rect(p, "step_" + numSeal);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(w, h);
            Ui.Skin(r, "row", new Vector2(w, h), Vector2.zero, 1f, null, "card").raycastTarget = false;

            Slot(r, slotSkin, 76f, new Vector2(-w * 0.5f + 62f, 0f));
            Ui.Outlined(r, numSeal, 34, Pal.Hex("FFF6D8"), new Vector2(-w * 0.5f + 62f, 2f), new Vector2(72f, 52f), Pal.Hex("3B220B"), 2.0f);

            const float textLeft = -w * 0.5f + 122f;
            const float textW = w - 152f;
            Fit(Ui.Label(r, title, 28, WarmTitle, new Vector2(textLeft + textW * 0.5f, 20f), new Vector2(textW, 40f), TextAnchor.MiddleLeft, Fonts.Heavy), 22);
            Fit(Ui.Label(r, sub, 22, WarmSub, new Vector2(textLeft + textW * 0.5f, -20f), new Vector2(textW, 34f), TextAnchor.MiddleLeft, Fonts.Heavy), 18);
        }

        // ---------------- 七日迎新直领弹框（v1.0.12 P0-3：首日通 L2 领免费十连 / 次日回流直领武松！） ----------------

        public static void LoginWelcome(Transform layer, int qaForceDay = 0)
        {
            int today = Profile.Today;
            int claimDay = qaForceDay > 0 ? qaForceDay : Meta.NextClaimableLoginGiftDay(S, today);
            if (claimDay <= 0) return;

            bool isDay1TenPull = claimDay == 1;
            var rewards = Meta.LoginGiftRewards(claimDay);
            var m = Modal(layer, "login_welcome", isDay1TenPull ? "首日十连礼" : $"第{claimDay}天迎新礼",
                new Vector2(780f, 760f), out var p, Pal.Gold, 12f);

            // 1. 顶部宋风鎏金深蓝展示台
            var stage = Ui.Rect(p, "welcomeStage");
            stage.sizeDelta = new Vector2(696f, 224f);
            stage.anchoredPosition = new Vector2(0f, 188f);
            Ui.Skin(stage, "gacha_dock_gold", new Vector2(696f, 224f), Vector2.zero, 0.82f, null, "stageBg").raycastTarget = false;

            var halo = Ui.Icon(stage, "ui/fx_halo_ring", 198f, new Vector2(-216f, 0f), "halo");
            halo.color = Pal.Gold.A(0.52f);
            halo.raycastTarget = false;

            HeroId? featuredHero = null;
            foreach (var it in rewards) if (it.Cur == Cur.Shard) { featuredHero = it.Hero; break; }
            if (featuredHero.HasValue)
            {
                var hd = Defs.Hero(featuredHero.Value);
                var frames = Art.Frames(hd.Art);
                var hImg = Ui.Icon(stage, hd.Art, 168f, new Vector2(-216f, -4f), "heroIcon");
                if (frames != null && frames.Length > 0) hImg.sprite = frames[0];
                hImg.raycastTarget = false;
            }
            else
            {
                var drum = Ui.Icon(stage, isDay1TenPull ? "ic_token" : "ic_chest_gold", 142f, new Vector2(-216f, 2f), "giftIcon");
                drum.raycastTarget = false;
            }

            Ui.Outlined(stage, isDay1TenPull ? "恭喜破敌 · 赠免费十连" : $"欢迎归来 · 第 {claimDay} 天直领",
                36, Pal.Hex("FFE99C"), new Vector2(96f, 56f), new Vector2(446f, 48f), Pal.Hex("241206"), 2.2f, TextAnchor.MiddleLeft);
            var subWel = Ui.Label(stage, isDay1TenPull
                    ? "立领 10 枚招募令 · 首日十连必出传说"
                    : "无条件登录即领 · 七日再领传说关胜",
                21, Pal.Hex("D2E2F2"), new Vector2(96f, 4f), new Vector2(446f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);
            subWel.raycastTarget = false;
            Fit(subWel, 17);

            var cap = Ui.Skin(stage, "h_capsule", new Vector2(436f, 44f), new Vector2(90f, -52f), -1f, null, "tipCap");
            cap.raycastTarget = false;
            string capTxt = claimDay < Meta.LoginGiftDays
                ? $"次日第 {claimDay + 1} 天预告：{Meta.LoginGiftTitle(claimDay + 1)}"
                : "七日终极大奖已就位 · 关胜即刻入伙！";
            Fit(Ui.Outlined(cap.transform, capTxt, 20, Pal.Hex("98FFB4"),
                new Vector2(0f, 1f), new Vector2(418f, 36f), Pal.Hex("121E2C"), 1.5f), 16);

            // 2. 分割线 + 实发奖励陈列
            var div = Ui.Box(p, new Vector2(620f, 22f), new Vector2(0f, 44f), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider");
            div.raycastTarget = false;

            Ui.Label(p, Meta.LoginGiftTitle(claimDay), 26, Pal.Hex("8A4E16"),
                new Vector2(0f, 8f), new Vector2(560f, 36f), TextAnchor.MiddleCenter, Fonts.Heavy);
            ItemRow(p, new List<Item>(rewards), new Vector2(0f, -92f), 120f, true);

            // 3. 金色主行动钮
            string ctaText = isDay1TenPull ? "领 10 令 · 立刻去十连" : "立即免费领取";
            var cta = Ui.Btn(p, ctaText, new Vector2(520f, 102f), new Vector2(0f, -244f), Pal.Gold, () =>
            {
                var got = Meta.ClaimLoginGift(S, claimDay, today, out var unlock);
                Close(m);
                if (got == null) return;
                Save();
                Sfx.Play(Snd.Reward, 0.92f);
                if (isDay1TenPull)
                {
                    var home = Game.I?.Home;
                    if (home != null) home.SetShopSubTab(0);
                    Ui.Toast("已领 10 招募令！点下方【十连招募】首十连必出传说好汉！", 260);
                    return;
                }
                if (got.Length > 0 || unlock.HasValue)
                {
                    Action afterUnlock = null;
                    if (unlock.HasValue && Array.IndexOf(S.Lineup, (int)unlock.Value) < 0)
                    {
                        var uh = unlock.Value;
                        afterUnlock = () =>
                        {
                            if (layer == null) return;
                            HeroDetail(layer, uh);
                            Ui.Toast($"获得猛将【{Defs.Hero(uh).Name}】！点击下方【上阵】立刻出战！", 260);
                        };
                    }
                    ShowRewards(layer, Meta.LoginGiftTitle(claimDay), new List<Item>(got), unlock, afterUnlock);
                }
            }, 38, null, Pal.Hex("542F06"));
            Dot(cta, new Vector2(242f, 40f));
            Tween.Pop(cta, 0.24f, 0.08f);

            string botTip = isDay1TenPull
                ? "明日登录再白拿史诗猛将【武松】+ 5 招募令，记得回来领！"
                : "完整七日登录礼与积分宝箱均可随时在主城「七日」查看";
            Ui.Label(p, botTip, 21, WarmSub,
                new Vector2(0f, -326f), new Vector2(690f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        // ---------------- 明日登录大奖预告卡（v1.0.12 P0-3：首日通第 2 关回城轻弹一次，直指次日白拿武松 + 5令 + 下拉100元宝） ----------------

        public static void TomorrowPreview(Transform layer)
        {
            Meta.MarkTomorrowPreviewShown(S, Profile.Today);
            Save();

            var hd = Defs.Hero(Meta.LoginDay2Hero);
            var m = Modal(layer, "tomorrow_preview", "明日豪礼", new Vector2(780f, 760f), out var p, Pal.Gold, 12f);

            // 1. 顶部宋风鎏金深蓝展示台（展示明日无条件直领的史诗猛将【武松】立绘！）
            var stage = Ui.Rect(p, "tomorrowStage");
            stage.sizeDelta = new Vector2(696f, 224f);
            stage.anchoredPosition = new Vector2(0f, 188f);
            Ui.Skin(stage, "gacha_dock_gold", new Vector2(696f, 224f), Vector2.zero, 0.82f, null, "stageBg").raycastTarget = false;

            var halo = Ui.Icon(stage, "ui/fx_halo_ring", 198f, new Vector2(-216f, 0f), "halo");
            halo.color = Pal.Gold.A(0.54f);
            halo.raycastTarget = false;
            var frames = Art.Frames(hd.Art);
            var heroImg = Ui.Icon(stage, hd.Art, 168f, new Vector2(-216f, -4f), "heroArt");
            if (frames != null && frames.Length > 0) heroImg.sprite = frames[0];
            heroImg.raycastTarget = false;
            Tween.Run(heroImg, 999f, t => { if (heroImg) heroImg.rectTransform.anchoredPosition = new Vector2(-216f, -4f + 4.5f * Mathf.Sin(t * 999f * 3.4f)); });

            Ui.Outlined(stage, $"明日登录 · 直领史诗{hd.Name}", 36, Pal.Hex("FFE99C"),
                new Vector2(96f, 56f), new Vector2(446f, 48f), Pal.Hex("241206"), 2.2f, TextAnchor.MiddleLeft);
            var subTom = Ui.Label(stage, "免任务白拿猛将 · 附赠 5 令 + 挂机 2.5×", 21, Pal.Hex("D2E2F2"),
                new Vector2(96f, 4f), new Vector2(446f, 34f), TextAnchor.MiddleLeft, Fonts.Heavy);
            subTom.raycastTarget = false;
            Fit(subTom, 17);

            var tipCap = Ui.Skin(stage, "h_capsule", new Vector2(432f, 44f), new Vector2(90f, -52f), -1f, null, "tipCap");
            tipCap.raycastTarget = false;
            Ui.Outlined(tipCap.transform, "微信下拉进入 · 额外加赠 100 元宝", 21, Pal.Hex("98FFB4"),
                new Vector2(0f, 1f), new Vector2(414f, 36f), Pal.Hex("121E2C"), 1.5f);

            // 2. 手绘分割线 + 真实次日保底奖励阵列
            var div = Ui.Box(p, new Vector2(620f, 22f), new Vector2(0f, 44f), Color.white.A(0.88f), Art.Img("ui/codex_divider"), "divider");
            div.raycastTarget = false;

            Ui.Label(p, "明日上线即可无条件领取", 25, Pal.Hex("8A4E16"),
                new Vector2(0f, 8f), new Vector2(460f, 34f), TextAnchor.MiddleCenter, Fonts.Heavy);
            ItemRow(p, new List<Item>(Meta.TomorrowPreviewRewards()), new Vector2(0f, -90f), 118f, true);

            // 3. 唯一全宽金色行动钮 + 可点直达「添加到我的小程序」复访礼攻略
            var cta = Ui.Btn(p, "明日必来领武松", new Vector2(520f, 100f), new Vector2(0f, -242f), Pal.Gold, () => Close(m), 38, null, Pal.Hex("542F06"));
            Tween.Pop(cta, 0.24f, 0.08f);

            var revisitLink = Ui.Label(p, "点此查看「添加我的小程序」多领 100 元宝攻略 ›", 22, Pal.Hex("226C9A"),
                new Vector2(0f, -324f), new Vector2(660f, 42f), TextAnchor.MiddleCenter, Fonts.Heavy);
            revisitLink.raycastTarget = true;
            Ui.Tap(revisitLink, () =>
            {
                Close(m);
                RevisitGift(layer);
            }, null, false);
        }
    }
}
