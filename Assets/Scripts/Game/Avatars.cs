using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>微信头像。地址为空时保持原来的立绘。微信头像域名不在小游戏请求名单里，改从云函数拿图。</summary>
    public sealed class Avatars : MonoBehaviour
    {
        static Avatars _it;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<int, string> Want = new Dictionary<int, string>();

        static Avatars It
        {
            get
            {
                if (_it != null) return _it;
                var go = new GameObject("Avatars");
                DontDestroyOnLoad(go);
                _it = go.AddComponent<Avatars>();
                return _it;
            }
        }

        /// <summary>有头像地址时铺满遮罩，没有就留着原来的立绘。</summary>
        public static void Fill(Image face, RectTransform mask, string url)
        {
            url = WxProfile.Https(url);
            if (!face || url.Length == 0) return;
            if (mask)
            {
                face.rectTransform.sizeDelta = mask.sizeDelta;
                face.rectTransform.anchoredPosition = Vector2.zero;
            }
            face.preserveAspect = false;
            Set(face, url);
        }

        public static void Set(Image img, string url)
        {
            if (!img) return;
            int id = img.GetInstanceID();
            if (string.IsNullOrEmpty(url) || !url.StartsWith("https://", StringComparison.Ordinal))
            {
                Want.Remove(id);
                return;
            }
            if (Cache.TryGetValue(url, out var ready) && ready)
            {
                img.sprite = ready;
                Want[id] = url;
                return;
            }
            Want[id] = url;
            It.StartCoroutine(It.Load(img, url));
        }

        static bool WxHost(string url)
        {
            int scheme = url.IndexOf("://", StringComparison.Ordinal);
            if (scheme < 0) return false;
            int start = scheme + 3;
            int slash = url.IndexOf('/', start);
            string host = slash < 0 ? url.Substring(start) : url.Substring(start, slash - start);
            int colon = host.IndexOf(':');
            if (colon >= 0) host = host.Substring(0, colon);
            host = host.ToLowerInvariant();
            return host == "thirdwx.qlogo.cn" || host == "wx.qlogo.cn"
                || host == "mmbiz.qpic.cn" || host == "thirdqq.qlogo.cn";
        }

        IEnumerator Load(Image img, string url)
        {
            Texture2D tex = null;
            if (WxHost(url)) yield return Pull(url, t => tex = t);
            if (!tex) yield return Direct(url, t => tex = t);
            if (!img) yield break;
            if (!Want.TryGetValue(img.GetInstanceID(), out var want) || want != url) yield break;
            if (!tex) yield break;
            tex.wrapMode = TextureWrapMode.Clamp;
            if (!Cache.TryGetValue(url, out var sprite) || !sprite)
                sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            Cache[url] = sprite;
            img.sprite = sprite;
            img.enabled = true;
        }

        [Serializable]
        class AvatarAsk { public string url; }

        [Serializable]
        class AvatarPack
        {
            public bool ok;
            public AvatarBits data;
        }

        [Serializable]
        class AvatarBits { public string b64; }

        IEnumerator Pull(string url, Action<Texture2D> done)
        {
            long status = 0;
            string text = null;
            yield return Backend.CallRaw(CloudConfig.AvatarPath, JsonUtility.ToJson(new AvatarAsk { url = url }), (s, t, e) =>
            {
                status = s;
                text = t;
            });
            if (status != 200 || string.IsNullOrEmpty(text))
            {
                done(null);
                yield break;
            }
            AvatarPack pack = null;
            try { pack = JsonUtility.FromJson<AvatarPack>(text); }
            catch (Exception) { pack = null; }
            if (pack == null || pack.data == null || string.IsNullOrEmpty(pack.data.b64))
            {
                done(null);
                yield break;
            }
            byte[] bytes;
            try { bytes = Convert.FromBase64String(pack.data.b64); }
            catch (Exception)
            {
                done(null);
                yield break;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                done(null);
                yield break;
            }
            done(tex);
        }

        IEnumerator Direct(string url, Action<Texture2D> done)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = CloudConfig.RequestTimeoutSec;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    done(null);
                    yield break;
                }
                var bytes = req.downloadHandler != null ? req.downloadHandler.data : null;
                if (bytes == null || bytes.Length == 0)
                {
                    done(null);
                    yield break;
                }
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    done(null);
                    yield break;
                }
                done(tex);
            }
        }
    }
}
