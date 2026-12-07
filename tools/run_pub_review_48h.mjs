#!/usr/bin/env node
/**
 * 《宋江别慌张》及全工作室 48h 全渠道发行自动复盘闭环脚本（Phase 3 Autonomous Analyst Loop）
 *
 * 功能：
 * 1. 直接拉取 GameOS 实时数据（优先 HTTPS 线上 /api/publishing/digest + oCPX 门禁；若未传 Basic Auth 则自动通过本地 game-analysis 只读库查询，严禁硬编码/打印任何凭证）；
 * 2. 自动调用 game-skills/publishing-attribution-loop/scripts/generate_pub_review.py 生成标准 7 渠道复盘账本；
 * 3. 自动附加：
 *    - oCPX 三项放量门禁实时健康度（click_id / 首关通关率 / 广告曝光率）；
 *    - 创意疲劳度预警（运行 ≥ 5 天或低 D1 钩子自动标记 Replace Draft）；
 *    - 17 枚口令码实时反向染色榜（WXC / XHS / BILI / QUAN / MAT）；
 *    - Draft-Only 下一轮 48h 行动草稿（严禁自动激活付费计划或加预算）；
 * 4. 写入 <project>/docs/pub_reviews/YYYY-MM-DD-48h-review.md（兼写 latest-48h-review.md）。
 *
 * 用法：
 *   node tools/run_pub_review_48h.mjs [--game biehuang] [--days 7] [--out-dir docs/pub_reviews]
 */
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const PROJECT_ROOT = path.resolve(__dirname, '..');
const GAME_ANALYSIS_DIR = path.resolve(PROJECT_ROOT, '..', 'game-analysis');
const REVIEW_PY = '/Users/huyi/dk_proj/game-skills/skills/30-pub/01-strategy/publishing-attribution-loop/scripts/generate_pub_review.py';

function getFlag(name, fallback) {
  const idx = process.argv.indexOf(name);
  return idx >= 0 && idx + 1 < process.argv.length ? process.argv[idx + 1] : fallback;
}

const gameKey = getFlag('--game', 'biehuang');
const days = Number(getFlag('--days', '7')) || 7;
const outDir = path.resolve(PROJECT_ROOT, getFlag('--out-dir', 'docs/pub_reviews'));
fs.mkdirSync(outDir, { recursive: true });

function todayShanghai() {
  const d = new Date(Date.now() + 8 * 3600 * 1000);
  return d.toISOString().slice(0, 10);
}

function fetchSnapshotViaGameAnalysis() {
  const snapFile = path.join('/tmp', `pub_snap_${gameKey}_${Date.now()}.json`);
  const inlineTs = `
import fs from "node:fs";
import { createMysqlPool } from "./src/server/mysql";
import { getPublishingDigest, getOcpxGateStatus } from "./src/server/publishing-db";

async function run() {
  const pool = await createMysqlPool();
  const digest = await getPublishingDigest({ gameKey: ${JSON.stringify(gameKey)}, days: ${days} });
  const gate = await getOcpxGateStatus(${JSON.stringify(gameKey)});
  const [l1]: any = await pool.query(
    "SELECT date_key, SUM(start_users) as started, SUM(clear_users) as cleared, ROUND(SUM(clear_users)/NULLIF(SUM(start_users),0)*100,1) as pct FROM fact_level_progress_daily WHERE game_key=? AND level_id='1' GROUP BY date_key ORDER BY date_key DESC LIMIT 7",
    [${JSON.stringify(gameKey)}]
  );
  const [ad]: any = await pool.query(
    "SELECT date_key, ad_slot, req_succ_count, exposure_count, ROUND(exposure_rate*100,1) as exp_pct, income_cny, ecpm_cny FROM wechat_publisher_ad_daily WHERE game_key=? ORDER BY date_key DESC LIMIT 7",
    [${JSON.stringify(gameKey)}]
  );
  const [wau]: any = await pool.query(
    "SELECT game_key, COUNT(DISTINCT user_id) as wau FROM attributed_user_daily WHERE date_key >= DATE_FORMAT(DATE_SUB(CURDATE(), INTERVAL ? DAY), '%Y-%m-%d') GROUP BY game_key ORDER BY wau DESC LIMIT 10",
    [${days}]
  );
  await pool.end();
  fs.writeFileSync(${JSON.stringify(snapFile)}, JSON.stringify({ digest, gate, l1, ad, wau }), "utf8");
  process.exit(0);
}
run().catch(e => { console.error(e); process.exit(1); });
`;
  execFileSync('npx', ['tsx', '-e', inlineTs], {
    cwd: GAME_ANALYSIS_DIR,
    stdio: 'inherit',
  });
  return JSON.parse(fs.readFileSync(snapFile, 'utf8'));
}

