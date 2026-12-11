using UnityEngine;
using UnityEngine.UI;

namespace Liangshan
{
    /// <summary>
    /// Sprint E1「宋风活景与微光生命力」零 GC 轻量动态粒子层：
    /// 彻底打破静态背景贴图「偏静、偏平」观感，按五大页签 + 实时战场定制极克制的氛围粒子：
    ///   - Battle（出征）：竹林落叶/花瓣、河面暖金萤光、远山轻雾微渡
    ///   - Hero（好汉）：山巅火盆火星余烬、晴空浮金微尘
    ///   - Forge（寨主）：左侧炉火炽金火星、庭院浮尘微光
    ///   - Fort（山寨）：水泊薄云微渡、金辉光尘
    ///   - Shop Viewport（擂鼓/星宿祭坛）：战鼓金箔星芒、紫晶星河微尘
    ///   - BattleWorld（战斗）：左右秋枫林缘飘落红枫/金叶（严守边缘不遮挡中路可读性）
    /// 全程预分配定长数组、无 Update 内存分配、raycastTarget=false，WebGL 60fps 零负担。
    /// </summary>
    public sealed class HomeAmbientFx : MonoBehaviour
    {
        public enum Theme { Battle, Hero, Forge, Fort, DrumStage, AltarStage }

        struct Particle
        {
            public Image Img;
            public RectTransform Rt;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Phase;
            public float SwayAmp;
            public float SwayFreq;
            public float SpinSpeed;
            public float BaseAlpha;
            public float PulseFreq;
            public float BaseScale;
            public Color Tint;
            public bool WrapDown;
            public bool WrapUp;
            public bool WrapRight;
        }

        Particle[] _parts;
        Vector2 _bounds;

        /// <summary>挂载全屏活景粒子层（自动置于背景图正上方、前景交互控件正下方，绝不阻挡点击）。</summary>
        public static HomeAmbientFx Attach(Transform page, Theme theme, int siblingIndex = 2)
        {
            if (page == null) return null;
            var rt = Ui.Rect(page, "ambientFx_" + theme);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            int idx = Mathf.Clamp(siblingIndex, 0, Mathf.Max(0, page.childCount - 1));
            rt.SetSiblingIndex(idx);
            var fx = rt.gameObject.AddComponent<HomeAmbientFx>();
            fx.Init(rt, new Vector2(Ui.W, Ui.Height), theme);
            return fx;
        }

        /// <summary>挂载在局部视窗内（如擂鼓招募/兽魂寻宝画窗），随 ScrollRect 一同滚动。</summary>
        public static HomeAmbientFx AttachLocal(Transform parent, Vector2 size, Theme theme)
        {
            if (parent == null) return null;
            var rt = Ui.Rect(parent, "ambientLocal_" + theme);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            var fx = rt.gameObject.AddComponent<HomeAmbientFx>();
            fx.Init(rt, size, theme);
            return fx;
        }

