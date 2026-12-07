# 《宋江别慌张》Phase 1 社交裂变与口令兑换修改验收报告

> **验收结论：`PASS`**（2026-12-07 · 微信小游戏编译 0 `error CS` · EditMode 单测 `124/124` · 子集字体 `missing=[]` · 双分辨率运行日志 0 异常）

## 一、核心修改内容

1. **纯 C# 发行逻辑（`Assets/Scripts/Sim/MetaPromo.cs` & `Meta.cs`）**：
   - 对齐线上 GameOS `gift_code_attribution_map` 内置 17 个全渠道口令码（`WXC01–05` / `XHS01–05` / `BILI01–05` / `QUAN01` / `MAT01`）+ `SONGJIANG666`，支持大小写/空格/括号容错、单码去重与每账号 3 份防刷上限；
   - 新增每日首次社交分享轻奖励（通关炫耀/邀友 `+50 元宝`、战败求助 `+10 体力`，跨天 `RollDay` 自动清零）；
   - 新增标准 Track-B 分享参数构建器 `Meta.BuildShareQuery`（`inviter_id` + `utm_source=social_viral` + `share_scene` + `utm_campaign=bh_p1_viral` + `utm_content`）。
2. **微信分享归因、5:4 卡片与原生键盘/剪贴板（`WxProfile.cs` / `Analytics.cs` / `tools/build_share_cards.py` / `tools/upload_cdn.mjs`）**：
   - `InstallShare()`、`ShareRank()` 补齐归因 query 与 5:4 专用图；新增统一主动裂变入口 `SharePromo(...)` 与 `FinishShareReturn()`；
   - 新增 `Analytics.RedeemAttributionCode(...)` 接入 `PublishSdk.Analytics.TrackAttributionCodeRedeem` 并即时 `Flush()` 触发 GameOS 7 天反向染色；
   - 生成 `Assets/StreamingAssets/share/share_revive.jpg`（800×640, 79KB）与 `share_brag.jpg`（800×640, 91KB），均已上传 CDN 并验活 HTTP/2 200；补齐 `upload_cdn.mjs` 对 `.jpg/.png` 的 `Content-Type`。
3. **局外设置与局内结算 UI（`MetaPromoUi.cs` / `MetaUi.cs` / `BattleHud.cs`）**：
   - 设置页新增「福利与分享」区（`口令兑换` + `邀请好友 +50元宝`）及独立口令兑换弹窗（一键粘贴 + 微信原生软键盘 + 图标礼包预览）；
   - 非首关教学胜利结算新增居中 `炫耀战绩 (+50元宝)` 按钮（水平 3 键零增高）；战败结算新增底部 `喊兄弟救宋江 · 分享领 10 体力` 裂变条（`每日1次`）。
4. **单测与内容包（`PubPhase1Tests.cs` & `docs/18-宋江别慌张Phase1内容脚本与口令分发包.md`）**：
   - 新增 5 个 EditMode 单测（全量 124/124 通过），同步交付视频号/小红书/B 站 `H1–H4` 首批脚本与口令分发包。

## 二、自动化与视觉门禁实测

| 检查项 | 实测结果 |
| :--- | :--- |
| `-buildTarget WeixinMiniGame` 编译 | **0 `error CS`** |
| EditMode NUnit 单测 | **`124/124` Passed（含 5 个新增 `PubPhase1Tests`）** |
| 子集字体 `cmap` 校验（`Heavy.ttf` / `Bold.ttf`） | `checked=1159, missing=[]` |
| 双分辨率运行日志（`540×960` & `585×1266`） | **0 Exception / 0 Error / 0 MissingSprite** |
| 自检拦截并当场闭环瑕疵 | 5 项（分享卡缺字与高光发白、宋江帽遮挡、口令槽底边距、领奖快拍时机）全部复测关闭 |

## 三、测试团队真机重点回归项

1. 微信真机核验 4 处分享（设置邀友、胜利炫耀、战败求助、右上角转发）均展示 5:4 卡片，好友冷启进入后 GameOS 正确记录 `social_viral` + `inviter_id` + `share_scene`。
2. 核验每日分享奖励（+50 元宝 / +10 体力）离开 ≥ 0.8s 发放、秒退不误发、同日不重发、次日 0 点重置；核验第 1 关首通仍走原 2 键教学引导。
3. 核验设置页「口令兑换」微信原生软键盘输入与一键粘贴（`bili04` / `【XHS01】`）、图标发奖弹窗、同码去重与 3 份上限拦截，以及 GameOS `redeem_attribution` 实时入库染色。
4. 核验 iPhone 灵动岛与安卓全面屏安全区下设置页、口令弹窗、胜利与战败结算无遮挡裁切。
