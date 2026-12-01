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

        public static void Hide()
        {
            _coverGen++;
#if LIANGSHAN_WX
            if (_btn != null)
            {
                try { _btn.Destroy(); } catch (Exception) { }
                _btn = null;
            }
#endif
        }

        /// <summary>等按钮停稳，再盖一层微信透明授权按钮。弹出动画没停时盖会偏。</summary>
        public static void Cover(RectTransform hit, Action<string, string, string> got)
        {
            Hide();
            if (!CanAsk || !hit) return;
            int gen = _coverGen;
            EnsurePrivacy(ok =>
            {
                if (!ok)
                {
                    Ui.Toast("需同意隐私保护指引后才能授权", 220f);
                    return;
                }
                if (gen != _coverGen || !hit) return;
                Ui.Toast("再点一次「授权」", 180f);
                HostOf().StartCoroutine(CoverSoon(gen, hit, got));
            });
        }

        /// <summary>昵称可用就记下并上报。拒绝「微信用户」这种空授权。</summary>
        public static bool Take(string nick, string avatar, string err, Action retry)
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
                    if (ok) retry?.Invoke();
                });
                return false;
            }
#if LIANGSHAN_WX
            Ui.Toast(nick == "微信用户" ? "请先在微信里设置昵称和头像" : "没拿到微信昵称，再点一次", 220f);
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

        static IEnumerator CoverSoon(int gen, RectTransform hit, Action<string, string, string> got)
        {
            float still = 0f;
            float start = Time.realtimeSinceStartup;
            Rect last = default;
            while (gen == _coverGen && hit && still < 0.12f && Time.realtimeSinceStartup - start < 1.5f)
            {
                yield return null;
                if (gen != _coverGen || !hit) yield break;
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
            if (gen != _coverGen || !hit || last.width < 4f || last.height < 4f) yield break;
            ShowButton(last, got);
        }

        static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return Rect.MinMaxRect(
                Mathf.Min(corners[0].x, corners[2].x), Mathf.Min(corners[0].y, corners[2].y),
                Mathf.Max(corners[0].x, corners[2].x), Mathf.Max(corners[0].y, corners[2].y));
        }

        /// <summary>必须由玩家点击直接调起。已同意过时微信不再弹窗，直接回调成功。</summary>
        static void EnsurePrivacy(Action<bool> done)
        {
#if LIANGSHAN_WX
            try
            {
                WX.RequirePrivacyAuthorize(new RequirePrivacyAuthorizeOption
                {
                    success = _ => done(true),
                    fail = _ => done(false),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxProfile] privacy " + e.Message);
                done(false);
            }
#else
            done(false);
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

        [Serializable]
        class UserBits
        {
            public string nickName;
            public string avatarUrl;
        }

        static void ShowButton(Rect screenRect, Action<string, string, string> got)
        {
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
            _btn.Show();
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
        static void ShowButton(Rect screenRect, Action<string, string, string> got) { }
#endif

        sealed class Host : MonoBehaviour { }
    }
}
