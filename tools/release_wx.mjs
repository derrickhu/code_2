#!/usr/bin/env node
/**
 * 宋江别慌张（code_2）一条龙全自动微信发版流水线：
 *   0. 自动计算并回写本次语义版本号到 ProjectSettings/ProjectSettings.asset（单一真相源，确保游戏内与微信后台严格一致）
 *   1. 影子工程导出微信小游戏（不关 GUI 团结编辑器，自动改写影子 manifest.json 本地 UPM 路径，封面自动印刻版本号）
 *   2. 增量上传首包 + StreamingAssets 到 CloudBase CDN 并验活 HTTP 200
 *   3. 自动经微信开发者工具官方 HTTP v2 服务端口直传微信公众平台后台（同一版本号）
 *
 * 用法:
 *   node tools/release_wx.mjs --desc "版本说明"           完整一条龙（同步版本号 → 导出 → CDN → 上传版本）
 *   node tools/release_wx.mjs --ver 1.1.0 --desc "..."    指定新版本号并一条龙发版
 *   node tools/release_wx.mjs --skip-export               跳过 Unity 导出，直接 CDN + 上传微信版本
 *   node tools/release_wx.mjs --skip-export --preview     跳过导出，CDN + 出真机预览二维码
 */
import fs from 'fs';
import os from 'os';
import path from 'path';
import { spawnSync } from 'child_process';
import { fileURLToPath } from 'url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const ROOT = path.resolve(__dirname, '..');
const SHADOW_DIR = process.env.WX_SHADOW_DIR || '/tmp/c2_shots';
const TUANJIE = process.env.TUANJIE_BIN || '/Applications/Tuanjie/Tuanjie.app/Contents/MacOS/Tuanjie';
const PROJ_SETTINGS = path.join(ROOT, 'ProjectSettings', 'ProjectSettings.asset');
const VERSIONS_DIR = path.join(os.homedir(), '.config', 'wechat-devtools-upload', 'versions');

function run(cmd, argv, cwd = ROOT) {
  console.log(`\n▶ ${cmd} ${argv.join(' ')}`);
  const r = spawnSync(cmd, argv, { cwd, stdio: 'inherit' });
  if (r.status !== 0) {
    throw new Error(`命令执行失败 (exit ${r.status}): ${cmd} ${argv.join(' ')}`);
  }
}

function compareSemver(a, b) {
  const pa = a.split('.').map(Number);
  const pb = b.split('.').map(Number);
  for (let i = 0; i < 3; i++) {
    if ((pa[i] || 0) !== (pb[i] || 0)) return (pa[i] || 0) - (pb[i] || 0);
  }
  return 0;
}

function readAppId() {
  const cfg = path.join(ROOT, 'wechat-minigame', 'minigame', 'project.config.json');
  if (fs.existsSync(cfg)) {
    try {
      const id = JSON.parse(fs.readFileSync(cfg, 'utf-8')).appid;
      if (id) return String(id).trim();
    } catch (_) {}
  }
  const cloudCfg = path.join(ROOT, 'Assets', 'Scripts', 'Game', 'CloudConfig.cs');
  if (fs.existsSync(cloudCfg)) {
    const m = fs.readFileSync(cloudCfg, 'utf-8').match(/AppId\s*=\s*"([^"]+)"/);
    if (m) return m[1].trim();
  }
  return 'wxde332003e4d0ef23';
}

function resolveReleaseVersion(explicitVer) {
  if (explicitVer) {
    const clean = explicitVer.trim().replace(/^v/i, '');
    if (!/^\d+\.\d+\.\d+$/.test(clean)) throw new Error(`版本号格式需为 X.Y.Z: ${explicitVer}`);
    return clean;
  }
  const appid = readAppId();
  let lastUploaded = '1.0.0';
  const recFile = path.join(VERSIONS_DIR, `${appid}.json`);
  if (fs.existsSync(recFile)) {
    try {
      const v = String(JSON.parse(fs.readFileSync(recFile, 'utf-8')).version || '');
      if (/^\d+\.\d+\.\d+$/.test(v)) lastUploaded = v;
    } catch (_) {}
  }
  let curBundle = '1.0.0';
  if (fs.existsSync(PROJ_SETTINGS)) {
    const m = fs.readFileSync(PROJ_SETTINGS, 'utf-8').match(/^\s*bundleVersion:\s*v?(\d+\.\d+\.\d+)/m);
    if (m) curBundle = m[1];
  }
  const base = compareSemver(curBundle, lastUploaded) >= 0 ? curBundle : lastUploaded;
  const [maj, min, pat] = base.split('.').map(Number);
  return `${maj}.${min}.${pat + 1}`;
}

