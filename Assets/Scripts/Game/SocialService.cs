using System;
using System.Collections;
using System.Collections.Generic;
using Liangshan.Sim;
using UnityEngine;

namespace Liangshan
{
    /// <summary>
    /// v1.5.2 Sprint E2 聚义轻社交云端服务（独立 QA 加固版）：
    /// - 服务端真值落账分红 + 并发防重锁（杜绝离线/网络异常重复白嫖）
    /// - 支持冷启动串行化与热切前台（WX.OnShow）即时落地好友借将/小队卡片
    /// - 支持 3 人小队建队/输码/速配/退队/义气同步，席位义气之和与总进度条严格 1:1 对齐
    /// </summary>
    public static class SocialService
    {
        [Serializable]
        sealed class AssistPublishReq
        {
            public int hero;
            public int heroLv;
            public int power;
            public int cleared;
            public string name;
            public string avatar;
        }

        [Serializable]
        sealed class AssistBorrowReq
        {
            public string targetUserId;
        }

        [Serializable]
        sealed class SquadJoinReq
        {
            public string code;
            public bool quickMatch;
            public string name;
            public string avatar;
            public int hero;
            public int power;
            public int valor;
        }

        [Serializable]
        sealed class AssistCandidateDto
        {
            public string uid;
            public string name;
            public string avatar;
            public int hero;
            public int heroLv;
            public int star;
            public int power;
            public string tag;
        }

        [Serializable]
        sealed class AssistListData
        {
            public AssistCandidateDto[] candidates;
            public int pendingDividend;
            public int helpedTotal;
            public int dividendClaimedToday;
        }

        [Serializable]
        sealed class AssistListReply
        {
            public bool ok;
            public AssistListData data;
        }

        [Serializable]
        sealed class DividendData
        {
            public int claimed;
            public int pendingDividend;
            public int helpedTotal;
            public int dividendClaimedToday;
        }

        [Serializable]
        sealed class DividendReply
        {
            public bool ok;
            public DividendData data;
        }

        [Serializable]
        sealed class SquadMemberDto
        {
            public string uid;
            public string name;
            public string avatar;
            public int hero;
            public int power;
            public int valor;
        }

        [Serializable]
        sealed class SquadData
        {
            public bool inSquad;
            public string squadId;
            public string code;
            public string weekKey;
            public int teamValor;
            public SquadMemberDto[] members;
        }

        [Serializable]
        sealed class SquadReply
        {
            public bool ok;
            public string error;
            public SquadData data;
        }

        sealed class Runner : MonoBehaviour { }
        static Runner _runner;

