using System;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Liangshan
{
    public static partial class MetaUi
    {
        // 全游统一五阶品质映射：0=普通(玄铁银灰) 1=稀有(霁海晶蓝) 2=史诗(紫微星辉) 3=传说(替天鎏金) 4=绝世(赤焰神品)
        public static Color TotemRarityColor(int r) => QualColor(r);

        public static Color TotemTileBg(int r) => Color.Lerp(QualColor(r), Color.white, 0.35f);

        public static Color TotemTileRim(int r) => QualInk(r);

        public static string TotemSlot(int r) => QualSlot(r);

        /// <summary>对标参考图4「熊王图腾·皇冠」双栏对照浮层：左卡洗炼/镶嵌，右列展示该部位 4 个镶嵌槽实时状态。</summary>
        public static void TotemDetail(Transform layer, int totemId, Action changed = null)
        {
            var t = Meta.FindTotem(S, totemId);
            if (t == null) return;
            var old = layer.Find("pop_totem");
            if (old) Object.DestroyImmediate(old.gameObject);

            var root = Ui.Rect(layer, "pop_totem");
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            var dim = Ui.Fill(root, new Color(0.02f, 0.05f, 0.1f, 0.56f), true, "dim");
            Ui.Tap(dim.GetComponent<Image>(), () => { if (root) Object.Destroy(root.gameObject); }, null, false);

            var wrap = Ui.Rect(root, "wrap");
            wrap.sizeDelta = new Vector2(1000, 560);
            wrap.anchoredPosition = new Vector2(0, 140);

            // ---------- 左侧：图腾主卡 ----------
            const float lw = 486f, lh = 532f;
            var left = Ui.Rect(wrap, "left");
            left.sizeDelta = new Vector2(lw, lh);
            left.anchoredPosition = new Vector2(-248, 0);
            var rc = QualBanner(t.Rarity);
            var rStroke = QualStroke(t.Rarity);
            Ui.Box(left, new Vector2(lw + 10, lh + 10), new Vector2(0, -8), new Color(0, 0, 0, 0.35f), Art.Rounded);
            var lface = Ui.Box(left, new Vector2(lw, lh), Vector2.zero, Pal.Hex("FAF8F2"), Art.Rounded);
            lface.raycastTarget = true;
            Ui.Box(left, new Vector2(lw, 156), new Vector2(0, lh * 0.5f - 78), rc, Art.Rounded);
            Ui.Box(left, new Vector2(lw, 32), new Vector2(0, lh * 0.5f - 140), rc, Art.White);
            Ui.Box(left, new Vector2(lw - 6, lh - 158), new Vector2(0, -78), Pal.Hex("F8F6F0"), Art.Rounded);
            Ui.Box(left, new Vector2(lw - 6, 24), new Vector2(0, lh * 0.5f - 166), Pal.Hex("F8F6F0"), Art.White);
            Ui.Box(left, new Vector2(lw - 6, 3), new Vector2(0, lh * 0.5f - 156), QualGlow(t.Rarity).A(0.75f), Art.White);

            // 兽首大图标（嵌于对应品质雕花方框内）+ 品质角标
            Slot(left, TotemSlot(t.Rarity), 116, new Vector2(-156, lh * 0.5f - 74));
            Ui.Icon(left, Meta.TotemIcon(t), 84, new Vector2(-156, lh * 0.5f - 72));
            var rTag = Ui.Box(left, new Vector2(96, 34), new Vector2(-156, lh * 0.5f - 132), rStroke.A(0.88f), Art.Pill);
            Ui.Outlined(rTag.transform, Meta.TotemRarityNames[t.Rarity], 22, QualGlow(t.Rarity), new Vector2(0, 1), new Vector2(96, 34), Pal.Ink, 1.4f);

            Ui.Outlined(left, Meta.TotemFullName(t), 33, Color.white, new Vector2(44, lh * 0.5f - 48), new Vector2(280, 46), rStroke, 2.2f, TextAnchor.MiddleLeft);

            // 锁头按钮
            var lockBg = Ui.Box(left, new Vector2(54, 54), new Vector2(lw * 0.5f - 42, lh * 0.5f - 48), new Color(0, 0, 0, 0.22f), Art.Circle, "lock");
            var lockIc = Ui.Icon(lockBg.transform, "ic_lock", 38, Vector2.zero);
            lockIc.color = t.Locked ? Pal.Gold : new Color(1, 1, 1, 0.45f);
            Ui.Tap(lockBg, () =>
            {
                t.Locked = !t.Locked;
                Save();
                TotemDetail(layer, totemId, changed);
                changed?.Invoke();
            });

            // 部位 + 基础攻击条
            var subBar = new Vector2(46, lh * 0.5f - 104);
            Ui.Box(left, new Vector2(276, 40), subBar, new Color(0, 0, 0, 0.22f), Art.Pill);
            Ui.Icon(left, Meta.Equips[t.Slot].Icon, 32, subBar + new Vector2(-112, 0));
            Ui.Outlined(left, $"{Meta.Equips[t.Slot].Name}    攻击 +{Meta.TotemAtk(t)}", 24, Color.white, subBar + new Vector2(14, 1), new Vector2(236, 38), Pal.Ink, 1.5f, TextAnchor.MiddleLeft);

            // 图腾效果内框
            Ui.Box(left, new Vector2(lw - 44, 212), new Vector2(0, -20), Pal.Hex("ECEAE2"), Art.RoundedSmall);
            Ui.Label(left, "图腾效果", 25, Pal.Hex("7C7870"), new Vector2(0, 56), new Vector2(200, 34), TextAnchor.MiddleCenter, Fonts.Heavy);
            Ui.Label(left, $"◆  <b>{Meta.TotemEffectText(t, true)}</b>", 30, Pal.Hex("2B343E"), new Vector2(0, -14), new Vector2(lw - 84, 100), TextAnchor.MiddleLeft, Fonts.Heavy);
            if (t.Rarity >= 2)
            {
                int rCost = Meta.RefineStoneCost(t.Rarity);
                Ui.Icon(left, "ic_refine", 32, new Vector2(-90, -96));
                Ui.Label(left, $"洗炼消耗：{S.RefineStones}/{rCost}", 22, S.RefineStones >= rCost ? Pal.Hex("6E6A60") : Pal.Hex("D04840"),
                    new Vector2(26, -96), new Vector2(220, 32), TextAnchor.MiddleLeft, Fonts.Heavy);
            }
            else
            {
                Ui.Label(left, "史诗及以上品质可洗炼词条", 22, Pal.Hex("8A867C"), new Vector2(0, -96), new Vector2(360, 32), TextAnchor.MiddleCenter, Fonts.Heavy);
            }

            // 底部双按钮：洗炼（暖金） + 镶嵌/卸下（青翠）
            bool canRef = Meta.CanRefineTotem(S, t);
            Ui.Btn(left, "洗炼", new Vector2(196, 88), new Vector2(-112, -lh * 0.5f + 66), canRef ? Pal.Gold : Pal.Slate, () =>
            {
                if (t.Rarity < 2) { Ui.Toast("史诗及以上品质图腾才可洗炼", 200); return; }
                if (t.Locked) { Ui.Toast("请先解锁右上角锁头再洗炼", 200); return; }
                float before = Meta.TeamPower(S);
                if (!Meta.RefineTotem(S, t.Id, new Rng(Environment.TickCount)))
                {
                    Sfx.Play(Snd.Deny);
                    Ui.Toast("洗炼石不足：可在集市、活跃宝箱获取", 200);
                    return;
                }
                Save();
                Sfx.Play(Snd.Merge, 0.85f);
                TotemDetail(layer, t.Id, changed);
                changed?.Invoke();
                float after = Meta.TeamPower(S);
                if (Mathf.Abs(after - before) >= 1f) MetaFx.StatUp(layer, "战力", before, after);
            }, 36);

            bool equipped = Meta.IsTotemEquipped(S, t.Id);
            Ui.Btn(left, equipped ? "卸下" : "镶嵌", new Vector2(196, 88), new Vector2(112, -lh * 0.5f + 66), equipped ? Pal.Orange : Pal.Teal, () =>
            {
                float before = Meta.TeamPower(S);
                Meta.ToggleInlayTotem(S, t.Id);
                Save();
                Sfx.Play(Snd.Unlock, 0.75f);
                TotemDetail(layer, t.Id, changed);
                changed?.Invoke();
                float after = Meta.TeamPower(S);
                if (after > before) MetaFx.StatUp(layer, "战力", before, after);
            }, 36);

            // ---------- 右侧：该部位 4 个镶嵌槽 ----------
            int baseIdx = t.Slot * Meta.TotemSocketsPerSlot;
            for (int k = 0; k < Meta.TotemSocketsPerSlot; k++)
            {
                var row = Ui.Rect(wrap, "sock" + k);
                const float rw = 476f, rh = 120f;
                row.sizeDelta = new Vector2(rw, rh);
                row.anchoredPosition = new Vector2(254, 198 - k * 132);
                bool open = Meta.TotemSocketOpen(S, k);
                int eqId = open ? S.TotemEquipped[baseIdx + k] : 0;
                var eqT = eqId > 0 ? Meta.FindTotem(S, eqId) : null;
                bool isSelf = eqT != null && eqT.Id == t.Id;

                Ui.Box(row, new Vector2(rw + 6, rh + 6), new Vector2(0, -4), new Color(0, 0, 0, 0.25f), Art.RoundedSmall);
                var rbg = Ui.Box(row, new Vector2(rw, rh), Vector2.zero,
                    !open ? Pal.Hex("D2CFC6") : isSelf ? Pal.Hex("FBE8A6") : Pal.Hex("FAF8F2"), Art.RoundedSmall);
                rbg.raycastTarget = true;
                if (isSelf)
                {
                    Ui.Box(row, new Vector2(rw - 8, rh - 8), Vector2.zero, Pal.Hex("E2A828"), Art.RoundedSmall);
                    Ui.Box(row, new Vector2(rw - 14, rh - 14), Vector2.zero, Pal.Hex("FFF9EA"), Art.RoundedSmall);
                }

                if (!open)
                {
                    Ui.Box(row, new Vector2(64, 64), new Vector2(-176, 0), Pal.Hex("BCB8AE"), Art.Hex6);
                    Ui.Label(row, $"通关主线第 <color=#C84032>{Meta.TotemSocketUnlockCleared[k]}</color> 关解锁", 26, Pal.Hex("6A665E"),
                        new Vector2(28, 0), new Vector2(340, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else if (eqT != null)
                {
                    Slot(row, TotemSlot(eqT.Rarity), 88, new Vector2(-176, 0));
                    Ui.Icon(row, Meta.TotemIcon(eqT), 70, new Vector2(-176, 2));
                    Ui.Label(row, Meta.TotemEffectText(eqT, true), 26, Pal.Hex("2B343E"),
                        new Vector2(36, 12), new Vector2(326, 64), TextAnchor.MiddleLeft, Fonts.Heavy);
                    Ui.Label(row, $"{Meta.TotemRarityNames[eqT.Rarity]} · 攻击 +{Meta.TotemAtk(eqT)}", 21, QualInk(eqT.Rarity),
                        new Vector2(36, -32), new Vector2(326, 30), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
                else
                {
                    Ui.Box(row, new Vector2(74, 74), new Vector2(-176, 0), Pal.Hex("E5E2D8"), Art.RoundedSmall);
                    Ui.Label(row, "+", 44, Pal.Hex("9E9A90"), new Vector2(-176, 2), new Vector2(74, 74), TextAnchor.MiddleCenter, Fonts.Heavy);
                    Ui.Label(row, $"{Meta.Equips[t.Slot].Name} 空镶嵌槽 · 可镶嵌", 26, Pal.Hex("7C7870"),
                        new Vector2(32, 0), new Vector2(330, 50), TextAnchor.MiddleLeft, Fonts.Heavy);
                }
            }

            root.SetAsLastSibling();
            Tween.Pop(wrap, 0.2f);
        }

        // ---------------- 天罡战氅（寨主披风） ----------------

        public static void Cloak(Transform layer, Action changed = null)
        {
            Modal(layer, "cloak", "天罡战氅", new Vector2(880, 960), out var p, Pal.Hex("2C6E9E"));
            int lv = S.CloakLv;
            Ui.Skin(p, "dark", new Vector2(800, 340), new Vector2(0, 210), 1f);
            Ui.Box(p, new Vector2(300, 300), new Vector2(-210, 210), Pal.Azure.A(0.42f), Art.SoftDot);
            var ic = Ui.Icon(p, "eq_cloak", 240, new Vector2(-210, 214));
            Tween.Run(ic, 999f, k => ic.rectTransform.anchoredPosition = new Vector2(-210, 214 + 5f * Mathf.Sin(k * 999f * 2.2f)));

            Ui.Outlined(p, lv > 0 ? $"天罡白裘氅 · Lv.{lv}/{Meta.CloakMax}" : "天罡白裘氅 · 未织造", 36, Pal.Champagne,
                new Vector2(140, 290), new Vector2(440, 50), Pal.Ink, 2.2f, TextAnchor.MiddleLeft);
            Ui.Label(p, $"当前加成：\n寨墙生命 <color=#7CE898>+{Meta.CloakWallBonus(lv) * 100:0}%</color>\n全军最终伤害 <color=#7CE898>+{Meta.CloakDmgBonus(lv) * 100:0}%</color>",
                28, Pal.Cream, new Vector2(140, 175), new Vector2(430, 140), TextAnchor.MiddleLeft, Fonts.Heavy);

            if (lv < Meta.CloakMax)
            {
                Ui.Label(p, $"下一阶：寨墙生命 <color=#1E9438>+{Meta.CloakWallBonus(lv + 1) * 100:0}%</color> · 全军伤害 <color=#1E9438>+{Meta.CloakDmgBonus(lv + 1) * 100:0}%</color>",
                    28, Pal.Ink, new Vector2(0, -20), new Vector2(780, 50), TextAnchor.MiddleCenter, Fonts.Heavy);
                int sc = Meta.CloakSilkCost(lv), cc = Meta.CloakCopperCost(lv);
                Ui.Icon(p, "ic_silk", 64, new Vector2(-250, -130));
                Ui.Label(p, $"{Ui.Num(S.Silk)}/{sc}", 30, S.Silk >= sc ? Pal.GreenDeep : Pal.Hex("D04848"), new Vector2(-120, -130), new Vector2(200, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Icon(p, "ic_coins", 64, new Vector2(90, -130));
                Ui.Label(p, $"{Ui.Num(S.Copper)}/{Ui.Num(cc)}", 30, S.Copper >= cc ? Pal.GreenDeep : Pal.Hex("D04848"), new Vector2(230, -130), new Vector2(220, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
                bool can = Meta.CanCloakUp(S);
                Ui.Btn(p, lv == 0 ? "织造披风" : "升阶披风", new Vector2(360, 118), new Vector2(0, -290), can ? Pal.Gold : Pal.Slate, () =>
                {
                    float before = Meta.TeamPower(S);
                    if (!Meta.UpgradeCloak(S))
                    {
                        Sfx.Play(Snd.Deny);
                        Ui.Toast(S.Silk < sc ? "锦缎不足：关卡宝箱、巡山、集市获取" : "铜钱不足", 200);
                        return;
                    }
                    Save();
                    Sfx.Play(Snd.Unlock);
                    Cloak(layer, changed);
                    MetaFx.StatUp(layer, "战力", before, Meta.TeamPower(S));
                    changed?.Invoke();
                }, 42);
            }
            else Ui.Outlined(p, "战氅已臻满阶", 42, Pal.Champagne, new Vector2(0, -220), new Vector2(500, 64), Pal.Ink, 2.5f);
        }

        // ---------------- 寨主属性总览 ----------------

        public static void LordStats(Transform layer)
        {
            var lo = Meta.BuildLoadout(S);
            Modal(layer, "lordStats", "统帅属性与词条", new Vector2(920, 1280), out var p);

            // 汇总当前方案生效的全部词条（神兵特效 / 神兵词条 / 兽魂图腾 / 杏黄战旗）
            var affixes = new List<(string tag, Color tagCol, string text)>();
            int eqTotemCnt = 0, openTotemCnt = 0;
            for (int slot = 0; slot < Meta.Equips.Length; slot++)
            {
                var eq = Meta.GetEquipped(S, slot);
                if (eq != null && eq.AffixKind != null)
                {
                    string part = Meta.Equips[slot].Name;
                    for (int i = 0; i < eq.AffixKind.Length; i++)
                    {
                        int k = eq.AffixKind[i];
                        bool isSp = Meta.IsSpecialAffix(k);
                        bool isT0 = Meta.IsT0Affix(k);
                        Color tc = isT0 ? Pal.Hex("D66A08") : isSp ? Pal.Hex("8A38C4") : EquipQualBanner(eq.Quality);
                        string tag = isSp ? "神兵特效" : part;
                        affixes.Add((tag, tc, Meta.EquipAffixText(k, eq.AffixRank[i], slot, true)));
                    }
                }
                int sc = Meta.TotemSocketCountForSlot(S, slot);
                for (int k = 0; k < sc; k++)
                {
                    if (!Meta.TotemSocketOpen(S, slot, k)) continue;
                    openTotemCnt++;
                    int tid = S.TotemEquipped[slot * Meta.TotemSocketsPerSlot + k];
                    var td = tid > 0 ? Meta.FindTotem(S, tid) : null;
                    if (td == null) continue;
                    eqTotemCnt++;
                    affixes.Add(("兽魂图腾", QualBanner(td.Rarity), $"{Meta.TotemFullName(td)} · {Meta.TotemEffectText(td, true)}"));
                }
            }
            int flagSlots = Meta.FlagSlots(S.FlagLv);
            for (int i = 0; i < flagSlots; i++)
            {
                if (!Meta.AffixOf(S, i, out int fk, out int fq)) continue;
                affixes.Add(("杏黄战旗", QualBanner(fq), Meta.AffixText(fk, fq)));
            }

            // 1) 顶部当前配装方案 + 战力摘要横幅
            var head = Ui.Box(p, new Vector2(844, 74), new Vector2(0, 474), Pal.Hex("1B3249"), Art.RoundedSmall, "summary");
            Ui.Box(head.transform, new Vector2(838, 68), Vector2.zero, Pal.Hex("24415E"), Art.RoundedSmall);
            Badge(head.transform, $"配装方案 {S.EquipPreset + 1}", Pal.Hex("C88618"), new Vector2(168, 44), new Vector2(-318, 0), 22);
            Ui.Icon(head.transform, "ic_sword", 38, new Vector2(-150, 0));
            Ui.Outlined(head.transform, Ui.Num(Meta.TeamPower(S)), 36, Pal.Hex("FFE066"), new Vector2(-60, 0), new Vector2(160, 48), Pal.Ink, 1.8f, TextAnchor.MiddleLeft);
            Ui.Label(head.transform, $"图腾 {eqTotemCnt}/{openTotemCnt}  ·  词条 {affixes.Count} 条", 23, Pal.Hex("D6EAFA"),
                new Vector2(216, 0), new Vector2(360, 44), TextAnchor.MiddleRight, Fonts.Heavy);

            // 2) 上区：核心战斗属性（双列 5 行石碑卡，信息高密不拥挤）
            Ui.Label(p, "核心战斗属性", 26, WarmTitle, new Vector2(-260, 412), new Vector2(320, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, "实时计入全部装备、图腾、披风、兵书与战旗", 20, Pal.Hex("7C7264"), new Vector2(160, 412), new Vector2(520, 34), TextAnchor.MiddleRight, Fonts.Heavy);

            (string k, string v)[] cells =
            {
                ("统帅攻击力", $"<color=#1874B0>{lo.Atk:0}</color>"),
                ("全军最终增伤", $"<color=#1E9438>+{(lo.DmgMul - 1f) * 100:0.#}%</color>"),
                ("全军攻击速度", $"<color=#1E9438>+{(lo.AllSpeed - 1f) * 100:0.#}%</color>"),
                ("暴击率 / 暴伤", $"<color=#1874B0>{lo.Crit * 100:0.#}%</color> / <color=#1874B0>{lo.CritDmg * 100:0}%</color>"),
                ("寨墙生命加成", $"<color=#1E9438>+{(lo.WallMul - 1f) * 100:0.#}%</color>"),
                ("寨墙伤害减免", $"<color=#1E9438>{lo.WallResist * 100:0.#}%</color>"),
                ("替天行道剑气", $"<color=#C85A14>{lo.LordPct * 100:0}%×{lo.LordHits} ({lo.LordCd:0.#}s)</color>"),
                ("开局额外银两", $"<color=#C85A14>+{lo.StartCoins}</color>"),
                ("精英 / 首领增伤", $"<color=#1E9438>+{(lo.EliteDmg - 1f) * 100:0.#}%</color> / <color=#1E9438>+{(lo.BossDmg - 1f) * 100:0.#}%</color>"),
                ("前3波 / 受控增伤", $"<color=#1E9438>+{lo.EarlyWaveDmg * 100:0.#}%</color> / <color=#1E9438>+{lo.ControlDmg * 100:0.#}%</color>"),
            };
            Ui.Skin(p, "modal_well", new Vector2(844, 330), new Vector2(0, 224), 1f);
            for (int i = 0; i < cells.Length; i++)
            {
                int row = i / 2, col = i % 2;
                float cx = col == 0 ? -206f : 206f;
                float cy = 348f - row * 62f;
                var box = Ui.Skin(p, "row", new Vector2(400, 54), new Vector2(cx, cy), 0.50f);
                Ui.Label(box.transform, cells[i].k, 21, WarmTitle, new Vector2(-78, 0), new Vector2(216, 44), TextAnchor.MiddleLeft, Fonts.Heavy);
                Ui.Label(box.transform, cells[i].v, 22, WarmTitle, new Vector2(96, 0), new Vector2(186, 44), TextAnchor.MiddleRight, Fonts.Heavy);
            }

            // 3) 下区：当前生效词条与神兵特效清单（按来源角标+高亮数值呈现）
            Ui.Label(p, "生效词条与神兵特效", 26, WarmTitle, new Vector2(-240, 26), new Vector2(360, 36), TextAnchor.MiddleLeft, Fonts.Heavy);
            Ui.Label(p, affixes.Count > 0 ? $"共 {affixes.Count} 条生效中" : "暂未激活附加词条", 21, Pal.Hex("1E7898"),
                new Vector2(240, 26), new Vector2(360, 34), TextAnchor.MiddleRight, Fonts.Heavy);

            const float rowStep = 72f;
            float contentH = Mathf.Max(456f, affixes.Count * rowStep + 22f);
            var content = ScrollList(p, 844f, -4f, -466f, contentH, 0f, true);
            if (affixes.Count == 0)
            {
                Ui.Label(content, "当前方案暂无附加词条\n穿戴蓝色以上神兵、镶嵌兽魂图腾或打造杏黄战旗后，所有生效词条将在此汇总展示",
                    24, Pal.Hex("7C7264"), new Vector2(0, -210), new Vector2(740, 120), TextAnchor.MiddleCenter, Fonts.Heavy);
            }
            else
            {
                for (int i = 0; i < affixes.Count; i++)
                {
                    var item = affixes[i];
                    var row = TopChild(content, "af" + i, -44f - i * rowStep, new Vector2(812, 64));
                    Ui.Skin(row, "row", new Vector2(812, 64), Vector2.zero, 0.50f);
                    Badge(row, item.tag, item.tagCol, new Vector2(124, 38), new Vector2(-330, 0), 19);
                    var txt = Ui.Label(row, item.text, 23, Pal.Ink, new Vector2(72, 0), new Vector2(648, 52), TextAnchor.MiddleLeft, Fonts.Heavy);
                    txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                    txt.verticalOverflow = VerticalWrapMode.Truncate;
                }
            }

            Ui.Btn(p, "确定", new Vector2(300, 90), new Vector2(0, -538), Pal.Teal, () => Close((RectTransform)layer.Find("modal_lordStats")), 36);
        }

        // ---------------- 心愿好汉选择（50% 定向 UP） ----------------

        public static void WishPicker(Transform layer, Action changed = null)
        {
            var m = Modal(layer, "wish", "心愿好汉 · 定向祈愿", new Vector2(980, 1340), out var p, Pal.Hex("C88A22"));
            Ui.Label(p, "选定 1 位史诗或传说好汉作为心愿目标：招募到对应品质时，<color=#D66816>50% 概率必中心愿好汉！</color>",
                26, Pal.SubInk, new Vector2(0, 568), new Vector2(880, 52), TextAnchor.MiddleCenter, Fonts.Heavy);

            var cands = new List<HeroId>();
            foreach (var d in Defs.Heroes)
            {
                if (d.Rarity == 4 && Meta.OrangeOpened(S)) cands.Add(d.Id);
                else if (d.Rarity == 3) cands.Add(d.Id);
            }
            cands.Sort((a, b) => Defs.Hero(b).Rarity != Defs.Hero(a).Rarity ? Defs.Hero(b).Rarity.CompareTo(Defs.Hero(a).Rarity) : a.CompareTo(b));

            const float cw = 206f, ch = 264f, rowH = 282f;
            var content = ScrollList(p, 900, 510, -520, ((cands.Count + 3) / 4) * rowH + 24);
            var curWish = Meta.GetWish(S);
            for (int i = 0; i < cands.Count; i++)
            {
                var h = cands[i];
                var d = Defs.Hero(h);
                bool sel = curWish.HasValue && curWish.Value == h;
                var cell = TopChild(content, "w" + i, -148 - (i / 4) * rowH, new Vector2(cw, ch));
                cell.anchoredPosition = new Vector2(((i % 4) - 1.5f) * 220, -148 - (i / 4) * rowH);
                if (sel) Ui.Box(cell, new Vector2(cw + 16, ch + 16), Vector2.zero, Pal.Gold, Art.Rounded);
                var face = Card(cell, RarityCard(d.Rarity), new Vector2(cw, ch), Vector2.zero);
                Ui.Icon(cell, d.Art, 180, new Vector2(0, 22));
                Ui.Outlined(cell, d.Name, 28, Color.white, new Vector2(0, -96), new Vector2(cw, 40), Pal.Ink, 2f);
                if (sel) Badge(cell, "心愿UP", Pal.Gold, new Vector2(104, 38), new Vector2(0, 108), 22);
                var pick = h;
                Ui.Tap(face, () =>
                {
                    Meta.SetWish(S, sel ? (HeroId?)null : pick);
                    Save();
                    Close(m);
                    changed?.Invoke();
                    Ui.Toast(sel ? "已取消心愿好汉" : $"已设定心愿：{d.Name}（同品质 50% UP）", 200);
                }, cell);
            }
            if (!Meta.OrangeOpened(S))
                Ui.Label(p, $"提示：通关主线第 {Meta.OrangeOpen} 关后，可选定传说好汉进入心愿池", 24, Pal.Muted, new Vector2(0, -585), new Vector2(860, 38), TextAnchor.MiddleCenter, Fonts.Heavy);
        }

        // ---------------- 兽魂寻宝结果揭晓 ----------------

        public static void TotemPullResult(Transform layer, List<TotemData> pulls, Action again)
        {
            int n = pulls.Count;
            RectTransform root = null;
            root = MetaFx.Overlay(layer, "totemPulls", 0.95f, () => MetaFx.Dismiss(root), 0.42f);
            var nightTint = Ui.Fill(root, new Color(0.05f, 0.04f, 0.14f, 0.92f), false, "nightTint");
            nightTint.SetSiblingIndex(1);
            Ui.Box(root, new Vector2(1280, 1120), new Vector2(0, 120), Pal.Hex("9B5CE8").A(0.24f), Art.SoftDot, "halo");
            MetaFx.Confetti(root, n > 1 ? 38 : 20);
            MetaFx.GoldBanner(root, n > 1 ? "累计寻宝" : "兽魂寻宝", new Vector2(0, n > 1 ? 580 : 450), 700);
            Ui.Outlined(root, n >= 10 ? $"本轮敲开 <color=#58F27E>{n}</color> 枚灵石 · 额外获赠 <color=#FFE066>洗炼石 ×1</color>" : "星宿灵石开启 · 获得兽魂图腾",
                26, Pal.Hex("EEF5FC"), new Vector2(0, (n > 1 ? 580 : 450) - 92), new Vector2(860, 40), Pal.Ink, 1.8f);
            Sfx.Play(Snd.Jackpot, 0.78f);

            int maxPerRow = n <= 4 ? Mathf.Max(1, n) : 5;
            int rows = (n + maxPerRow - 1) / maxPerRow;
            float sz = n == 1 ? 236f : 164f;
            float stepX = n == 1 ? 0f : 196f;
            float stepY = 256f;
            float cy = n == 1 ? 70f : 130f;

            for (int i = 0; i < n; i++)
            {
                var t = pulls[i];
                int r = i / maxPerRow, col = i % maxPerRow;
                int inRow = Mathf.Min(maxPerRow, n - r * maxPerRow);
                var pos = n == 1 ? new Vector2(0, cy) : new Vector2((col - (inRow - 1) * 0.5f) * stepX, cy + ((rows - 1) * 0.5f - r) * stepY);
                var cell = Ui.Rect(root, "tp" + i);
                cell.anchoredPosition = pos;
                cell.sizeDelta = new Vector2(sz, sz + 66);
                if (t.Rarity >= 2)
                    Ui.Box(cell, new Vector2(sz * 1.45f, sz * 1.45f), new Vector2(0, 20), TotemRarityColor(t.Rarity).A(0.48f), Art.SoftDot);
                string slotSkin = TotemSlot(t.Rarity);
                var sFace = Slot(cell, slotSkin, sz, new Vector2(0, 20));
                Ui.Icon(cell, Meta.TotemIcon(t), sz * 0.78f, new Vector2(0, 22));
                Badge(cell, Meta.TotemRarityNames[t.Rarity], TotemRarityColor(t.Rarity), new Vector2(88, 34), new Vector2(0, 20 + sz * 0.5f - 10), 20);
                Ui.Outlined(cell, Meta.TotemFullName(t), n == 1 ? 30 : 21, Color.white, new Vector2(0, -sz * 0.5f - 6), new Vector2(sz + 34, 34), Pal.Ink, 1.8f);
                if (Meta.TotemStrengthensEquip(S, t))
                    Ui.Breathe(Ui.UpgradeMark(cell, n == 1 ? 52 : 36, new Vector2(sz * 0.5f - 8f, 20f + sz * 0.5f - 8f)));
                if (n == 1)
                    Ui.Outlined(cell, Meta.TotemEffectText(t), 26, Pal.Hex("FFE488"), new Vector2(0, -sz * 0.5f - 48), new Vector2(680, 40), Pal.Ink, 1.8f);
                var tCopy = t;
                Ui.Tap(sFace, () => Ui.Hint(cell, Meta.TotemFullName(tCopy), Meta.TotemEffectText(tCopy)), cell);
                Tween.Pop(cell, 0.28f, 0.06f + i * 0.045f);
            }

            float btnY = n > 1 ? -460f : -330f;
            var btns = Ui.Rect(root, "btns");
            btns.anchoredPosition = new Vector2(0, btnY);
            if (again != null)
            {
                Ui.Btn(btns, "收入囊中", new Vector2(296, 114), new Vector2(-176, 0), Pal.Azure, () => MetaFx.Dismiss(root), 38);
                bool hasHam = S.Hammers >= n;
                string costIcon = hasHam ? "ic_hammer" : "ic_ingot";
                string costStr = hasHam ? $"{S.Hammers}/{n}" : (n >= 10 ? $"{Meta.TotemPullIngot10}（九折）" : Meta.TotemPullIngot1.ToString());
                Ui.SubBtn(btns, n > 1 ? "再寻十次" : "再寻一次", costIcon, costStr,
                    new Vector2(320, 114), new Vector2(174, 0), Pal.Gold, () =>
                    {
                        MetaFx.Dismiss(root);
                        again.Invoke();
                    }, 36, 22);
            }
            else
            {
                Ui.Btn(btns, "收入囊中", new Vector2(320, 114), Vector2.zero, Pal.Gold, () => MetaFx.Dismiss(root), 40);
            }

            var hintTxt = Ui.Outlined(root, "点击空白处关闭", 25, Pal.Hex("C8DCF0").A(0.8f),
                new Vector2(0, btnY - 88f), new Vector2(500, 36), Pal.Ink, 1.5f);
            Tween.Run(hintTxt, 999f, k => hintTxt.color = Pal.Hex("C8DCF0").A(0.45f + 0.35f * Mathf.Sin(k * 999f * 3f)));
        }
    }
}