        void Init(RectTransform host, Vector2 area, Theme theme)
        {
            _bounds = area;
            float hw = area.x * 0.5f;
            float hh = area.y * 0.5f;
            var rng = new System.Random((int)theme * 977 + 2026);
            float Next(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            int count = theme == Theme.Battle ? 18
                : theme == Theme.Hero ? 14
                : theme == Theme.Forge ? 15
                : theme == Theme.Fort ? 13
                : 12;

            _parts = new Particle[count];
            for (int i = 0; i < count; i++)
            {
                var p = new Particle { Phase = Next(0f, 6.28f) };
                Sprite sp = Art.SoftDot;
                Vector2 sz = Vector2.one * 18f;

                if (theme == Theme.Battle)
                {
                    if (i < 2)
                    {
                        // 远山薄雾缓慢横渡
                        sp = Art.SoftDot;
                        sz = new Vector2(Next(420f, 620f), Next(110f, 160f));
                        p.Pos = new Vector2(Next(-hw, hw), Next(hh * 0.18f, hh * 0.62f));
                        p.Vel = new Vector2(Next(14f, 24f), 0f);
                        p.Tint = Pal.Hex("EAF8FF");
                        p.BaseAlpha = 0.14f;
                        p.PulseFreq = 0.6f;
                        p.BaseScale = 1f;
                        p.WrapRight = true;
                    }
                    else if (i < 9)
                    {
                        // 暖金竹叶与粉莲花瓣轻斜飘落
                        sp = Art.Leaf;
                        float s = Next(18f, 30f);
                        sz = new Vector2(s * 1.85f, s * 0.92f);
                        p.Pos = new Vector2(Next(-hw * 0.95f, hw * 0.95f), Next(-hh * 0.45f, hh * 0.92f));
                        p.Vel = new Vector2(Next(-26f, -10f), Next(-54f, -28f));
                        p.SwayAmp = Next(18f, 36f);
                        p.SwayFreq = Next(1.1f, 2.0f);
                        p.SpinSpeed = Next(-48f, 52f);
                        p.Tint = i % 3 == 0 ? Pal.Hex("FFD4DE") : (i % 2 == 0 ? Pal.Hex("C8E898") : Pal.Hex("FFE696"));
                        p.BaseAlpha = 0.68f;
                        p.PulseFreq = 0.8f;
                        p.BaseScale = 1f;
                        p.WrapDown = true;
                    }
                    else
                    {
                        // 水泊河面与竹林间浮动的暖金萤光微尘
                        sp = i % 3 == 0 ? Art.Img("ui/fx_gold_star") : Art.SoftDot;
                        float s = i % 3 == 0 ? Next(16f, 26f) : Next(10f, 20f);
                        sz = Vector2.one * s;
                        p.Pos = new Vector2(Next(-hw * 0.92f, hw * 0.92f), Next(-hh * 0.55f, hh * 0.45f));
                        p.Vel = new Vector2(Next(-8f, 10f), Next(14f, 32f));
                        p.SwayAmp = Next(10f, 22f);
                        p.SwayFreq = Next(1.2f, 2.4f);
                        p.Tint = i % 2 == 0 ? Pal.Hex("FFF2A6") : Pal.Hex("B8F4FF");
                        p.BaseAlpha = 0.52f;
                        p.PulseFreq = Next(1.8f, 3.4f);
                        p.BaseScale = 1f;
                        p.WrapUp = true;
                    }
                }
                else if (theme == Theme.Hero)
                {
                    if (i < 8)
                    {
                        // 点将台左右青铜火盆升起的炽金火星
                        bool left = i % 2 == 0;
                        sp = Art.SoftDot;
                        float s = Next(9f, 17f);
                        sz = Vector2.one * s;
                        p.Pos = new Vector2((left ? -1f : 1f) * Next(350f, 470f), Next(180f, hh * 0.72f));
                        p.Vel = new Vector2((left ? 1f : -1f) * Next(4f, 16f), Next(32f, 64f));
                        p.SwayAmp = Next(8f, 18f);
                        p.SwayFreq = Next(2.0f, 3.6f);
                        p.Tint = i % 3 == 0 ? Pal.Hex("FFE27A") : Pal.Hex("FF9640");
                        p.BaseAlpha = 0.68f;
                        p.PulseFreq = Next(2.6f, 4.4f);
                        p.BaseScale = 1f;
                        p.WrapUp = true;
                    }
                    else
                    {
                        // 晴空飘落的金辉浮尘
                        sp = i % 2 == 0 ? Art.Img("ui/fx_gold_star") : Art.Leaf;
                        sz = sp == Art.Leaf ? new Vector2(28f, 14f) : Vector2.one * Next(16f, 24f);
                        p.Pos = new Vector2(Next(-hw * 0.85f, hw * 0.85f), Next(140f, hh * 0.85f));
                        p.Vel = new Vector2(Next(10f, 24f), Next(-24f, -10f));
                        p.SwayAmp = Next(12f, 24f);
                        p.SwayFreq = Next(1.0f, 1.8f);
                        p.SpinSpeed = Next(-36f, 36f);
                        p.Tint = Pal.Hex("FFF0B8");
                        p.BaseAlpha = 0.50f;
                        p.PulseFreq = Next(1.6f, 2.8f);
                        p.BaseScale = 1f;
                        p.WrapDown = true;
                    }
                }
                else if (theme == Theme.Forge)
                {
                    if (i < 9)
                    {
                        // 左侧打铁火炉飘出的暖金火星余烬
                        sp = Art.SoftDot;
                        float s = Next(8f, 16f);
                        sz = Vector2.one * s;
                        p.Pos = new Vector2(Next(-hw * 0.96f, -hw * 0.25f), Next(40f, hh * 0.75f));
                        p.Vel = new Vector2(Next(14f, 34f), Next(34f, 70f));
                        p.SwayAmp = Next(10f, 20f);
                        p.SwayFreq = Next(2.0f, 3.5f);
                        p.Tint = i % 3 == 0 ? Pal.Hex("FFF0A0") : Pal.Hex("FF8C32");
                        p.BaseAlpha = 0.72f;
                        p.PulseFreq = Next(2.4f, 4.2f);
                        p.BaseScale = 1f;
                        p.WrapUp = true;
                    }
                    else
                    {
                        // 庭院阳光斜照里的金辉星屑
                        sp = Art.Img("ui/fx_gold_star");
                        float s = Next(14f, 24f);
                        sz = Vector2.one * s;
                        p.Pos = new Vector2(Next(-hw * 0.65f, hw * 0.45f), Next(120f, hh * 0.78f));
                        p.Vel = new Vector2(Next(-6f, 8f), Next(12f, 26f));
                        p.SwayAmp = Next(8f, 14f);
                        p.SwayFreq = Next(1.2f, 2.0f);
                        p.Tint = Pal.Hex("FFEFA8");
                        p.BaseAlpha = 0.48f;
                        p.PulseFreq = Next(1.8f, 3.0f);
                        p.BaseScale = 1f;
                        p.WrapUp = true;
                    }
                }
                else if (theme == Theme.Fort)
                {
                    if (i < 3)
                    {
                        sp = Art.SoftDot;
                        sz = new Vector2(Next(380f, 560f), Next(96f, 140f));
                        p.Pos = new Vector2(Next(-hw, hw), Next(-hh * 0.2f, hh * 0.72f));
                        p.Vel = new Vector2(Next(12f, 22f), 0f);
                        p.Tint = Pal.Hex("F2FAFF");
                        p.BaseAlpha = 0.14f;
                        p.PulseFreq = 0.5f;
                        p.BaseScale = 1f;
                        p.WrapRight = true;
                    }
                    else
                    {
                        sp = i % 2 == 0 ? Art.Img("ui/fx_gold_star") : Art.SoftDot;
                        float s = i % 2 == 0 ? Next(16f, 26f) : Next(10f, 18f);
                        sz = Vector2.one * s;
                        p.Pos = new Vector2(Next(-hw * 0.9f, hw * 0.9f), Next(-hh * 0.65f, hh * 0.72f));
                        p.Vel = new Vector2(Next(-8f, 12f), Next(14f, 30f));
                        p.SwayAmp = Next(10f, 20f);
                        p.SwayFreq = Next(1.2f, 2.2f);
                        p.Tint = Pal.Hex("FFF2AE");
                        p.BaseAlpha = 0.52f;
                        p.PulseFreq = Next(1.8f, 3.2f);
                        p.BaseScale = 1f;
                        p.WrapUp = true;
                    }
                }
                else
                {
                    // DrumStage（金箔星芒上浮）/ AltarStage（星宿紫金星尘旋浮）
                    bool drum = theme == Theme.DrumStage;
                    sp = i % 2 == 0 ? Art.Img("ui/fx_gold_star") : Art.SoftDot;
                    float s = i % 2 == 0 ? Next(16f, 28f) : Next(9f, 17f);
                    sz = Vector2.one * s;
                    p.Pos = new Vector2(Next(-hw * 0.86f, hw * 0.86f), Next(-hh * 0.65f, hh * 0.75f));
                    p.Vel = new Vector2(Next(-10f, 10f), Next(20f, 44f));
                    p.SwayAmp = Next(8f, 18f);
                    p.SwayFreq = Next(1.5f, 2.8f);
                    p.SpinSpeed = Next(-40f, 40f);
                    p.Tint = drum
                        ? (i % 3 == 0 ? Pal.Hex("FFF8C8") : Pal.Hex("FFC848"))
                        : (i % 3 == 0 ? Pal.Hex("FFE69E") : Pal.Hex("D296FF"));
                    p.BaseAlpha = drum ? 0.68f : 0.72f;
                    p.PulseFreq = Next(2.0f, 3.8f);
                    p.BaseScale = 1f;
                    p.WrapUp = true;
                }

                var img = Ui.Box(host, sz, p.Pos, p.Tint.A(p.BaseAlpha), sp, "amb_" + i);
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                p.Img = img;
                p.Rt = img.rectTransform;
                _parts[i] = p;
            }
        }

        void Update()
        {
            if (_parts == null) return;
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float t = Time.unscaledTime;
            float hw = _bounds.x * 0.5f + 60f;
            float hh = _bounds.y * 0.5f + 60f;

            for (int i = 0; i < _parts.Length; i++)
            {
                ref var p = ref _parts[i];
                if (!p.Img) continue;
                p.Pos += p.Vel * dt;

                if (p.WrapDown && p.Pos.y < -hh * 0.55f)
                {
                    p.Pos.y = hh * 0.92f;
                    p.Pos.x = ((i * 197.3f + t * 37f) % (_bounds.x * 0.95f)) - _bounds.x * 0.475f;
                }
                else if (p.WrapUp && p.Pos.y > hh * 0.88f)
                {
                    p.Pos.y = -hh * 0.45f;
                }
                if (p.WrapRight)
                {
                    if (p.Pos.x > hw + 220f) p.Pos.x = -hw - 220f;
                }
                else if (p.Pos.x < -hw) p.Pos.x = hw;
                else if (p.Pos.x > hw) p.Pos.x = -hw;

                float swayX = p.SwayAmp > 0f ? Mathf.Sin(t * p.SwayFreq + p.Phase) * p.SwayAmp : 0f;
                p.Rt.anchoredPosition = new Vector2(p.Pos.x + swayX, p.Pos.y);
                if (Mathf.Abs(p.SpinSpeed) > 0.1f)
                    p.Rt.localRotation = Quaternion.Euler(0f, 0f, t * p.SpinSpeed + p.Phase * 57f);

                float pulse = 0.65f + 0.35f * Mathf.Sin(t * p.PulseFreq + p.Phase);
                p.Img.color = p.Tint.A(p.BaseAlpha * pulse);
                if (p.PulseFreq > 1.5f)
                    p.Rt.localScale = Vector3.one * (p.BaseScale * (0.85f + 0.25f * pulse));
            }
        }
    }