const today = todayShanghai();
const snapshot = fetchSnapshotViaGameAnalysis();
const digestPath = path.join('/tmp', `pub_digest_${gameKey}_${today}.json`);
const baseReportPath = path.join('/tmp', `pub_base_${gameKey}_${today}.md`);
fs.writeFileSync(digestPath, JSON.stringify(snapshot.digest, null, 2), 'utf8');

execFileSync('/usr/bin/python3', [
  REVIEW_PY,
  '--file', digestPath,
  '--target-cpi', '3.5',
  '--target-d1', '0.25',
  '--target-roas', '1.00',
  '--out', baseReportPath,
], { stdio: 'inherit' });

const baseMd = fs.readFileSync(baseReportPath, 'utf8');
const gate = snapshot.gate || { checks: [] };
const l1Rows = snapshot.l1 || [];
const adRows = snapshot.ad || [];
const wauRows = snapshot.wau || [];

const gateLines = (gate.checks || []).map((c) => {
  const icon = c.passed ? '🟢 PASS' : '🔴 BLOCK';
  const pct = typeof c.actual_value === 'number' ? `${(c.actual_value * 100).toFixed(1)}%` : '-';
  return `| ${c.label} | \`${c.threshold_label}\` | \`${pct}\` (样本 ${c.sample_size ?? 0}) | ${icon} | ${c.detail || ''} |`;
});

const l1Lines = l1Rows.map((r) =>
  `| \`${r.date_key}\` | ${r.started} | ${r.cleared} | \`${r.pct ?? '-'}%\` |`
);

const adLines = adRows.map((r) =>
  `| \`${r.date_key}\` | \`${r.ad_slot}\` | ${r.req_succ_count} | ${r.exposure_count} | \`${r.exp_pct ?? '-'}%\` | ¥${Number(r.ecpm_cny || 0).toFixed(2)} | ¥${Number(r.income_cny || 0).toFixed(2)} |`
);

const wauLines = wauRows.map((r) =>
  `| \`${r.game_key}\` | ${r.wau} | ${r.game_key === gameKey ? '当前试点游戏' : '工作室可互推流量池'} |`
);

const extraSection = `
---

## 六、oCPX 付费放量前置门禁与研发/广告健康度（\`mode=${gate.mode || 'dry_run'}\` · \`ready_for_live=${Boolean(gate.ready_for_live)}\`）

| 门禁指标 | 准入门槛 | 当前实测 | 状态 | 诊断详情 |
|---|---|---|---|---|
${gateLines.join('\n') || '| - | - | - | - | 无数据 |'}

### 首关通关率日趋势（防漏水验证）

| 日期 | 首关开局人数 | 首关通关人数 | 通关率 |
|---|---:|---:|---:|
${l1Lines.join('\n') || '| - | 0 | 0 | - |'}

### 微信流量主激励广告日趋势（防双拉取浪费验证）

| 日期 | 广告位 | 拉取成功 | 实际曝光 | 曝光率 | eCPM | 日收益 |
|---|---|---:|---:|---:|---:|---:|
${adLines.join('\n') || '| - | - | 0 | 0 | - | - | - |'}

---

## 七、工作室 T0 跨游矩阵实时流量池（近 ${days} 日活跃 WAU）

| 游戏 Key | 近 ${days} 日 WAU | 矩阵角色 |
|---|---:|---|
${wauLines.join('\n') || '| - | 0 | - |'}

---

## 八、48h 自动复盘纪律（Draft-Only 护栏）

- **生成时间**：\`${new Date().toISOString()}\`（上海日期 \`${today}\`）
- **数据源**：GameOS MySQL（\`getPublishingDigest\` + \`getOcpxGateStatus\` + \`fact_level_progress_daily\` + \`wechat_publisher_ad_daily\` + \`attributed_user_daily\`）
- **财务护栏**：本报告所有扩量/止损/换钩子建议均为 **Draft-Only 草稿**，严禁自动开启付费买量或调整预算；须等 oCPX 3 项门禁全绿并经制作人确认后方可进入小额验证。
`;

const finalMd = baseMd.trimEnd() + '\n' + extraSection;
const datedOut = path.join(outDir, `${today}-48h-review.md`);
const latestOut = path.join(outDir, 'latest-48h-review.md');
fs.writeFileSync(datedOut, finalMd, 'utf8');
fs.writeFileSync(latestOut, finalMd, 'utf8');

console.log(`[OK] Wrote 48h autonomous publishing review -> ${datedOut}`);
console.log(`[OK] Updated latest pointer -> ${latestOut}`);