function writeBundleVersion(ver) {
  if (!fs.existsSync(PROJ_SETTINGS)) return;
  const raw = fs.readFileSync(PROJ_SETTINGS, 'utf-8');
  const next = raw.replace(/^(\s*bundleVersion:\s*).*$/m, `$1${ver}`);
  if (next !== raw) {
    fs.writeFileSync(PROJ_SETTINGS, next, 'utf-8');
    console.log(`✅ 已同步 ProjectSettings.bundleVersion = ${ver}（游戏内 / 启动封面 / 微信后台四端一致）`);
  }
}

function rewriteShadowManifestFileDeps() {
  const shadowManifest = path.join(SHADOW_DIR, 'Packages', 'manifest.json');
  if (!fs.existsSync(shadowManifest)) return;
  const data = JSON.parse(fs.readFileSync(shadowManifest, 'utf-8'));
  const deps = data.dependencies || {};
  let changed = false;
  for (const [k, v] of Object.entries(deps)) {
    if (typeof v === 'string' && v.startsWith('file:.')) {
      const rel = v.slice('file:'.length);
      const abs = path.resolve(ROOT, 'Packages', rel);
      deps[k] = `file:${abs}`;
      changed = true;
    }
  }
  if (changed) {
    fs.writeFileSync(shadowManifest, JSON.stringify(data, null, 2) + '\n', 'utf-8');
    console.log('已将影子工程 manifest.json 中的本地相对 UPM 路径解析为绝对路径');
  }
}

function main() {
  const raw = process.argv.slice(2);
  const skipExport = raw.includes('--skip-export');
  const skipCdn = raw.includes('--skip-cdn');
  let explicitVer = '';
  const passThrough = [];
  for (let i = 0; i < raw.length; i++) {
    const a = raw[i];
    if (a === '--skip-export' || a === '--skip-cdn') continue;
    if ((a === '--ver' || a === '-v' || a === '--version') && i + 1 < raw.length) {
      explicitVer = raw[++i];
      continue;
    }
    passThrough.push(a);
  }

  let targetVer = explicitVer;
  if (!skipExport) {
    if (!fs.existsSync(TUANJIE)) {
      throw new Error(`未找到团结引擎二进制: ${TUANJIE}`);
    }
    targetVer = resolveReleaseVersion(explicitVer);
    console.log(`=== [0/3] 统一同步本次构建版本号：v${targetVer} ===`);
    writeBundleVersion(targetVer);

    console.log('\n=== [1/3] 影子工程导出微信小游戏（GUI 编辑器无需关闭）===');
    run('rsync', [
      '-a', '--delete',
      '--exclude=Library', '--exclude=Temp', '--exclude=Build',
      '--exclude=wechat-minigame', '--exclude=Logs', '--exclude=.git',
      `${ROOT}/`, `${SHADOW_DIR}/`,
    ]);
    rewriteShadowManifestFileDeps();
    for (const lock of ['Temp/UnityLockfile', 'Library/ArtifactDB-lock', 'Library/SourceAssetDB-lock']) {
      const f = path.join(SHADOW_DIR, lock);
      if (fs.existsSync(f)) fs.unlinkSync(f);
    }
    const logFile = '/tmp/c2_wx_release.log';
    run(TUANJIE, [
      '-batchmode', '-nographics', '-quit',
      '-buildTarget', 'WeixinMiniGame',
      '-projectPath', SHADOW_DIR,
      '-executeMethod', 'Liangshan.EditorTools.WxMiniGame.Export',
      '-logFile', logFile,
    ]);
    run('rsync', ['-a', '--delete', `${SHADOW_DIR}/wechat-minigame/`, `${ROOT}/wechat-minigame/`]);
    run('rsync', ['-a', '--delete', `${SHADOW_DIR}/Assets/StreamingAssets/`, `${ROOT}/Assets/StreamingAssets/`]);
  } else {
    console.log('=== [1/3] 跳过 Unity 导出（使用现有 wechat-minigame/）===');
  }

  if (!skipCdn) {
    console.log('\n=== [2/3] 增量上传首包与 StreamingAssets 到 CDN ===');
    run(process.execPath, [path.join(ROOT, 'tools', 'upload_cdn.mjs')]);
  } else {
    console.log('\n=== [2/3] 跳过 CDN 上传 ===');
  }

  console.log('\n=== [3/3] 全自动上传微信小游戏版本 ===');
  const uploadArgs = [path.join(ROOT, 'tools', 'upload_wx.mjs'), ...passThrough];
  if (targetVer) uploadArgs.push('--ver', targetVer);
  run(process.execPath, uploadArgs);
  console.log(`\n🎉 一条龙微信发版流程全部完成！（版本 v${targetVer || 'auto'}）`);
}

try {
  main();
} catch (err) {
  console.error('\n❌ 发版流水线中断:', err?.message || err);
  process.exit(1);
}