    /// <summary>战场边缘飘叶氛围层（严格贴左右秋林边缘飘落，绝不遮挡中路怪物与弹幕，零 GC）。</summary>
    public sealed class BattleAmbientLeaves : MonoBehaviour
    {
        struct Leaf
        {
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Phase;
            public float Sway;
            public float Spin;
            public Color Tint;
            public float Alpha;
            public bool LeftSide;
        }

        Leaf[] _leaves;
        SpriteRenderer[] _torchGlows;
        int _activeTorches;
        float _spawnTopY = 8.0f;

        public static BattleAmbientLeaves Attach(Transform world)
        {
            if (world == null) return null;
            var go = new GameObject("battleAmbientLeaves");
            go.transform.SetParent(world, false);
            var comp = go.AddComponent<BattleAmbientLeaves>();
            comp.Init(go.transform);
            return comp;
        }

        void Init(Transform root)
        {
            const int count = 14;
            _leaves = new Leaf[count];
            var rng = new System.Random(108);
            float Next(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                bool left = i % 2 == 0;
                // 严格收束在左右树林边缘（|x| ∈ [4.28, 5.25]，Sway<=0.24，绝不飘越路沿压入中路石板）
                float x = left ? Next(-5.25f, -4.28f) : Next(4.28f, 5.25f);
                float y = Next(-4.6f, 7.6f);
                var col = i % 3 == 0 ? Pal.Hex("FFDC6E") : (i % 2 == 0 ? Pal.Hex("F26A2E") : Pal.Hex("E84A24"));
                float sc = Next(0.28f, 0.44f);
                var sr = WorldFx.Spr(root, Art.Leaf, new Vector2(x, y), sc, 450, col.A(0.62f), "leaf_" + i);
                _leaves[i] = new Leaf
                {
                    Sr = sr,
                    Pos = new Vector2(x, y),
                    Vel = new Vector2(0f, Next(-1.15f, -0.58f)),
                    Phase = Next(0f, 6.28f),
                    Sway = Next(0.14f, 0.24f),
                    Spin = Next(-95f, 95f),
                    Tint = col,
                    Alpha = Next(0.48f, 0.68f),
                    LeftSide = left,
                };
            }

            // 预创建 4 枚城门火炬暖晕池，由 BattleView.FitField 按实际门洞坐标与章节底图精准定位与启停
            _torchGlows = new SpriteRenderer[4];
            for (int k = 0; k < _torchGlows.Length; k++)
            {
                var g = WorldFx.Spr(root, Art.SoftDot, Vector2.zero, 1.35f, 440, Color.clear, "torchGlow_" + k);
                g.sharedMaterial = WorldFx.AddMat;
                g.enabled = false;
                _torchGlows[k] = g;
            }
        }

