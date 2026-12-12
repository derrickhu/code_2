using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Liangshan.Tests
{
    /// <summary>
    /// v1.5.5 线上数据实证修复回归测试（对应 2026-12-12 实盘诊断 4 项问题）：
    /// 1) 微信激励视频按 adUnitId 懒复用 LRU（<=3），严禁在 OnClose 销毁实例丢弃自动预拉（消除 32.3% 低曝光率根因）；
    /// 2) 局内三选一（reroll/take_all/PickCard/BuildCards）、摇奖机（reel_jackpot）与结算页全量拦截 Ads.IsBusy 与毁窗竞态，根治 [Ads.Done:reroll] NRE；
    /// 3) 教学首步 battle_g1_summon1 具备 4.5s 强化指向与 12s 自动救场（battle_g1_auto_rescue），杜绝新手卡死 150s；
    /// 4) 巡山奖励 MetaUi.Idle 内部刷新不重复打 AdEntryShow("idle") 且展示具体多领铜钱锚点。
    /// </summary>
    public sealed class LiveOpsV155RegressionTests
    {
        static string GameScriptsDir => Path.Combine(Application.dataPath, "Scripts", "Game");

        [Test]
        public void Ads_ReusesPerUnitRewardedInstancesWithoutDestroyingOnClose()
        {
            string src = File.ReadAllText(Path.Combine(GameScriptsDir, "Ads.cs"));

            Assert.IsTrue(src.Contains("MaxCachedWxUnits"), "Ads.cs 须定义 MaxCachedWxUnits 限制同时常驻激励实例上限");
            Assert.IsTrue(src.Contains("GetOrCreateRewardedEntry"), "Ads.cs 须按 adUnitId 懒加载复用激励视频实例");
            Assert.IsTrue(src.Contains("if (entry.Loaded)"), "Ads.cs 须直接消费关播后微信自动预拉的就绪广告（1请求=1曝光）");
            Assert.IsTrue(src.Contains("multiton = true"), "Ads.cs 仍须保持 multiton = true 防多广告位发奖串台");

            // 校验 OnClose 回调体中绝不调用 DropEntry / Destroy，防止丢弃微信自动预拉导致曝光率折半
            int onCloseIdx = src.IndexOf("entry.Ad.OnClose(", StringComparison.Ordinal);
            Assert.Greater(onCloseIdx, 0, "未找到 entry.Ad.OnClose");
            int onErrorIdx = src.IndexOf("entry.Ad.OnError(", onCloseIdx, StringComparison.Ordinal);
            Assert.Greater(onErrorIdx, onCloseIdx, "未找到 entry.Ad.OnError");
            string onCloseBody = src.Substring(onCloseIdx, onErrorIdx - onCloseIdx);
            Assert.IsFalse(onCloseBody.Contains("DropEntry("), "OnClose 严禁调用 DropEntry 销毁刚自动预拉的广告实例！");
            Assert.IsFalse(onCloseBody.Contains(".Destroy("), "OnClose 严禁直接 Destroy 激励视频实例！");
        }

        [Test]
        public void BattleHud_GuardsRerollTakeAllReelsAndPickCardAgainstAdRaceNre()
        {
            string src = File.ReadAllText(Path.Combine(GameScriptsDir, "BattleHud.cs"));

            // 1. PickCard 拦截 Ads.IsBusy 与空 Choices
            int pickIdx = src.IndexOf("void PickCard(", StringComparison.Ordinal);
            Assert.Greater(pickIdx, 0, "未找到 PickCard");
            string pickHead = src.Substring(pickIdx, Math.Min(320, src.Length - pickIdx));
            Assert.IsTrue(pickHead.Contains("Ads.IsBusy"), "PickCard 必须拦截 Ads.IsBusy，防止看 reroll 广告期间点卡销毁弹窗");
            Assert.IsTrue(pickHead.Contains("B.Choices == null"), "PickCard 必须判空 B.Choices");

            // 2. BuildCards 入口判空 c 与 B.Choices
            int buildIdx = src.IndexOf("void BuildCards(", StringComparison.Ordinal);
            Assert.Greater(buildIdx, 0, "未找到 BuildCards");
            string buildHead = src.Substring(buildIdx, Math.Min(240, src.Length - buildIdx));
            Assert.IsTrue(buildHead.Contains("!c || B == null || B.Choices == null"), "BuildCards 入口必须防空 c / B.Choices");

            // 3. reroll 回调内复验弹窗仍存活与 Phase.Choosing
            int rerollIdx = src.IndexOf("FakeAd(\"reroll\"", StringComparison.Ordinal);
            Assert.Greater(rerollIdx, 0, "未找到 FakeAd(\"reroll\")");
            string rerollBody = src.Substring(rerollIdx, Math.Min(360, src.Length - rerollIdx));
            Assert.IsTrue(rerollBody.Contains("!c || _modalKind != \"cards\" || B.Phase != Phase.Choosing || B.Choices == null"),
                "reroll 广告回调必须二次校验面板存活与 Choosing 状态，根治 [Ads.Done:reroll] NRE");

            // 4. reel_jackpot 回调内复验面板节点存活
            int reelIdx = src.IndexOf("FakeAd(\"reel_jackpot\"", StringComparison.Ordinal);
            Assert.Greater(reelIdx, 0, "未找到 FakeAd(\"reel_jackpot\")");
            string reelBody = src.Substring(reelIdx, Math.Min(360, src.Length - reelIdx));
            Assert.IsTrue(reelBody.Contains("!c || _modalKind != \"reels\""), "reel_jackpot 回调必须校验弹窗存活");
        }

        [Test]
        public void BattleHud_GuideStep0And3_UseValidMsgNodeAndHaveAutoRescue()
        {
            string src = File.ReadAllText(Path.Combine(GameScriptsDir, "BattleHud.cs"));

            Assert.IsTrue(src.Contains("battle_g1_auto_rescue"), "教学第 1 步必须包含超时自动救场埋点与逻辑，防新手卡死 150s");
            Assert.IsTrue(src.Contains("_g0WaitSec >= 12.0f"), "教学第 1 步须在 12s 无操作时自动代擂首通战鼓");
            Assert.IsFalse(src.Contains("guideCard/msg"), "不得残留失效的 guideCard/msg 查找路径（已统一为 tip/msg）");
            Assert.AreEqual(2, Regex.Matches(src, @"_guide\.Find\(""tip/msg""\)").Count,
                "G1 与 G3 升级文案均须指向有效的 tip/msg 节点");
        }

        [Test]
        public void MetaUi_IdleDeduplicatesAdEntryShowAndShowsConcreteCopperGain()
        {
            string src = File.ReadAllText(Path.Combine(GameScriptsDir, "MetaUi.cs"));

            Assert.IsTrue(src.Contains("if (!again) Analytics.AdEntryShow(\"idle\", \"reward\");"),
                "巡山奖励内部扫荡/领取刷新不得重复打 AdEntryShow(\"idle\")");
            Assert.IsTrue(src.Contains("看视频多领 +"),
                "巡山奖励 2.5 倍主按钮上方须明确量化多领铜钱数值");
        }
    }
}
