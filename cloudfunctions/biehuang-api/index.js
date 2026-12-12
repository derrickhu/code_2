/**
 * 宋江别慌张后端（CloudBase 事件云函数 + HTTP 访问），照 songjiang-api。
 * gameKey：biehuang。
 *
 *   POST /login
 *   POST /save/pull
 *   POST /save/push
 *   GET|POST /health
 *
 * 环境变量：GAME_KEY=biehuang，BIEHUANG_JWT_SECRET 必填。
 * 微信真机再配 BIEHUANG_WX_APPID / BIEHUANG_WX_SECRET。
 * 集合：biehuang_playerData（userId 唯一索引）
 */

const { handleLogin } = require('./lib/auth');
const { handlePull, handlePush } = require('./lib/save');
const { handleRankSubmit, handleRankList, handleRankLike } = require('./lib/rank');
const { handleAvatar } = require('./lib/avatar');
const { handleGameClubSync } = require('./lib/game-club');
const {
  handleSocialAssistPublish,
  handleSocialAssistList,
  handleSocialAssistBorrow,
  handleSocialDividendClaim,
  handleSocialSquadState,
  handleSocialSquadCreate,
  handleSocialSquadJoin,
  handleSocialSquadLeave,
  handleSocialSquadProgress,
} = require('./lib/social');
const { respond, parseEvent, preflight } = require('./lib/http');

const ROUTES = {
  'GET /health': async () => ({ ok: true, ts: Date.now() }),
  'POST /health': async () => ({ ok: true, ts: Date.now() }),
  'POST /login': handleLogin,
  'POST /save/pull': handlePull,
  'POST /save/push': handlePush,
  'POST /rank/submit': handleRankSubmit,
  'POST /rank/list': handleRankList,
  'POST /rank/like': handleRankLike,
  'POST /avatar': handleAvatar,
  'POST /gameclub/sync': handleGameClubSync,
  'POST /social/assist/publish': handleSocialAssistPublish,
  'POST /social/assist/list': handleSocialAssistList,
  'POST /social/assist/borrow': handleSocialAssistBorrow,
  'POST /social/dividend/claim': handleSocialDividendClaim,
  'POST /social/squad/state': handleSocialSquadState,
  'POST /social/squad/create': handleSocialSquadCreate,
  'POST /social/squad/join': handleSocialSquadJoin,
  'POST /social/squad/leave': handleSocialSquadLeave,
  'POST /social/squad/progress': handleSocialSquadProgress,
};

exports.main = async (event, context) => {
  try {
    if (event && event.httpMethod === 'OPTIONS') return preflight();

    const req = parseEvent(event);
    const key = `${req.method} ${req.path}`;
    const handler = ROUTES[key];
    if (!handler) {
      return respond(404, { ok: false, code: 'NOT_FOUND', error: `no route: ${key}` });
    }

    const result = await handler(req, context);
    if (result && typeof result === 'object' && 'statusCode' in result) return result;
    return respond(200, { ok: true, data: result });
  } catch (error) {
    const code = error && error.code ? error.code : 'INTERNAL';
    const status = error && error.status ? error.status : 500;
    const message = (error && error.message) || String(error);
    console.error('[biehuang-api] error:', code, message, error && error.stack);
    const out = { ok: false, code, error: message };
    if (error && error.data !== undefined) out.data = error.data;
    return respond(status, out);
  }
};