        /// <summary>由 BattleView.FitField 在 9:16 / 19.5:9 / 各章节底图适配后精准对齐火炬与飘叶顶边界。</summary>
        public void SyncField(Vector2 sillL, Vector2 sillR, float doorW, string bgKey, float camTop)
        {
            _spawnTopY = Mathf.Max(8.0f, camTop - 0.3f);
            if (_torchGlows == null) return;

            bool noTorch = bgKey == "battle_bg_ch5";
            bool outerOnly = bgKey == "battle_bg_ch3";
            float dx = doorW * 0.68f;
            float dy = 0.24f;

            _activeTorches = 0;
            if (!noTorch)
            {
                Vector2[] pts = outerOnly
                    ? new[] { new Vector2(sillL.x - dx, sillL.y + dy), new Vector2(sillR.x + dx, sillR.y + dy) }
                    : new[]
                    {
                        new Vector2(sillL.x + dx, sillL.y + dy),
                        new Vector2(sillR.x - dx, sillR.y + dy),
                        new Vector2(sillL.x - dx, sillL.y + dy),
                        new Vector2(sillR.x + dx, sillR.y + dy),
                    };
                _activeTorches = Mathf.Min(pts.Length, _torchGlows.Length);
                for (int k = 0; k < _activeTorches; k++)
                {
                    _torchGlows[k].transform.localPosition = new Vector3(pts[k].x, pts[k].y, 0f);
                    _torchGlows[k].enabled = true;
                }
            }
            for (int k = _activeTorches; k < _torchGlows.Length; k++)
            {
                _torchGlows[k].enabled = false;
                _torchGlows[k].color = Color.clear;
            }
        }