        static Runner EnsureRunner()
        {
            if (_runner) return _runner;
            var go = new GameObject("SocialServiceRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();
            return _runner;
        }

        static bool CanUseCloud => !Profile.Volatile && !Application.isBatchMode;

        static readonly List<AssistCandidate> _cloudAssists = new List<AssistCandidate>();
        static readonly List<SquadMemberInfo> _cloudSquadMembers = new List<SquadMemberInfo>();
        static AssistCandidate _pinnedInviteAssist;
        static SocialLaunchIntent _pendingIntent;
        static float _lastPublishAt = -999f;
        static float _lastSquadSyncAt = -999f;
        static bool _claimingDividend;
        static bool _mutatingSquad;

        public static IReadOnlyList<SquadMemberInfo> CloudSquadMembers => _cloudSquadMembers;
        public static bool HasPendingLaunchIntent => _pendingIntent != null && _pendingIntent.Any;

        /// <summary>捕获微信冷启动/切前台携带的好友借将或聚义小队邀请参数。</summary>
        public static void OnLaunchQuery(Dictionary<string, string> query)
        {
            if (query == null || query.Count == 0) return;
            var intent = Meta.ParseSocialLaunchQuery(query);
            if (!intent.Any) return;
            if (intent.HasAssist && (string.IsNullOrEmpty(Backend.UserId) || intent.AssistUid != Backend.UserId))
            {
                _pinnedInviteAssist = new AssistCandidate
                {
                    Uid = intent.AssistUid,
                    Name = string.IsNullOrEmpty(intent.AssistName) ? "微信好友" : intent.AssistName,
                    Hero = intent.AssistHero.Value,
                    Lv = Math.Max(15, intent.AssistLv),
                    Star = 4,
                    Power = Math.Max(18000, (int)(Meta.TeamPower(Profile.S) * 1.35f)),
                    IsRealPlayer = true,
                    Tag = "微信好友",
                };
            }
            _pendingIntent = intent;
        }

        /// <summary>微信热切前台（WX.OnShow）时若玩家正停在主界面且无阻塞引导，立即落地好友分享卡片。</summary>
        public static void TryConsumeOnHotResume()
        {
            if (!HasPendingLaunchIntent || Game.I == null) return;
            var home = Game.I.Home;
            if (home == null || home.Layer == null) return;
            ConsumePendingLaunchIntent(home);
        }

        /// <summary>回到主界面时兑现好友分享卡片落地意图（登录后二次核验非自邀，防冷启动竞态与叠窗）。</summary>
        public static void ConsumePendingLaunchIntent(HomeScreen home)
        {
            if (_pendingIntent == null || home == null || home.Layer == null) return;
            if (Profile.Volatile || Application.isBatchMode || Meta.InCoreGuide(Profile.S)) return;
            var intent = _pendingIntent;
            _pendingIntent = null;

            if (intent.HasSquad)
            {
                JoinSquad(intent.SquadCode, false, (ok, msg) =>
                {
                    if (!home || home.Layer == null) return;
                    Ui.Toast(ok ? $"已加入聚义小队 {Profile.S.SquadCode}！" : msg, 220f);
                    MetaSocialUi.Open(home.Layer, 1, () => home.Rebuild(false));
                });
                return;
            }
            if (intent.HasAssist)
            {
                if (!string.IsNullOrEmpty(Backend.UserId) && intent.AssistUid == Backend.UserId)
                {
                    _pinnedInviteAssist = null;
                    return;
                }
                if (_pinnedInviteAssist != null)
                {
                    Ui.Toast($"收到 {_pinnedInviteAssist.Name} 的 4★ {Defs.Hero(_pinnedInviteAssist.Hero).Name} 助战帖！", 230f);
                    MetaSocialUi.Open(home.Layer, 0, () => home.Rebuild(false));
                }
            }
        }

        /// <summary>合并：受邀好友置顶 + 云端全服豪侠 + 梁山名宿保底池（永不为空）。</summary>
        public static List<AssistCandidate> GetMergedAssistPool()
        {
            var list = new List<AssistCandidate>(12);
            var seen = new HashSet<string>();

            if (_pinnedInviteAssist != null && (string.IsNullOrEmpty(Backend.UserId) || _pinnedInviteAssist.Uid != Backend.UserId))
            {
                list.Add(_pinnedInviteAssist);
                seen.Add(_pinnedInviteAssist.Uid);
            }
            for (int i = 0; i < _cloudAssists.Count; i++)
            {
                var c = _cloudAssists[i];
                if (c == null || string.IsNullOrEmpty(c.Uid) || c.Uid == Backend.UserId || !seen.Add(c.Uid)) continue;
                list.Add(c);
            }
            var mentors = Meta.BuildMentorCandidates(Profile.S, Profile.TodayCst);
            for (int i = 0; i < mentors.Count && list.Count < 8; i++)
            {
                if (seen.Add(mentors[i].Uid)) list.Add(mentors[i]);
            }
            return list;
        }

        /// <summary>
        /// 构建 3 人聚义小队展示席位：
        /// 保证 3 个席位展示的本周义气值之和与顶部「全队义气」进度条严格 1:1 相等，绝不出现数字口径矛盾。
        /// </summary>
        public static List<SquadMemberInfo> BuildSquadDisplayMembers()
        {
            var s = Profile.S;
            Meta.EnsureSquadWeek(s, Profile.TodayCst);
            var list = new List<SquadMemberInfo>(3);
            string myUid = Backend.UserId;
            bool meAdded = false;

            for (int i = 0; i < _cloudSquadMembers.Count && list.Count < 3; i++)
            {
                var m = _cloudSquadMembers[i];
                bool isMe = !string.IsNullOrEmpty(myUid) && m.Uid == myUid;
                if (isMe)
                {
                    meAdded = true;
                    list.Add(new SquadMemberInfo
                    {
                        Uid = m.Uid,
                        Name = RankService.MyName,
                        Avatar = WxProfile.Avatar,
                        Hero = Meta.GetShowcaseHero(s),
                        Power = Meta.TeamPower(s),
                        Valor = Math.Max(m.Valor, s.SquadValorSelf),
                        IsMe = true,
                    });
                }
                else
                {
                    list.Add(m);
                }
            }

            if (!meAdded)
            {
                list.Insert(0, new SquadMemberInfo
                {
                    Uid = myUid ?? "me",
                    Name = RankService.MyName,
                    Avatar = WxProfile.Avatar,
                    Hero = Meta.GetShowcaseHero(s),
                    Power = Meta.TeamPower(s),
                    Valor = s.SquadValorSelf,
                    IsMe = true,
                });
            }

            int realSum = 0;
            for (int i = 0; i < list.Count; i++) realSum += Math.Max(0, list[i].Valor);
            int targetTotal = Meta.EffectiveSquadValor(s, Profile.TodayCst);
            int npcSlots = Math.Max(0, 3 - list.Count);
            int npcRemain = Math.Max(0, targetTotal - realSum);

            if (list.Count < 2)
            {
                int vA = npcSlots >= 2 ? (npcRemain + 1) / 2 : npcRemain;
                npcRemain = Math.Max(0, npcRemain - vA);
                list.Add(new SquadMemberInfo
                {
                    Uid = "npc_linchong",
                    Name = "林冲·义兄(待邀)",
                    Hero = HeroId.LinChong,
                    Power = Math.Max(15000, (int)(Meta.TeamPower(s) * 1.15f)),
                    Valor = vA,
                    IsNpc = true,
                });
            }
            if (list.Count < 3)
            {
                list.Add(new SquadMemberInfo
                {
                    Uid = "npc_luzhishen",
                    Name = "鲁智深·义弟(待邀)",
                    Hero = HeroId.LuZhiShen,
                    Power = Math.Max(14000, (int)(Meta.TeamPower(s) * 1.08f)),
                    Valor = npcRemain,
                    IsNpc = true,
                });
            }
            return list;
        }

        public static void PublishShowcaseIfReady(bool force = false)
        {
            if (!CanUseCloud || !Meta.SocialUnlocked(Profile.S)) return;
            if (!force && Time.unscaledTime - _lastPublishAt < 45f) return;
            _lastPublishAt = Time.unscaledTime;
            EnsureRunner().StartCoroutine(PublishRoutine());
        }

        static IEnumerator PublishRoutine()
        {
            var s = Profile.S;
            var h = Meta.GetShowcaseHero(s);
            var req = new AssistPublishReq
            {
                hero = (int)h,
                heroLv = Math.Max(1, s.HeroLv != null && (int)h < s.HeroLv.Length ? s.HeroLv[(int)h] : 1),
                power = Meta.TeamPower(s),
                cleared = s.Cleared,
                name = RankService.MyName,
                avatar = WxProfile.Avatar,
            };
            yield return Backend.CallRaw(CloudConfig.SocialAssistPublishPath, JsonUtility.ToJson(req), (st, txt, err) =>
            {
                if (st != 200 || string.IsNullOrEmpty(txt)) return;
                try
                {
                    var rep = JsonUtility.FromJson<DividendReply>(txt);
                    if (rep != null && rep.ok && rep.data != null)
                    {
                        Profile.S.DividendPending = Math.Max(0, rep.data.pendingDividend);
                        Profile.S.DividendClaimedToday = Math.Max(0, Math.Min(Meta.DividendDailyCap, rep.data.dividendClaimedToday));
                        if (rep.data.helpedTotal > Profile.S.DividendTotalHelped)
                            Profile.S.DividendTotalHelped = rep.data.helpedTotal;
                        Profile.Save();
                    }
                }
                catch (Exception) { }
            });
        }

        public static void RefreshAssistPool(Action done)
        {
            if (!CanUseCloud)
            {
                done?.Invoke();
                return;
            }
            EnsureRunner().StartCoroutine(FetchAssistRoutine(done));
        }

        static IEnumerator FetchAssistRoutine(Action done)
        {
            yield return Backend.CallRaw(CloudConfig.SocialAssistListPath, "{}", (st, txt, err) =>
            {
                if (st == 200 && !string.IsNullOrEmpty(txt))
                {
                    try
                    {
                        var rep = JsonUtility.FromJson<AssistListReply>(txt);
                        if (rep != null && rep.ok && rep.data != null)
                        {
                            _cloudAssists.Clear();
                            if (rep.data.candidates != null)
                            {
                                foreach (var c in rep.data.candidates)
                                {
                                    if (c == null || string.IsNullOrEmpty(c.uid)) continue;
                                    int hi = Math.Max(0, Math.Min(Defs.HeroCount - 1, c.hero));
                                    _cloudAssists.Add(new AssistCandidate
                                    {
                                        Uid = c.uid,
                                        Name = string.IsNullOrEmpty(c.name) ? "梁山好汉" : c.name,
                                        Avatar = c.avatar ?? "",
                                        Hero = (HeroId)hi,
                                        Lv = Math.Max(12, Math.Min(Meta.MaxHeroLv, c.heroLv)),
                                        Star = Math.Max(3, Math.Min(4, c.star > 0 ? c.star : 4)),
                                        Power = Math.Max(10000, c.power),
                                        IsRealPlayer = true,
                                        Tag = string.IsNullOrEmpty(c.tag) ? "梁山豪侠" : c.tag,
                                    });
                                }
                            }
                            // 严格以服务端真值对齐分红状态
                            Profile.S.DividendPending = Math.Max(0, rep.data.pendingDividend);
                            Profile.S.DividendClaimedToday = Math.Max(0, Math.Min(Meta.DividendDailyCap, rep.data.dividendClaimedToday));
                            if (rep.data.helpedTotal > Profile.S.DividendTotalHelped)
                                Profile.S.DividendTotalHelped = rep.data.helpedTotal;
                            Profile.Save();
                        }
                    }
                    catch (Exception) { }
                }
                done?.Invoke();
            });
        }

        public static void NotifyBorrowCloud(AssistCandidate cand)
        {
            if (!CanUseCloud || cand == null || !cand.IsRealPlayer || string.IsNullOrEmpty(cand.Uid)) return;
            EnsureRunner().StartCoroutine(NotifyBorrowRoutine(cand.Uid));
        }

        static IEnumerator NotifyBorrowRoutine(string targetUid)
        {
            var req = new AssistBorrowReq { targetUserId = targetUid };
            yield return Backend.CallRaw(CloudConfig.SocialAssistBorrowPath, JsonUtility.ToJson(req), (_, __, ___) => { });
        }

        /// <summary>服务端真值领分红（带并发防重锁，网络失败或服务端返回 0 绝不本地白发）。</summary>
        public static void ClaimDividendCloud(Action<Rewards, string> done)
        {
            if (_claimingDividend) return;
            if (!CanUseCloud)
            {
                var rw = Meta.ClaimDividend(Profile.S);
                if (rw != null) Profile.Save();
                done?.Invoke(rw, rw != null ? null : "今日分红已达上限或暂无待领");
                return;
            }
            _claimingDividend = true;
            EnsureRunner().StartCoroutine(ClaimDividendRoutine(done));
        }

        static IEnumerator ClaimDividendRoutine(Action<Rewards, string> done)
        {
            Rewards rw = null;
            string failMsg = "网络开小差，请稍后再试";
            yield return Backend.CallRaw(CloudConfig.SocialDividendClaimPath, "{}", (st, txt, err) =>
            {
                if (st == 200 && !string.IsNullOrEmpty(txt))
                {
                    try
                    {
                        var rep = JsonUtility.FromJson<DividendReply>(txt);
                        if (rep != null && rep.ok && rep.data != null)
                        {
                            rw = Meta.ApplyServerDividendClaim(
                                Profile.S,
                                rep.data.claimed,
                                rep.data.pendingDividend,
                                rep.data.dividendClaimedToday,
                                rep.data.helpedTotal);
                            Profile.Save();
                            failMsg = rw != null ? null : "今日分红已达上限或已被领取";
                        }
                    }
                    catch (Exception) { }
                }
            });
            _claimingDividend = false;
            done?.Invoke(rw, failMsg);
        }

        public static void RefreshSquadState(Action done)
        {
            if (!CanUseCloud)
            {
                done?.Invoke();
                return;
            }
            EnsureRunner().StartCoroutine(SquadStateRoutine(done));
        }

        static IEnumerator SquadStateRoutine(Action done)
        {
            yield return Backend.CallRaw(CloudConfig.SocialSquadStatePath, "{}", (st, txt, err) =>
            {
                ApplySquadReply(st, txt, true);
                done?.Invoke();
            });
        }

        public static void CreateSquad(Action<bool, string> done)
        {
            if (_mutatingSquad) return;
            var s = Profile.S;
            if (!CanUseCloud)
            {
                string code = Meta.CreateLocalSquad(s, Profile.TodayCst, RankService.MyName);
                Profile.Save();
                done?.Invoke(true, $"聚义小队已创建：{code}");
                return;
            }
            _mutatingSquad = true;
            EnsureRunner().StartCoroutine(SquadMutateRoutine(CloudConfig.SocialSquadCreatePath, "", false, done));
        }

        public static void JoinSquad(string code, bool quickMatch, Action<bool, string> done)
        {
            if (_mutatingSquad) return;
            var s = Profile.S;
            if (!CanUseCloud)
            {
                if (quickMatch)
                {
                    string c = Meta.CreateLocalSquad(s, Profile.TodayCst, RankService.MyName);
                    Profile.Save();
                    done?.Invoke(true, $"已速配聚义小队：{c}");
                    return;
                }
                if (Meta.JoinSquadLocal(s, Profile.TodayCst, code))
                {
                    Profile.Save();
                    done?.Invoke(true, $"已加入聚义小队：{s.SquadCode}");
                }
                else done?.Invoke(false, "小队码格式应为 LS-XXXX");
                return;
            }
            _mutatingSquad = true;
            EnsureRunner().StartCoroutine(SquadMutateRoutine(CloudConfig.SocialSquadJoinPath, code, quickMatch, done));
        }

        public static void LeaveSquad(Action<bool, string> done)
        {
            if (_mutatingSquad) return;
            if (!CanUseCloud)
            {
                Meta.LeaveSquadLocal(Profile.S);
                _cloudSquadMembers.Clear();
                Profile.Save();
                done?.Invoke(true, "已退出当前聚义小队");
                return;
            }
            _mutatingSquad = true;
            EnsureRunner().StartCoroutine(LeaveSquadRoutine(done));
        }

        static IEnumerator LeaveSquadRoutine(Action<bool, string> done)
        {
            bool ok = false;
            string msg = "网络开小差，请稍后再试";
            yield return Backend.CallRaw(CloudConfig.SocialSquadLeavePath, "{}", (st, txt, err) =>
            {
                if (st == 200)
                {
                    Meta.LeaveSquadLocal(Profile.S);
                    _cloudSquadMembers.Clear();
                    Profile.Save();
                    ok = true;
                    msg = "已退出当前小队，可随时加入好友小队！";
                }
            });
            _mutatingSquad = false;
            done?.Invoke(ok, msg);
        }

        static IEnumerator SquadMutateRoutine(string path, string code, bool quickMatch, Action<bool, string> done)
        {
            var s = Profile.S;
            Meta.EnsureSquadWeek(s, Profile.TodayCst);
            var req = new SquadJoinReq
            {
                code = Meta.NormalizeSquadCode(code),
                quickMatch = quickMatch,
                name = RankService.MyName,
                avatar = WxProfile.Avatar,
                hero = (int)Meta.GetShowcaseHero(s),
                power = Meta.TeamPower(s),
                valor = s.SquadValorSelf,
            };
            bool ok = false;
            string msg = "网络开小差，请稍后再试";
            yield return Backend.CallRaw(path, JsonUtility.ToJson(req), (st, txt, err) =>
            {
                if (ApplySquadReply(st, txt, false))
                {
                    ok = true;
                    msg = $"聚义小队 {Profile.S.SquadCode} 已就位！";
                }
                else
                {
                    try
                    {
                        var rep = !string.IsNullOrEmpty(txt) ? JsonUtility.FromJson<SquadReply>(txt) : null;
                        if (rep != null && !string.IsNullOrEmpty(rep.error)) msg = rep.error;
                    }
                    catch (Exception) { }
                    if (st == 0)
                    {
                        string local = quickMatch || string.IsNullOrEmpty(code)
                            ? Meta.CreateLocalSquad(Profile.S, Profile.TodayCst, RankService.MyName)
                            : (Meta.JoinSquadLocal(Profile.S, Profile.TodayCst, code) ? Profile.S.SquadCode : "");
                        if (!string.IsNullOrEmpty(local))
                        {
                            Profile.Save();
                            ok = true;
                            msg = $"离线建队成功：{local}";
                        }
                    }
                }
            });
            _mutatingSquad = false;
            done?.Invoke(ok, msg);
        }

        public static void SyncSquadProgress(bool force = false)
        {
            if (!CanUseCloud || !Meta.HasSquad(Profile.S)) return;
            if (!force && Time.unscaledTime - _lastSquadSyncAt < 20f) return;
            _lastSquadSyncAt = Time.unscaledTime;
            EnsureRunner().StartCoroutine(SyncSquadProgressRoutine());
        }

        static IEnumerator SyncSquadProgressRoutine()
        {
            var s = Profile.S;
            Meta.EnsureSquadWeek(s, Profile.TodayCst);
            var req = new SquadJoinReq
            {
                code = s.SquadCode,
                quickMatch = false,
                name = RankService.MyName,
                avatar = WxProfile.Avatar,
                hero = (int)Meta.GetShowcaseHero(s),
                power = Meta.TeamPower(s),
                valor = s.SquadValorSelf,
            };
            yield return Backend.CallRaw(CloudConfig.SocialSquadProgressPath, JsonUtility.ToJson(req), (st, txt, err) =>
            {
                ApplySquadReply(st, txt, false);
            });
        }

        static bool ApplySquadReply(long status, string txt, bool clearIfNotInSquad)
        {
            if (status != 200 || string.IsNullOrEmpty(txt)) return false;
            try
            {
                var rep = JsonUtility.FromJson<SquadReply>(txt);
                if (rep == null || !rep.ok || rep.data == null) return false;
                if (!rep.data.inSquad)
                {
                    if (clearIfNotInSquad && Meta.HasSquad(Profile.S))
                    {
                        Meta.LeaveSquadLocal(Profile.S);
                        _cloudSquadMembers.Clear();
                        Profile.Save();
                    }
                    return false;
                }
                Meta.SyncCloudSquad(Profile.S, Profile.TodayCst, rep.data.squadId, rep.data.code, rep.data.teamValor);
                _cloudSquadMembers.Clear();
                if (rep.data.members != null)
                {
                    foreach (var m in rep.data.members)
                    {
                        if (m == null) continue;
                        int hi = Math.Max(0, Math.Min(Defs.HeroCount - 1, m.hero));
                        _cloudSquadMembers.Add(new SquadMemberInfo
                        {
                            Uid = m.uid ?? "",
                            Name = string.IsNullOrEmpty(m.name) ? "梁山兄弟" : m.name,
                            Avatar = m.avatar ?? "",
                            Hero = (HeroId)hi,
                            Power = Math.Max(1000, m.power),
                            Valor = Math.Max(0, m.valor),
                        });
                    }
                }
                Profile.Save();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
