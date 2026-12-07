#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define LIANGSHAN_WX
#endif
using System;
using System.Collections;
using System.Text;
using Liangshan.Sim;
using UnityEngine;
using UnityEngine.UI;
#if LIANGSHAN_WX
using WeChatWASM;
#endif

namespace Liangshan
{
    /// <summary>
    /// 微信昵称和头像。只有玩家点授权并同意后才写入，用来上榜。
    /// 没授权时排行榜继续用「梁山·」加四位数，不再接受自己起的名号。
    /// </summary>
    public static class WxProfile
    {
        const string PrefKey = "biehuang_wx_profile";
        const string RetiredKey = "biehuang_nick_retired";

        [Serializable]
        class Stored
        {
            public string nick = "";
            public string avatar = "";
        }

        static Stored _local;
        static Font _sysFont;
        static bool _sysFontAsked;
        static bool _sysFontDone;
        static Action<Font> _sysFontWait;
        static int _coverGen;
        static Host _host;

        /// <summary>本会话内微信官方隐私保护指引是否已通过（启动、头像授权、游戏圈共用单一真相）。</summary>
        public static bool PrivacyAgreed { get; private set; }

        /// <summary>最近一次微信隐私接口失败原因，供诊断弹窗与游戏圈提示区分后台未声明与用户拒绝。</summary>
        public static string LastPrivacyErr { get; private set; } = "";

        /// <summary>当隐私敏感接口返回 privacy permission is not authorized 时重置缓存，允许下次重新拉起隐私弹窗。</summary>
        public static void ResetPrivacyAgreed() => PrivacyAgreed = false;

        static bool _privacyBusy;
        static Action<bool> _privacyWait;
        static int _privacySeq;
        static bool _shareInstalled;
        static bool _launchSceneHooked;
        static Action _pendingShareReward;

        /// <summary>当前会话识别到的微信启动/切前台场景值（如 1089 聊天下拉、1104 我的小程序、1023 桌面图标）。</summary>
        public static int LaunchScene { get; private set; }

        /// <summary>QA 视觉验收与自动化单测专用场景覆盖（-1 表示使用真实场景值）。</summary>
        public static int QaForceRevisitScene = -1;

        /// <summary>当前玩家是否由微信下拉 / 我的小程序 / 桌面快捷图标等复访入口进入。</summary>
        public static bool IsFromRevisitShortcut =>
            Meta.IsRevisitLaunchScene(QaForceRevisitScene >= 0 ? QaForceRevisitScene : LaunchScene);

        /// <summary>构造携带邀请人归因参数的分享 Query（与 publish_sdk 的 inviter_id / share_scene 归因解析严格对齐）。</summary>
        public static string BuildShareQuery(string scene)
        {
            string uid = !string.IsNullOrEmpty(Backend.UserId) ? Backend.UserId : "";
            string sc = string.IsNullOrEmpty(scene) ? "wx_menu" : scene;
            return string.IsNullOrEmpty(uid)
                ? $"share_scene={Uri.EscapeDataString(sc)}"
                : $"inviter_id={Uri.EscapeDataString(uid)}&share_scene={Uri.EscapeDataString(sc)}";
        }

        /// <summary>读取微信冷启动场景并挂接切前台场景刷新（确保玩家中途从下拉进入时实时点亮复访礼）。</summary>
        public static void EnsureLaunchScene()
        {
            if (_launchSceneHooked) return;
            _launchSceneHooked = true;
#if LIANGSHAN_WX
            try
            {
                var opt = WX.GetLaunchOptionsSync();
                if (opt != null && opt.scene > 0)
                    LaunchScene = Convert.ToInt32(opt.scene);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxLaunch] getLaunchOptionsSync failed: " + e.Message);
            }
            try
            {
                WX.OnShow(res =>
                {
                    if (res != null && res.scene > 0)
                        LaunchScene = Convert.ToInt32(res.scene);
                    if (_pendingShareReward != null)
                    {
                        var cb = _pendingShareReward;
                        _pendingShareReward = null;
                        cb();
                    }
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxLaunch] onShow hook failed: " + e.Message);
            }
#endif
        }

