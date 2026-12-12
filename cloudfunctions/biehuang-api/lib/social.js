const { requireUser } = require('./auth');
const { getApp } = require('./db');
const { getCollectionName } = require('./config');
const { httpError } = require('./http');

/**
 * v1.5.2 Sprint E2 聚义轻社交云端接口（经独立 QA 加固版）：
 * - 集合 biehuang_social_assist：每人一条助战王牌快照 + 异步义气分红池（+30元宝/次，日封顶150元宝，按日双计数器同步复位 + 借用方日去重 + 乐观锁防并发双领）
 * - 集合 biehuang_social_squad：3人聚义小队文档（LS-XXXX + 进退队 + 独狼自动转入好友队 + dev/prod 严格隔离 + 乐观锁防并发超员）
 */

const DIVIDEND_PER_HELP = 30;
const DIVIDEND_DAILY_CAP = 150;
const SQUAD_MAX_MEMBERS = 3;
const CODE_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';

function db() {
  return getApp().database();
}

function todayKey(now = Date.now()) {
  const d = new Date(now + 8 * 3600 * 1000);
  const y = d.getUTCFullYear();
  const m = String(d.getUTCMonth() + 1).padStart(2, '0');
  const day = String(d.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

function currentWeekKey(now = Date.now()) {
  const day = Math.floor((now + 8 * 3600 * 1000) / 86400000);
  const weekNo = Math.floor((day + 3) / 7);
  return `W${weekNo}`;
}

function isDevAccount(userId) {
  const id = String(userId || '').trim();
  return !id || id.startsWith('anon:');
}

function isDupError(err) {
  const msg = String((err && (err.message || err.errMsg)) || err || '');
  const code = err && (err.code || err.errCode);
  return code === 11000 || code === 'DATABASE_DUPLICATE_KEY' || /E11000|duplicate key|already exists/i.test(msg);
}

function cleanName(n) {
  const v = Array.from(String(n || '').replace(/[\u0000-\u001f<>]/g, '').trim()).slice(0, 12).join('');
  return v || '梁山好汉';
}

function cleanAvatar(u) {
  const v = String(u || '').trim();
  return /^https:\/\/\S{8,2000}$/.test(v) ? v : '';
}

function cleanInt(v, min, max, def = 0) {
  const n = Math.floor(Number(v));
  if (!Number.isFinite(n)) return def;
  return Math.max(min, Math.min(max, n));
}

function normalizeSquadCode(raw) {
  const up = String(raw || '').trim().toUpperCase().replace(/^LS-?/, '');
  const clean = up.replace(/[^A-Z0-9]/g, '').slice(0, 4);
  return clean.length === 4 ? `LS-${clean}` : '';
}

function generateSquadCode() {
  let out = 'LS-';
  for (let i = 0; i < 4; i++) {
    out += CODE_ALPHABET[Math.floor(Math.random() * CODE_ALPHABET.length)];
  }
  return out;
}

async function findByField(col, field, val) {
  const res = await col.where({ [field]: val }).limit(1).get();
  return res && Array.isArray(res.data) ? res.data[0] : null;
}

function updatedCount(res) {
  if (!res) return 0;
  if (typeof res.updated === 'number') return res.updated;
  if (res.stats && typeof res.stats.updated === 'number') return res.stats.updated;
  return 0;
}

// ---------------- 1. 聚义借将与义气分红 ----------------

async function handleSocialAssistPublish(req) {
  const { userId } = requireUser(req);
  const body = req.body || {};
  const hero = cleanInt(body.hero, 0, 64, 0);
  const heroLv = cleanInt(body.heroLv, 1, 100, 1);
  const power = cleanInt(body.power, 0, 99999999, 0);
  const cleared = cleanInt(body.cleared, 0, 200, 0);
  const name = cleanName(body.name);
  const avatar = cleanAvatar(body.avatar);
  const now = Date.now();
  const day = todayKey(now);

  const col = db().collection(getCollectionName('social_assist'));
  const prev = await findByField(col, 'userId', userId);
  const sameDay = prev && prev.dividendDay === day;
  const pendingDividend = prev ? cleanInt(prev.pendingDividend, 0, 9999, 0) : 0;
  const helpedTotal = prev ? cleanInt(prev.helpedTotal, 0, 999999, 0) : 0;
  const dividendAwardedToday = sameDay ? cleanInt(prev.dividendAwardedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0;
  const dividendClaimedToday = sameDay ? cleanInt(prev.dividendClaimedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0;
  const borrowedByToday = sameDay && Array.isArray(prev.borrowedByToday) ? prev.borrowedByToday.slice(0, 32) : [];

  const doc = {
    userId,
    isDev: isDevAccount(userId),
    name,
    avatar: avatar || (prev && cleanAvatar(prev.avatar)) || '',
    hero,
    heroLv,
    power,
    cleared,
    pendingDividend,
    helpedTotal,
    dividendDay: day,
    dividendAwardedToday,
    dividendClaimedToday,
    borrowedByToday,
    updatedAt: now,
  };

  if (prev && prev._id) {
    // 仅更新展示快照与跨天归零字段，不覆盖并发刚刚写入的 pendingDividend/helpedTotal
    const patch = {
      isDev: doc.isDev,
      name: doc.name,
      avatar: doc.avatar,
      hero: doc.hero,
      heroLv: doc.heroLv,
      power: doc.power,
      cleared: doc.cleared,
      updatedAt: now,
    };
    if (!sameDay) {
      patch.dividendDay = day;
      patch.dividendAwardedToday = 0;
      patch.dividendClaimedToday = 0;
      patch.borrowedByToday = [];
    }
    await col.doc(prev._id).update(patch);
  } else {
    try {
      await col.add(doc);
    } catch (err) {
      if (!isDupError(err)) throw err;
      const raceDoc = await findByField(col, 'userId', userId);
      if (raceDoc && raceDoc._id) {
        await col.doc(raceDoc._id).update({
          name: doc.name,
          avatar: doc.avatar,
          hero: doc.hero,
          heroLv: doc.heroLv,
          power: doc.power,
          cleared: doc.cleared,
          updatedAt: now,
        });
      }
    }
  }

  return {
    published: true,
    pendingDividend,
    helpedTotal,
    dividendClaimedToday,
  };
}

async function handleSocialAssistList(req) {
  const { userId } = requireUser(req);
  const col = db().collection(getCollectionName('social_assist'));
  const mine = await findByField(col, 'userId', userId);
  const day = todayKey(Date.now());

  let rows = [];
  try {
    const query = isDevAccount(userId) ? {} : { isDev: false };
    const res = await col.where(query).orderBy('power', 'desc').limit(18).get();
    rows = res && Array.isArray(res.data) ? res.data : [];
  } catch (err) {
    console.warn('[social] assist list query fallback:', err && err.message ? err.message : err);
    const res = await col.limit(18).get();
    rows = res && Array.isArray(res.data) ? res.data : [];
  }

  const candidates = [];
  for (const r of rows) {
    if (!r || !r.userId || r.userId === userId) continue;
    if (!isDevAccount(userId) && isDevAccount(r.userId)) continue;
    candidates.push({
      uid: String(r.userId),
      name: cleanName(r.name),
      avatar: cleanAvatar(r.avatar),
      hero: cleanInt(r.hero, 0, 64, 0),
      heroLv: cleanInt(r.heroLv, 1, 100, 15),
      star: cleanInt(r.cleared, 0, 200, 0) >= 15 || cleanInt(r.heroLv, 1, 100, 1) >= 20 ? 4 : 3,
      power: cleanInt(r.power, 0, 99999999, 10000),
      tag: candidates.length < 2 ? '全服榜首' : '梁山豪侠',
    });
    if (candidates.length >= 10) break;
  }

  const sameDay = mine && mine.dividendDay === day;
  return {
    candidates,
    pendingDividend: mine ? cleanInt(mine.pendingDividend, 0, 9999, 0) : 0,
    helpedTotal: mine ? cleanInt(mine.helpedTotal, 0, 999999, 0) : 0,
    dividendClaimedToday: sameDay ? cleanInt(mine.dividendClaimedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0,
  };
}

async function handleSocialAssistBorrow(req) {
  const { userId } = requireUser(req);
  const body = req.body || {};
  const targetUid = String(body.targetUserId || '').trim();
  if (!targetUid || targetUid === userId || targetUid.startsWith('mentor_')) {
    return { credited: 0, skipped: 'non_player_or_self' };
  }
  // 严格 dev/prod 隔离：测试 anon 账号严禁向微信生产玩家刷分红
  if (isDevAccount(userId) && !isDevAccount(targetUid)) {
    return { credited: 0, skipped: 'dev_to_prod_blocked' };
  }

  const col = db().collection(getCollectionName('social_assist'));
  for (let attempt = 0; attempt < 2; attempt++) {
    const target = await findByField(col, 'userId', targetUid);
    if (!target || !target._id) {
      return { credited: 0, skipped: 'target_not_found' };
    }

    const now = Date.now();
    const day = todayKey(now);
    const sameDay = target.dividendDay === day;
    const borrowedList = sameDay && Array.isArray(target.borrowedByToday) ? target.borrowedByToday.slice(0, 32) : [];
    if (borrowedList.includes(userId)) {
      return { credited: 0, skipped: 'already_borrowed_today' };
    }

    const awardedToday = sameDay ? cleanInt(target.dividendAwardedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0;
    const claimedToday = sameDay ? cleanInt(target.dividendClaimedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0;
    const grant = Math.min(DIVIDEND_PER_HELP, Math.max(0, DIVIDEND_DAILY_CAP - awardedToday));
    if (grant <= 0) {
      return { credited: 0, skipped: 'daily_cap_reached' };
    }

    borrowedList.push(userId);
    const prevUpdatedAt = Number(target.updatedAt) || 0;
    const prevPending = cleanInt(target.pendingDividend, 0, 9999, 0);
    const nextPending = Math.min(DIVIDEND_DAILY_CAP * 4, prevPending + grant);
    const res = await col.where({ _id: target._id, updatedAt: prevUpdatedAt }).update({
      pendingDividend: nextPending,
      helpedTotal: cleanInt(target.helpedTotal, 0, 999999, 0) + 1,
      dividendDay: day,
      dividendAwardedToday: awardedToday + grant,
      // 跨天时同步把 dividendClaimedToday 归零，杜绝 Day-2 永久锁死！
      dividendClaimedToday: claimedToday,
      borrowedByToday: borrowedList,
      updatedAt: now,
    });
    if (updatedCount(res) > 0) {
      return { credited: grant, targetUserId: targetUid };
    }
  }
  return { credited: 0, skipped: 'concurrent_retry_exhausted' };
}

async function handleSocialDividendClaim(req) {
  const { userId } = requireUser(req);
  const col = db().collection(getCollectionName('social_assist'));
  const mine = await findByField(col, 'userId', userId);
  if (!mine || !mine._id) {
    return { claimed: 0, pendingDividend: 0, helpedTotal: 0, dividendClaimedToday: 0 };
  }

  const now = Date.now();
  const day = todayKey(now);
  const sameDay = mine.dividendDay === day;
  const awardedToday = sameDay ? cleanInt(mine.dividendAwardedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0;
  const claimedToday = sameDay ? cleanInt(mine.dividendClaimedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0;
  const borrowedList = sameDay && Array.isArray(mine.borrowedByToday) ? mine.borrowedByToday.slice(0, 32) : [];
  const pending = cleanInt(mine.pendingDividend, 0, 9999, 0);
  const claimable = Math.min(pending, Math.max(0, DIVIDEND_DAILY_CAP - claimedToday));

  if (claimable <= 0) {
    return {
      claimed: 0,
      pendingDividend: pending,
      helpedTotal: cleanInt(mine.helpedTotal, 0, 999999, 0),
      dividendClaimedToday: claimedToday,
    };
  }

  // 乐观锁原子扣减：双指连点/并发请求仅第一个能命中并领奖，绝不双发
  const prevUpdatedAt = Number(mine.updatedAt) || 0;
  const res = await col.where({ _id: mine._id, pendingDividend: pending, updatedAt: prevUpdatedAt }).update({
    pendingDividend: pending - claimable,
    dividendDay: day,
    // 跨天时同步把 awardedToday 与 borrowedByToday 归零
    dividendAwardedToday: awardedToday,
    dividendClaimedToday: claimedToday + claimable,
    borrowedByToday: borrowedList,
    updatedAt: now,
  });

  if (updatedCount(res) === 0) {
    const fresh = await findByField(col, 'userId', userId);
    const fSame = fresh && fresh.dividendDay === day;
    return {
      claimed: 0,
      pendingDividend: fresh ? cleanInt(fresh.pendingDividend, 0, 9999, 0) : 0,
      helpedTotal: fresh ? cleanInt(fresh.helpedTotal, 0, 999999, 0) : 0,
      dividendClaimedToday: fSame ? cleanInt(fresh.dividendClaimedToday, 0, DIVIDEND_DAILY_CAP, 0) : 0,
    };
  }

  return {
    claimed: claimable,
    pendingDividend: Math.max(0, pending - claimable),
    helpedTotal: cleanInt(mine.helpedTotal, 0, 999999, 0),
    dividendClaimedToday: claimedToday + claimable,
  };
}

// ---------------- 2. 三人聚义小队周宝箱 ----------------

function normalizeSquadDoc(doc, weekKey) {
  const rawMembers = Array.isArray(doc.members) ? doc.members : [];
  const sameWeek = String(doc.weekKey || '') === weekKey;
  const members = rawMembers.slice(0, SQUAD_MAX_MEMBERS).map((m) => ({
    userId: String(m.userId || ''),
    name: cleanName(m.name),
    avatar: cleanAvatar(m.avatar),
    hero: cleanInt(m.hero, 0, 64, 0),
    power: cleanInt(m.power, 0, 99999999, 0),
    valor: sameWeek ? cleanInt(m.valor, 0, 9999, 0) : 0,
    joinedAt: Number(m.joinedAt) || Date.now(),
  }));
  const teamValor = members.reduce((acc, m) => acc + m.valor, 0);
  return { members, teamValor, changedWeek: !sameWeek };
}

function formatSquadReply(doc, members, teamValor, weekKey) {
  return {
    inSquad: true,
    squadId: String(doc._id || doc.code || ''),
    code: String(doc.code || ''),
    weekKey,
    teamValor,
    members: members.map((m) => ({
      uid: m.userId,
      name: m.name,
      avatar: m.avatar,
      hero: m.hero,
      power: m.power,
      valor: m.valor,
    })),
  };
}

async function findMySquad(col, userId) {
  try {
    const res = await col.where({ memberIds: userId }).limit(1).get();
    if (res && Array.isArray(res.data) && res.data[0]) return res.data[0];
  } catch (err) {
    console.warn('[social] findMySquad memberIds warn:', err && err.message ? err.message : err);
  }
  return null;
}

async function removeUserFromSquadDoc(col, doc, userId, weekKey) {
  if (!doc || !doc._id) return;
  const { members } = normalizeSquadDoc(doc, weekKey);
  const remain = members.filter((m) => m.userId !== userId);
  if (remain.length === 0) {
    await col.doc(doc._id).remove();
    return;
  }
  const memberIds = remain.map((m) => m.userId);
  const teamValor = remain.reduce((a, m) => a + m.valor, 0);
  await col.doc(doc._id).update({
    weekKey,
    members: remain,
    memberIds,
    memberCount: memberIds.length,
    teamValor,
    updatedAt: Date.now(),
  });
}

async function handleSocialSquadState(req) {
  const { userId } = requireUser(req);
  const col = db().collection(getCollectionName('social_squad'));
  const weekKey = currentWeekKey(Date.now());
  const doc = await findMySquad(col, userId);
  if (!doc) return { inSquad: false, weekKey, teamValor: 0, members: [] };

  const { members, teamValor, changedWeek } = normalizeSquadDoc(doc, weekKey);
  if (changedWeek && doc._id) {
    await col.doc(doc._id).update({ weekKey, members, teamValor, updatedAt: Date.now() });
  }
  return formatSquadReply(doc, members, teamValor, weekKey);
}

async function handleSocialSquadCreate(req) {
  const { userId } = requireUser(req);
  const body = req.body || {};
  const col = db().collection(getCollectionName('social_squad'));
  const weekKey = currentWeekKey(Date.now());

  const existing = await findMySquad(col, userId);
  if (existing) {
    const { members, teamValor } = normalizeSquadDoc(existing, weekKey);
    return formatSquadReply(existing, members, teamValor, weekKey);
  }

  let code = generateSquadCode();
  for (let i = 0; i < 4; i++) {
    const dup = await findByField(col, 'code', code);
    if (!dup) break;
    code = generateSquadCode();
  }

  const now = Date.now();
  const selfMember = {
    userId,
    name: cleanName(body.name),
    avatar: cleanAvatar(body.avatar),
    hero: cleanInt(body.hero, 0, 64, 0),
    power: cleanInt(body.power, 0, 99999999, 0),
    valor: cleanInt(body.valor, 0, 9999, 0),
    joinedAt: now,
  };
  const newDoc = {
    code,
    weekKey,
    isDev: isDevAccount(userId),
    memberIds: [userId],
    memberCount: 1,
    members: [selfMember],
    teamValor: selfMember.valor,
    createdAt: now,
    updatedAt: now,
  };
  const added = await col.add(newDoc);
  newDoc._id = added && (added.id || added._id) ? (added.id || added._id) : code;
  return formatSquadReply(newDoc, newDoc.members, newDoc.teamValor, weekKey);
}

async function handleSocialSquadLeave(req) {
  const { userId } = requireUser(req);
  const col = db().collection(getCollectionName('social_squad'));
  const weekKey = currentWeekKey(Date.now());
  const existing = await findMySquad(col, userId);
  if (existing) {
    await removeUserFromSquadDoc(col, existing, userId, weekKey);
  }
  return { left: true, inSquad: false, weekKey, teamValor: 0, members: [] };
}

async function handleSocialSquadJoin(req) {
  const { userId } = requireUser(req);
  const body = req.body || {};
  const col = db().collection(getCollectionName('social_squad'));
  const weekKey = currentWeekKey(Date.now());
  const callerDev = isDevAccount(userId);
  const code = normalizeSquadCode(body.code);

  const existing = await findMySquad(col, userId);
  if (existing) {
    const { members: exMembers, teamValor: exValor } = normalizeSquadDoc(existing, weekKey);
    // 已在目标小队：幂等返回
    if (code && String(existing.code || '') === code) {
      return formatSquadReply(existing, exMembers, exValor, weekKey);
    }
    // 仅当明确输入好友小队码且当前只是 1 人独狼小队时，自动解散独狼队转入好友队；若已有真人队友，明确提示先退队
    if (code && exMembers.length === 1) {
      // 先确认目标小队存在且未满、同环境，再解散独狼队，避免退队后目标不存在两头空
      const checkTarget = await findByField(col, 'code', code);
      if (!checkTarget) throw httpError(404, 'SQUAD_NOT_FOUND', `未找到聚义小队 ${code}`);
      if (Boolean(checkTarget.isDev) !== callerDev) throw httpError(404, 'SQUAD_NOT_FOUND', `未找到聚义小队 ${code}`);
      const { members: tMem } = normalizeSquadDoc(checkTarget, weekKey);
      if (tMem.length >= SQUAD_MAX_MEMBERS) throw httpError(409, 'SQUAD_FULL', '该聚义小队已满 3 人');
      await removeUserFromSquadDoc(col, existing, userId, weekKey);
    } else if (code) {
      throw httpError(409, 'ALREADY_IN_SQUAD', `你已在小队 ${existing.code}，请先退出当前小队再加入 ${code}`);
    } else {
      return formatSquadReply(existing, exMembers, exValor, weekKey);
    }
  }

  for (let attempt = 0; attempt < 2; attempt++) {
    let target = null;
    if (code) {
      target = await findByField(col, 'code', code);
      if (!target || Boolean(target.isDev) !== callerDev) {
        throw httpError(404, 'SQUAD_NOT_FOUND', `未找到聚义小队 ${code}`);
      }
    } else if (body.quickMatch) {
      const _ = db().command;
      const res = await col
        .where({ isDev: callerDev, memberCount: _.lt(SQUAD_MAX_MEMBERS) })
        .orderBy('updatedAt', 'desc')
        .limit(5)
        .get();
      const candidates = res && Array.isArray(res.data) ? res.data : [];
      target = candidates.find((d) => Array.isArray(d.memberIds) && !d.memberIds.includes(userId) && d.memberIds.length < SQUAD_MAX_MEMBERS) || null;
      if (!target) {
        return handleSocialSquadCreate(req);
      }
    } else {
      throw httpError(400, 'BAD_SQUAD_CODE', '请输入 4 位小队口令（如 LS-8K9M）');
    }

    const { members } = normalizeSquadDoc(target, weekKey);
    if (members.some((m) => m.userId === userId)) {
      const teamValor = members.reduce((a, m) => a + m.valor, 0);
      return formatSquadReply(target, members, teamValor, weekKey);
    }
    if (members.length >= SQUAD_MAX_MEMBERS) {
      throw httpError(409, 'SQUAD_FULL', '该聚义小队已满 3 人');
    }

    const now = Date.now();
    const prevCount = Number(target.memberCount) || members.length;
    const prevUpdatedAt = Number(target.updatedAt) || 0;
    members.push({
      userId,
      name: cleanName(body.name),
      avatar: cleanAvatar(body.avatar),
      hero: cleanInt(body.hero, 0, 64, 0),
      power: cleanInt(body.power, 0, 99999999, 0),
      valor: cleanInt(body.valor, 0, 9999, 0),
      joinedAt: now,
    });
    const memberIds = members.map((m) => m.userId);
    const teamValor = members.reduce((a, m) => a + m.valor, 0);
    // 乐观锁：防 2 名好友同时点微信群卡片导致覆盖踢人或超 3 人上限
    const res = await col.where({ _id: target._id, memberCount: prevCount, updatedAt: prevUpdatedAt }).update({
      weekKey,
      members,
      memberIds,
      memberCount: memberIds.length,
      teamValor,
      updatedAt: now,
    });
    if (updatedCount(res) > 0) {
      return formatSquadReply(target, members, teamValor, weekKey);
    }
  }
  throw httpError(409, 'SQUAD_BUSY', '小队人数变动频繁，请重试一次');
}

async function handleSocialSquadProgress(req) {
  const { userId } = requireUser(req);
  const body = req.body || {};
  const col = db().collection(getCollectionName('social_squad'));
  const weekKey = currentWeekKey(Date.now());

  const doc = await findMySquad(col, userId);
  if (!doc || !doc._id) {
    return { inSquad: false, weekKey, teamValor: 0, members: [] };
  }

  const { members } = normalizeSquadDoc(doc, weekKey);
  const incomingValor = cleanInt(body.valor, 0, 9999, 0);
  const incomingPower = cleanInt(body.power, 0, 99999999, 0);
  const hasHero = body.hero !== undefined && body.hero !== null && body.hero !== '';
  const incomingHero = hasHero ? cleanInt(body.hero, 0, 64, 0) : -1;
  const incomingName = cleanName(body.name);
  const incomingAvatar = cleanAvatar(body.avatar);

  for (const m of members) {
    if (m.userId === userId) {
      if (incomingValor > m.valor) m.valor = incomingValor;
      if (incomingPower > 0) m.power = incomingPower;
      if (incomingHero >= 0) m.hero = incomingHero;
      if (incomingName && incomingName !== '梁山好汉') m.name = incomingName;
      if (incomingAvatar) m.avatar = incomingAvatar;
      break;
    }
  }
  const teamValor = members.reduce((a, m) => a + m.valor, 0);
  await col.doc(doc._id).update({
    weekKey,
    members,
    teamValor,
    updatedAt: Date.now(),
  });
  return formatSquadReply(doc, members, teamValor, weekKey);
}

module.exports = {
  handleSocialAssistPublish,
  handleSocialAssistList,
  handleSocialAssistBorrow,
  handleSocialDividendClaim,
  handleSocialSquadState,
  handleSocialSquadCreate,
  handleSocialSquadJoin,
  handleSocialSquadLeave,
  handleSocialSquadProgress,
};