        void Update()
        {
            if (_leaves == null) return;
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            float t = Time.time;
            for (int i = 0; i < _leaves.Length; i++)
            {
                ref var lf = ref _leaves[i];
                if (!lf.Sr) continue;
                lf.Pos += lf.Vel * dt;
                if (lf.Pos.y < -5.2f)
                {
                    lf.Pos.y = _spawnTopY;
                    lf.Pos.x = lf.LeftSide ? -4.76f + Mathf.Sin(t + i) * 0.38f : 4.76f + Mathf.Cos(t + i) * 0.38f;
                }
                float wx = lf.Pos.x + Mathf.Sin(t * 2.1f + lf.Phase) * lf.Sway;
                lf.Sr.transform.localPosition = new Vector3(wx, lf.Pos.y, 0f);
                lf.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, t * lf.Spin + lf.Phase * 57f);
                float fade = Mathf.Clamp01((lf.Pos.y + 5.2f) * 0.8f) * Mathf.Clamp01((_spawnTopY - lf.Pos.y) * 0.8f);
                lf.Sr.color = lf.Tint.A(lf.Alpha * fade);
            }
            if (_torchGlows != null && _activeTorches > 0)
            {
                for (int k = 0; k < _activeTorches; k++)
                {
                    var g = _torchGlows[k];
                    if (!g || !g.enabled) continue;
                    float fl = 0.5f + 0.5f * Mathf.Sin(t * (7.2f + k * 1.1f) + k * 1.7f) * Mathf.Cos(t * 3.1f + k);
                    float sc = 1.18f + 0.34f * fl;
                    g.transform.localScale = new Vector3(sc, sc * 0.90f, 1f);
                    g.color = Color.Lerp(Pal.Hex("FF7E24"), Pal.Hex("FFE27A"), fl).A(0.22f + 0.22f * fl);
                }
            }
        }
    }
}