        static readonly string[] DefaultShareTitles =
        {
            "梁山好汉集结！来看看你能闯到第几关？",
            "宋江别慌张！百关水泊塔防等你来破阵！",
            "四位好汉守寨门，你的战力能上全服榜吗？",
        };

        /// <summary>启动时注册微信右上角转发菜单与默认转发卡片（统一携带 inviter_id 裂变归因参数）。</summary>
        public static void InstallShare()
        {
            EnsureLaunchScene();
            if (_shareInstalled) return;
            _shareInstalled = true;
#if LIANGSHAN_WX
            try
            {
                WX.ShowShareMenu(new ShowShareMenuOption
                {
                    menus = new[] { "shareAppMessage", "shareTimeline" },
                });
                string Pick() => DefaultShareTitles[UnityEngine.Random.Range(0, DefaultShareTitles.Length)];
                WX.OnShareAppMessage(new WXShareAppMessageParam
                {
                    title = Pick(),
                    imageUrl = "images/background.jpg",
                    query = BuildShareQuery("wx_menu"),
                }, done =>
                {
                    Analytics.Share("wx_menu");
                    done(new WXShareAppMessageParam
                    {
                        title = Pick(),
                        imageUrl = "images/background.jpg",
                        query = BuildShareQuery("wx_menu"),
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxShare] install failed: " + e.Message);
            }
#endif
        }

        /// <summary>拉起携带裂变归因参数的微信好友分享，并在玩家切回游戏时兑现体面奖励（合规零“假失败”拦截）。</summary>
        public static void ShareWithReward(string scene, string title, Action onShared, bool captureScreen = false)
        {
            EnsureLaunchScene();
            string sc = string.IsNullOrEmpty(scene) ? "invite" : scene;
            string msg = string.IsNullOrEmpty(title) ? DefaultShareTitles[0] : title;
            Analytics.Share(sc);
#if LIANGSHAN_WX
            try
            {
                _pendingShareReward = onShared;
                var opt = new ShareAppMessageOption
                {
                    title = msg,
                    query = BuildShareQuery(sc),
                };
                if (!captureScreen) opt.imageUrl = "images/background.jpg";
                WX.ShareAppMessage(opt);
            }
            catch (Exception e)
            {
                _pendingShareReward = null;
                Debug.LogWarning("[WxShare] shareWithReward failed: " + e.Message);
                Ui.Toast("拉起微信分享失败，请稍后再试", 220f);
            }
#else
            GUIUtility.systemCopyBuffer = msg;
            onShared?.Invoke();
#endif
        }

        /// <summary>主动拉起微信分享（不传 imageUrl 时微信自动截取当前排行榜实时画面作为 5:4 战绩图）。</summary>
        public static void ShareRank(string title)
        {
            string msg = string.IsNullOrEmpty(title) ? DefaultShareTitles[0] : title;
#if LIANGSHAN_WX
            try
            {
                Analytics.Share("rank");
                WX.ShareAppMessage(new ShareAppMessageOption
                {
                    title = msg,
                    query = BuildShareQuery("rank"),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxShare] shareRank failed: " + e.Message);
                Ui.Toast("拉起微信分享失败，请用右上角「···」转发", 220f);
            }
#else
            GUIUtility.systemCopyBuffer = msg;
            Ui.Toast("已复制战绩分享文案（手机微信可直接转发截图）", 220f);
#endif
        }

        /// <summary>复制到系统剪贴板。微信里 Unity 的内部剪贴板到不了聊天窗口，必须走 wx.setClipboardData。成功时微信自己弹「内容已复制」。</summary>
        public static void CopyText(string text, Action failed)
        {
            if (string.IsNullOrEmpty(text))
            {
                failed?.Invoke();
                return;
            }
#if LIANGSHAN_WX
            try
            {
                WX.SetClipboardData(new SetClipboardDataOption
                {
                    data = text,
                    fail = r =>
                    {
                        Debug.LogWarning("[Wx] setClipboardData " + (r != null ? r.errMsg : ""));
                        failed?.Invoke();
                    },
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Wx] setClipboardData " + e.Message);
                failed?.Invoke();
            }
#else
            GUIUtility.systemCopyBuffer = text;
#endif
        }

        static bool HasActiveButton
        {
            get
            {
#if LIANGSHAN_WX
                return _btn != null;
#else
                return false;
#endif
            }
        }
        public static bool CanAsk
        {
            get
            {
#if LIANGSHAN_WX
                return true;
#else
                return false;
#endif
            }
        }

        public static bool HasNick
        {
            get { return Nick.Length > 0; }
        }

        /// <summary>授权到的微信昵称。没有、或只拿到「微信用户」时为空。</summary>
        public static string Nick
        {
            get
            {
                Load();
                if (_local.nick.Length > 0) return _local.nick;
                var s = Profile.S;
                if (s == null) return "";
                string nick = Clean(s.Nick);
                if (nick.Length == 0 || nick == "微信用户" || Https(s.Avatar).Length == 0) return "";
                return nick;
            }
        }

        public static string Avatar
        {
            get
            {
                Load();
                if (_local.avatar.Length > 0) return _local.avatar;
                return Nick.Length > 0 ? Https(Profile.S != null ? Profile.S.Avatar : "") : "";
            }
        }

        /// <summary>把本机授权写回存档；云端档带了头像、本机还没有时记到本机。</summary>
        public static void Adopt(SaveData s)
        {
            if (s == null) return;
            Load();
            if (_local.nick.Length > 0)
            {
                s.Nick = _local.nick;
                s.Avatar = _local.avatar;
                return;
            }
            string nick = Clean(s.Nick);
            string avatar = Https(s.Avatar);
            if (nick.Length == 0 || nick == "微信用户" || avatar.Length == 0) return;
            _local.nick = nick;
            _local.avatar = avatar;
            SaveLocal();
        }

        /// <summary>旧的自拟名号不再上榜。有过一次就清掉并强制同步排行榜。</summary>
        public static void RetireCustomNick()
        {
            if (PlayerPrefs.GetInt(RetiredKey, 0) == 1) return;
            var s = Profile.S;
            if (s == null) return;
            if (HasNick)
            {
                PlayerPrefs.SetInt(RetiredKey, 1);
                PlayerPrefs.Save();
                return;
            }
            bool had = !string.IsNullOrWhiteSpace(s.Nick);
            if (had) s.Nick = "";
            PlayerPrefs.SetInt(RetiredKey, 1);
            PlayerPrefs.Save();
            if (!had) return;
            Profile.Save();
            RankService.SubmitIfChanged(true);
        }

        /// <summary>
        /// 统一微信官方隐私授权入口（启动弹窗 / 头像昵称 / 游戏圈三方共用）：
        /// - interactive=true：直接调用 WX.RequirePrivacyAuthorize（未同意则弹微信官方隐私指引，已同意微信立刻 success）；
        /// - interactive=false：仅静默检查 WX.GetPrivacySetting，绝不打断玩家。
        /// </summary>
        public static void EnsurePrivacy(bool interactive, Action<bool> done)
        {
            if (!CanAsk || PrivacyAgreed)
            {
                if (!CanAsk) PrivacyAgreed = true;
                done?.Invoke(true);
                return;
            }
#if LIANGSHAN_WX
            if (!interactive)
            {
                try
                {
                    WX.GetPrivacySetting(new GetPrivacySettingOption
                    {
                        success = r =>
                        {
                            bool ok = r == null || !r.needAuthorization;
                            if (ok) PrivacyAgreed = true;
                            done?.Invoke(ok);
                        },
                        fail = e =>
                        {
                            string msg = e != null ? e.errMsg : "fail";
                            LastPrivacyErr = msg;
                            Debug.LogWarning("[WxPrivacy] getPrivacySetting fail: " + msg);
                            done?.Invoke(false);
                        },
                    });
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[WxPrivacy] getPrivacySetting ex: " + e.Message);
                    PrivacyAgreed = true;
                    done?.Invoke(true);
                }
                return;
            }

            if (done != null) _privacyWait += done;
            if (_privacyBusy) return;
            _privacyBusy = true;
            int seq = ++_privacySeq;
            HostOf().StartCoroutine(PrivacyWatchdog(seq));
            try
            {
                WX.RequirePrivacyAuthorize(new RequirePrivacyAuthorizeOption
                {
                    success = _ => FinishPrivacy(seq, true, null),
                    fail = e => FinishPrivacy(seq, false, e != null ? e.errMsg : "fail"),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxPrivacy] requirePrivacyAuthorize ex: " + e.Message);
                FinishPrivacy(seq, true, null);
            }
#else
            PrivacyAgreed = true;
            done?.Invoke(true);
#endif
        }

        public static IEnumerator EnsurePrivacyRoutine(bool interactive, Action<bool> done)
        {
            bool back = false;
            bool ok = false;
            EnsurePrivacy(interactive, res => { ok = res; back = true; });
            float until = Time.realtimeSinceStartup + (interactive ? 25f : 4f);
            while (!back && Time.realtimeSinceStartup < until) yield return null;
            done?.Invoke(ok);
        }

        static IEnumerator PrivacyWatchdog(int seq)
        {
            yield return new WaitForSecondsRealtime(25f);
            if (_privacyBusy && seq == _privacySeq)
                FinishPrivacy(seq, false, "timeout");
        }

        static void FinishPrivacy(int seq, bool ok, string err)
        {
            if (seq != _privacySeq && !ok) return;
            _privacyBusy = false;
            if (ok)
            {
                PrivacyAgreed = true;
                LastPrivacyErr = "";
            }
            else if (!string.IsNullOrEmpty(err))
            {
                LastPrivacyErr = err;
                Debug.LogWarning("[WxPrivacy] requirePrivacyAuthorize fail: " + err);
            }
            Action<bool> wait = _privacyWait;
            _privacyWait = null;
            wait?.Invoke(ok);
        }

        public static void Hide()
        {
            _coverGen++;
#if LIANGSHAN_WX
            if (_btn != null)
            {
                try { _btn.Destroy(); } catch (Exception) { }
                _btn = null;
            }
            _btnShown = false;
#endif
        }

        /// <summary>
        /// 设置页打开时自动挂载透明微信原生授权按钮（对齐 code_3 / black-rosa 做法）：
        /// 启动已完成隐私授权时，弹窗动画一停稳就静默盖在「授权」按钮正上方，玩家点一次即弹微信昵称头像框；
        /// 切到二级弹窗或关窗时自动隐藏/销毁，绝不穿透抢点击。
        /// </summary>
        public static void Attach(RectTransform modal, RectTransform hit, Action<string, string, string> got)
        {
            Hide();
            if (!CanAsk || !modal || !hit || HasNick) return;
            var watcher = modal.GetComponent<OverlayWatcher>() ?? modal.gameObject.AddComponent<OverlayWatcher>();
            watcher.Setup(modal, hit, got);
            if (PrivacyAgreed)
            {
                int gen = _coverGen;
                HostOf().StartCoroutine(CoverSoon(gen, modal, hit, got));
            }
            else
            {
                // 静默查一次微信端是否其实已经同意过隐私（无需弹窗），同意过就直接盖好原生按钮
                int gen = _coverGen;
                EnsurePrivacy(false, ok =>
                {
                    if (!ok || gen != _coverGen || !modal || !hit || HasNick) return;
                    HostOf().StartCoroutine(CoverSoon(gen, modal, hit, got));
                });
            }
        }

        /// <summary>
        /// 玩家直接点到 Unity「授权」按钮（仅在未同意隐私导致原生按钮尚未覆盖、或非微信环境时触发）：
        /// 立刻借本次点击拉起微信官方隐私弹窗，同意后自动盖上原生按钮并引导再点一次确认。
        /// </summary>
        public static void RequestFromTap(RectTransform modal, RectTransform hit, Action<string, string, string> got)
        {
            if (!CanAsk)
            {
                Ui.Toast("请在手机微信里点授权", 200f);
                return;
            }
            if (!modal || !hit || HasNick) return;
            if (PrivacyAgreed)
            {
                // 若原生按钮刚好尚未盖好（比如动画未停稳），补铺一次
                if (!HasActiveButton)
                {
                    int gen = _coverGen;
                    HostOf().StartCoroutine(CoverSoon(gen, modal, hit, got));
                    Ui.Toast("授权准备就绪，请再点一次「授权」", 180f);
                }
                return;
            }
            int tapGen = _coverGen;
            EnsurePrivacy(true, ok =>
            {
                if (!ok)
                {
                    Ui.Toast("需同意隐私保护指引后才能授权", 220f);
                    return;
                }
                if (tapGen != _coverGen || !modal || !hit || HasNick) return;
                Ui.Toast("已同意隐私指引，请再点一次「授权」", 200f);
                HostOf().StartCoroutine(CoverSoon(tapGen, modal, hit, got));
            });
        }

        /// <summary>昵称可用就记下并上报。拒绝「微信用户」这种空授权。</summary>
        public static bool Take(string nick, string avatar, string err, Action retry, Action<string, string> recovered = null)
        {
            if (Remember(nick, avatar))
            {
                Hide();
                Ui.Toast("已使用微信昵称和头像", 200f);
                return true;
            }
            Hide();
            if (Denied(err))
            {
                AskOpenSetting("需要你的微信昵称和头像。可以在设置里打开「用户信息」，回来后再点一次授权。", ok =>
                {
                    if (!ok) return;
                    TryFetchAuthorizedProfile((n2, a2) =>
                    {
                        if (!string.IsNullOrEmpty(n2) && n2 != "微信用户")
                        {
                            recovered?.Invoke(n2, a2);
                            return;
                        }
                        retry?.Invoke();
                    });
                });
                return false;
            }
#if LIANGSHAN_WX
            Ui.Toast(nick == "微信用户" ? "请先在微信里设置昵称和头像" : "没拿到微信昵称，再点一次", 220f);
            retry?.Invoke();
#else
            Ui.Toast("请在手机微信里点授权", 200f);
#endif
            return false;
        }

        public static void ApplyFont(Text t)
        {
            if (!t) return;
            if (_sysFont) { t.font = _sysFont; return; }
            SystemFont(f => { if (t && f) t.font = f; });
        }

        static bool Remember(string nick, string avatar)
        {
            nick = Clean(nick);
            if (nick.Length == 0 || nick == "微信用户") return false;
            Load();
            _local.nick = nick;
            _local.avatar = Https(avatar);
            SaveLocal();
            var s = Profile.S;
            if (s != null)
            {
                s.Nick = _local.nick;
                s.Avatar = _local.avatar;
                Profile.Save();
            }
            return true;
        }

        static void Load()
        {
            if (_local != null) return;
            string raw = PlayerPrefs.GetString(PrefKey, "");
            try { _local = string.IsNullOrEmpty(raw) ? null : JsonUtility.FromJson<Stored>(raw); }
            catch (Exception) { _local = null; }
            if (_local == null) _local = new Stored();
            _local.nick = Clean(_local.nick);
            if (_local.nick == "微信用户") _local.nick = "";
            _local.avatar = Https(_local.avatar);
        }

        static void SaveLocal()
        {
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(_local ?? new Stored()));
            PlayerPrefs.Save();
        }

        static Host HostOf()
        {
            if (_host) return _host;
            var go = new GameObject("WxProfile");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<Host>();
            return _host;
        }

        static IEnumerator CoverSoon(int gen, RectTransform modal, RectTransform hit, Action<string, string, string> got)
        {
            float still = 0f;
            float start = Time.realtimeSinceStartup;
            Rect last = default;
            while (gen == _coverGen && modal && hit && !modal.name.EndsWith("_closing", StringComparison.Ordinal)
                && still < 0.12f && Time.realtimeSinceStartup - start < 1.5f)
            {
                yield return null;
                if (gen != _coverGen || !modal || !hit || modal.name.EndsWith("_closing", StringComparison.Ordinal))
                    yield break;
                Canvas.ForceUpdateCanvases();
                Rect now = ScreenRect(hit);
                bool moved = Mathf.Abs(now.x - last.x) > 0.5f || Mathf.Abs(now.y - last.y) > 0.5f
                    || Mathf.Abs(now.width - last.width) > 0.5f || Mathf.Abs(now.height - last.height) > 0.5f
                    || now.width < 4f || now.height < 4f;
                if (moved)
                {
                    last = now;
                    still = 0f;
                }
                else still += Time.unscaledDeltaTime;
            }
            if (gen != _coverGen || !modal || !hit || modal.name.EndsWith("_closing", StringComparison.Ordinal)
                || last.width < 4f || last.height < 4f)
                yield break;
            ShowButton(modal, last, got);
        }

        static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 bl = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 tr = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return Rect.MinMaxRect(
                Mathf.Min(bl.x, tr.x), Mathf.Min(bl.y, tr.y),
                Mathf.Max(bl.x, tr.x), Mathf.Max(bl.y, tr.y));
        }

        static void TryFetchAuthorizedProfile(Action<string, string> done)
        {
#if LIANGSHAN_WX
            try
            {
                WX.GetUserInfo(new GetUserInfoOption
                {
                    lang = "zh_CN",
                    withCredentials = false,
                    success = info =>
                    {
                        string n = "", a = "";
                        if (info != null)
                        {
                            try
                            {
                                n = info.userInfo.nickName;
                                a = info.userInfo.avatarUrl ?? "";
                            }
                            catch (Exception) { }
                            if (string.IsNullOrEmpty(n)) n = NickFromRaw(info.rawData, ref a);
                        }
                        done?.Invoke(Clean(n), Https(a));
                    },
                    fail = _ => done?.Invoke("", ""),
                });
            }
            catch (Exception) { done?.Invoke("", ""); }
#else
            done?.Invoke("", "");
#endif
        }

        static void AskOpenSetting(string content, Action<bool> done)
        {
#if LIANGSHAN_WX
            try
            {
                WX.ShowModal(new ShowModalOption
                {
                    title = "需要你的授权",
                    content = content,
                    confirmText = "去设置",
                    cancelText = "取消",
                    showCancel = true,
                    success = m =>
                    {
                        if (m == null || !m.confirm) { done(false); return; }
                        WX.OpenSetting(new OpenSettingOption
                        {
                            success = s =>
                            {
                                bool ok = false;
                                try
                                {
                                    ok = s != null && s.authSetting != null
                                        && s.authSetting.ContainsKey("scope.userInfo") && s.authSetting["scope.userInfo"];
                                }
                                catch (Exception) { ok = false; }
                                done(ok);
                            },
                            fail = _ => done(false),
                        });
                    },
                    fail = _ => done(false),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxProfile] setting " + e.Message);
                done(false);
            }
#else
            done(false);
#endif
        }

        static void SystemFont(Action<Font> done)
        {
            if (_sysFontDone)
            {
                done?.Invoke(_sysFont);
                return;
            }
            if (done != null) _sysFontWait += done;
            if (_sysFontAsked) return;
            _sysFontAsked = true;
#if LIANGSHAN_WX
            try { WX.GetWXFont(null, FinishFont); }
            catch (Exception e)
            {
                Debug.LogWarning("[WxProfile] font " + e.Message);
                FinishFont(null);
            }
#else
            try
            {
                FinishFont(Font.CreateDynamicFontFromOSFont(
                    new[] { "PingFang SC", "Heiti SC", "Noto Sans CJK SC", "Arial Unicode MS" }, 32));
            }
            catch (Exception) { FinishFont(null); }
#endif
        }

        static void FinishFont(Font f)
        {
            _sysFont = f;
            _sysFontDone = true;
            Action<Font> wait = _sysFontWait;
            _sysFontWait = null;
            wait?.Invoke(f);
        }

        public static string Clean(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            var sb = new StringBuilder();
            foreach (char ch in n.Trim())
            {
                if (ch < 32 || ch == '<' || ch == '>') continue;
                sb.Append(ch);
                if (sb.Length >= 12) break;
            }
            return sb.ToString();
        }

        public static string Https(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            url = url.Trim();
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url.Substring("http://".Length);
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return "";
            return url.Length <= 2000 ? url : "";
        }

        static bool Denied(string err)
        {
            if (string.IsNullOrEmpty(err)) return false;
            return err.IndexOf("auth deny", StringComparison.OrdinalIgnoreCase) >= 0
                || err.IndexOf("auth denied", StringComparison.OrdinalIgnoreCase) >= 0;
        }

#if LIANGSHAN_WX
        static WXUserInfoButton _btn;
        static bool _btnShown;

        [Serializable]
        class UserBits
        {
            public string nickName;
            public string avatarUrl;
        }

        static bool IsTopMost(RectTransform modal) =>
            modal != null && !modal.name.EndsWith("_closing", StringComparison.Ordinal)
            && modal.parent != null && modal.GetSiblingIndex() == modal.parent.childCount - 1;

        static void ShowButton(RectTransform modal, Rect screenRect, Action<string, string, string> got)
        {
            if (_btn != null)
            {
                try { _btn.Destroy(); } catch (Exception) { }
                _btn = null;
                _btnShown = false;
            }
            var info = WX.GetSystemInfoSync();
            float winW = info != null ? Convert.ToSingle(info.windowWidth) : Screen.width;
            float dpr = info != null ? Convert.ToSingle(info.pixelRatio) : 1f;
            if (dpr < 1f) dpr = 1f;
            float scale = winW > 0f && Screen.width < winW * 1.5f ? dpr : 1f;
            int x = Mathf.RoundToInt(screenRect.xMin * scale);
            int y = Mathf.RoundToInt((Screen.height - screenRect.yMax) * scale);
            int w = Mathf.Max(1, Mathf.RoundToInt(screenRect.width * scale));
            int h = Mathf.Max(1, Mathf.RoundToInt(screenRect.height * scale));
            if (w < 4 || h < 4) return;
            Debug.Log($"[WxProfile] cover button physical=({x},{y},{w}x{h}) winW={winW} dpr={dpr} screen={Screen.width}x{Screen.height}");
            _btn = WX.CreateUserInfoButton(x, y, w, h, "zh_CN", false);
            if (_btn == null) return;
            _btn.OnTap(res =>
            {
                string nick = "";
                string avatar = "";
                string err = res == null ? "no response" : (res.errCode + " " + res.errMsg);
                if (res != null)
                {
                    try
                    {
                        nick = res.userInfo.nickName;
                        avatar = res.userInfo.avatarUrl ?? "";
                    }
                    catch (Exception e) { Debug.LogWarning("[WxProfile] " + e.Message); }
                    if (string.IsNullOrEmpty(nick) || string.IsNullOrEmpty(avatar))
                    {
                        string fromRaw = NickFromRaw(res.userInfoRaw, ref avatar);
                        if (string.IsNullOrEmpty(nick)) nick = fromRaw;
                    }
                }
                avatar = Https(avatar);
                if (!string.IsNullOrEmpty(nick))
                {
                    if (string.IsNullOrEmpty(avatar)) AskAvatar(a => got?.Invoke(nick, a ?? "", null));
                    else got?.Invoke(nick, avatar, null);
                    return;
                }
                Debug.LogWarning("[WxProfile] " + err);
                if (Denied(err))
                {
                    got?.Invoke(null, null, err);
                    return;
                }
                WX.GetUserInfo(new GetUserInfoOption
                {
                    lang = "zh_CN",
                    withCredentials = false,
                    success = info2 =>
                    {
                        string n = "";
                        string a = "";
                        if (info2 != null)
                        {
                            try
                            {
                                n = info2.userInfo.nickName;
                                a = info2.userInfo.avatarUrl ?? "";
                            }
                            catch (Exception e) { Debug.LogWarning("[WxProfile] " + e.Message); }
                            if (string.IsNullOrEmpty(n)) n = NickFromRaw(info2.rawData, ref a);
                        }
                        got?.Invoke(string.IsNullOrEmpty(n) ? null : n, Https(a), string.IsNullOrEmpty(n) ? err : null);
                    },
                    fail = _ => got?.Invoke(null, null, err),
                });
            });
            if (IsTopMost(modal))
            {
                _btn.Show();
                _btnShown = true;
            }
            else
            {
                _btn.Hide();
                _btnShown = false;
            }
        }

        static void AskAvatar(Action<string> done)
        {
            try
            {
                WX.GetUserInfo(new GetUserInfoOption
                {
                    lang = "zh_CN",
                    withCredentials = false,
                    success = info =>
                    {
                        string a = "";
                        if (info != null)
                        {
                            try { a = info.userInfo.avatarUrl; }
                            catch (Exception e) { Debug.LogWarning("[WxProfile] " + e.Message); }
                            if (string.IsNullOrEmpty(a)) NickFromRaw(info.rawData, ref a);
                        }
                        done?.Invoke(Https(a));
                    },
                    fail = _ => done?.Invoke(""),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxProfile] " + e.Message);
                done?.Invoke("");
            }
        }

        static string NickFromRaw(string raw, ref string avatar)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            UserBits bits = null;
            try { bits = JsonUtility.FromJson<UserBits>(raw); }
            catch (Exception) { bits = null; }
            if (bits == null) return "";
            if (string.IsNullOrEmpty(avatar)) avatar = bits.avatarUrl ?? "";
            return bits.nickName ?? "";
        }
#else
        static void ShowButton(RectTransform modal, Rect screenRect, Action<string, string, string> got) { }
#endif

        sealed class OverlayWatcher : MonoBehaviour
        {
            RectTransform _modal;
            RectTransform _hit;
            Action<string, string, string> _got;

            public void Setup(RectTransform modal, RectTransform hit, Action<string, string, string> got)
            {
                _modal = modal;
                _hit = hit;
                _got = got;
            }

            void Update()
            {
#if LIANGSHAN_WX
                if (_btn == null || _modal == null) return;
                if (_modal.name.EndsWith("_closing", StringComparison.Ordinal))
                {
                    Hide();
                    return;
                }
                bool topMost = IsTopMost(_modal);
                if (topMost && !_btnShown)
                {
                    _btn.Show();
                    _btnShown = true;
                }
                else if (!topMost && _btnShown)
                {
                    _btn.Hide();
                    _btnShown = false;
                }
#endif
            }

            void OnDestroy() => Hide();
        }

        sealed class Host : MonoBehaviour { }
    }
}
