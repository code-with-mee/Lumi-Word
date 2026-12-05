using System;
using Lumi.Core;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Lumi.UI
{
    /// <summary>
    /// Live animated background (F-E3..F-E6), drawn behind the UI of a ".lumi-root".
    /// Five scenes from mockup artboard 18: Twinkle, Drift, Aurora, Comets, Letters. A different scene is picked on
    /// every screen open (never the same twice in a row, positions reseeded each time) and fades in over 0.8 s.
    /// Colours come from the active theme (Themes.uss scene tokens on the root, C# palette as fallback) and blend
    /// over 0.5 s when the theme changes. With Settings.liveBackground off it draws a static gradient only.
    ///
    /// Layers: this element draws the gradient and soft shapes (vertex-coloured meshes); a child layer draws the
    /// particles with Painter2D; a second child holds the Letters scene labels. Children always paint above
    /// their parent, so draw order is guaranteed.
    /// </summary>
    public sealed class LiveBackground : VisualElement
    {
        public const string UssClass = "live-bg";
        public enum Scene { Twinkle = 0, Drift = 1, Aurora = 2, Comets = 3, Letters = 4 }

        const int SceneCount = 5;
        const int TickMs = 33;
        const int FadeInMs = 800;
        const float BlendSeconds = 0.5f;
        const float RefWidth = 1080f; // sizes below are reference pixels at 1080 wide (mockup px x 2.77)

        static int s_LastScene = -1;
        static readonly System.Random Rng = new System.Random(Environment.TickCount);

        static readonly CustomStyleProperty<Color> BgAProp = new("--bg-a");
        static readonly CustomStyleProperty<Color> BgBProp = new("--bg-b");
        static readonly CustomStyleProperty<Color> StarProp = new("--star");
        static readonly CustomStyleProperty<Color> FxAProp = new("--fx-a");
        static readonly CustomStyleProperty<Color> FxBProp = new("--fx-b");
        static readonly CustomStyleProperty<float> FxAlphaProp = new("--fx-alpha");

        const string LatinLetters = "ABCDEFGHIJKLMNOPRSTUVWY";
        const string KhmerLetters = "កខគឃងចឆជញដណតថទធនបផពមយរលវសហអ";

        struct P
        {
            public float x, y;    // normalised start position (0..1 of width / height)
            public float size;    // radius or font size, reference px
            public float phase;   // 0..1
            public float dur;     // seconds per cycle
            public float delay;   // seconds
            public int color;     // 0 star, 1 fxA, 2 fxB
        }

        readonly VisualElement _fx;
        readonly VisualElement _letterLayer;
        readonly P[] _p = new P[64];
        readonly P[] _blobs = new P[4];
        readonly P[] _comets = new P[3];
        readonly P[] _letterP = new P[16];
        readonly Label[] _letters = new Label[16];
        int _count, _cometCount, _letterCount;
        float _cometLife = 0.6f;

        bool _live;
        Scene _scene;
        float _t0;
        IVisualElementScheduledItem _tick;
        VisualElement _themeSource;

        ThemePalette _from, _to, _cur;
        float _blendStart = -1f;

        /// <summary>The scene currently shown (for QA overlays / debug labels).</summary>
        public Scene CurrentScene => _scene;
        public bool IsLive => _live;

        public LiveBackground()
        {
            AddToClassList(UssClass);
            pickingMode = PickingMode.Ignore;
            FillParent(this);
            style.overflow = Overflow.Hidden;

            _fx = new VisualElement { name = "live-bg-fx", pickingMode = PickingMode.Ignore };
            _fx.AddToClassList("live-bg-layer");
            FillParent(_fx);
            _letterLayer = new VisualElement { name = "live-bg-letters", pickingMode = PickingMode.Ignore };
            _letterLayer.AddToClassList("live-bg-layer");
            FillParent(_letterLayer);
            Add(_fx);
            Add(_letterLayer);

            generateVisualContent += DrawBase;
            _fx.generateVisualContent += DrawFx;

            _cur = _from = _to = ThemeService.Palette(ThemeService.Current);
            _live = ThemeService.LiveBackgroundOn;
            BeginScene(_live ? PickScene() : Scene.Twinkle);

            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        /// <summary>
        /// Inserts a fresh background as the first child of a ".lumi-root" (so UI stays on top) with a 0.8 s fade-in.
        /// Call from each screen's OnEnable, after ScreenTransition.PlayEnter. Replaces any previous one.
        /// </summary>
        public static LiveBackground AttachTo(VisualElement lumiRoot)
        {
            if (lumiRoot == null) return null;
            lumiRoot.Q<LiveBackground>()?.RemoveFromHierarchy();
            var bg = new LiveBackground();
            lumiRoot.Insert(0, bg);
            bg.FadeIn(FadeInMs);
            return bg;
        }

        /// <summary>Settings "Shuffle background now": cross-fade (~0.8 s) to a different scene.</summary>
        public void Shuffle()
        {
            if (!_live) return;
            experimental.animation.Start(resolvedStyle.opacity, 0f, 250, (e, v) => e.style.opacity = v)
                .Ease(Easing.InCubic)
                .OnCompleted(() => { BeginScene(PickScene()); FadeIn(550); });
        }

        /// <summary>Shows a specific scene (QA / store screenshots). Still updates the "last scene" memory.</summary>
        public void ShowScene(Scene scene)
        {
            s_LastScene = (int)scene;
            BeginScene(scene);
        }

        // ---------------------------------------------------------------- lifecycle

        void OnAttach(AttachToPanelEvent e)
        {
            if (e.target != this) return;
            EventBus.Subscribe<ThemeChangedEvent>(OnThemeChanged);
            EventBus.Subscribe<LiveBackgroundToggledEvent>(OnLiveToggled);
            _themeSource = parent;
            if (_themeSource != null)
            {
                _themeSource.RegisterCallback<CustomStyleResolvedEvent>(OnThemeStyleResolved);
                // the root's tokens may still be stale this frame (ThemeService.Apply just swapped the class),
                // so start from the C# palette; the next CustomStyleResolvedEvent refines it from Themes.uss
                SetTarget(ThemeService.Palette(ThemeService.Current), snap: true);
            }
            UpdateTicking();
        }

        void OnDetach(DetachFromPanelEvent e)
        {
            if (e.target != this) return;
            EventBus.Unsubscribe<ThemeChangedEvent>(OnThemeChanged);
            EventBus.Unsubscribe<LiveBackgroundToggledEvent>(OnLiveToggled);
            _themeSource?.UnregisterCallback<CustomStyleResolvedEvent>(OnThemeStyleResolved);
            _themeSource = null;
            _tick?.Pause();
        }

        void OnThemeChanged(ThemeChangedEvent e) => SetTarget(ThemeService.Palette(e.id), snap: false);

        void OnThemeStyleResolved(CustomStyleResolvedEvent e)
        {
            // ignore the style pass between "theme-fade" being added and the theme class swap (old tokens still on the root)
            if (e.target != _themeSource || !_themeSource.ClassListContains(ThemeService.ClassFor(ThemeService.Current))) return;
            ReadTheme(snap: false);
        }

        void OnLiveToggled(LiveBackgroundToggledEvent e)
        {
            if (_live == e.on) return;
            _live = e.on;
            if (_live) { BeginScene(PickScene()); FadeIn(FadeInMs); }
            else BeginScene(_scene); // clears letters, keeps the gradient
            UpdateTicking();
        }

        /// <summary>Theme colours: C# palette for the saved theme, overridden by the root's Themes.uss tokens when present.</summary>
        void ReadTheme(bool snap)
        {
            var pal = ThemeService.Palette(ThemeService.Current);
            var cs = _themeSource?.customStyle;
            if (cs != null)
            {
                if (cs.TryGetValue(BgAProp, out var c)) pal.bgA = c;
                if (cs.TryGetValue(BgBProp, out c)) pal.bgB = c;
                if (cs.TryGetValue(StarProp, out c)) pal.star = c;
                if (cs.TryGetValue(FxAProp, out c)) pal.fxA = c;
                if (cs.TryGetValue(FxBProp, out c)) pal.fxB = c;
                if (cs.TryGetValue(FxAlphaProp, out var a)) pal.fxAlpha = a;
            }
            SetTarget(pal, snap);
        }

        void SetTarget(ThemePalette pal, bool snap)
        {
            if (snap)
            {
                _cur = _from = _to = pal;
                _blendStart = -1f;
                ApplyLetterColours();
            }
            else
            {
                if (pal.SameAs(_to)) return;
                _from = _cur;
                _to = pal;
                _blendStart = Now;
                UpdateTicking();
            }
            Repaint();
        }

        void UpdateTicking()
        {
            bool need = panel != null && (_live || _blendStart >= 0f);
            if (!need) { _tick?.Pause(); return; }
            if (_tick == null) _tick = schedule.Execute(Tick).Every(TickMs);
            else _tick.Resume();
        }

        void Tick()
        {
            if (_blendStart >= 0f)
            {
                float k = Mathf.Clamp01((Now - _blendStart) / BlendSeconds);
                _cur = ThemePalette.Lerp(_from, _to, Easing.InOutQuad(k));
                if (k >= 1f) { _cur = _to; _blendStart = -1f; }
                ApplyLetterColours();
                MarkDirtyRepaint();
                if (!_live) { _fx.MarkDirtyRepaint(); if (_blendStart < 0f) _tick?.Pause(); return; }
            }
            if (!_live) { _tick?.Pause(); return; }

            if (_scene == Scene.Aurora || _scene == Scene.Comets || _scene == Scene.Twinkle) MarkDirtyRepaint();
            if (_scene == Scene.Letters) MoveLetters();
            else _fx.MarkDirtyRepaint();
        }

        void FadeIn(int ms)
        {
            style.opacity = 0f;
            experimental.animation.Start(0f, 1f, ms, (e, v) => e.style.opacity = v)
                .Ease(Easing.OutCubic)
                .OnCompleted(() => style.opacity = StyleKeyword.Null);
        }

        void Repaint()
        {
            MarkDirtyRepaint();
            _fx.MarkDirtyRepaint();
        }

        static float Now => Time.realtimeSinceStartup;
        float Elapsed => Now - _t0;
        static float R() => (float)Rng.NextDouble();
        static float Frac(float v) => v - Mathf.Floor(v);
        const float Tau = Mathf.PI * 2f;

        /// <summary>
        /// Which scenes may be picked at random (Rewards shop: locked scenes are skipped until bought).
        /// Null = every scene. Set once at boot: <c>LiveBackground.SceneFilter = ShopScenes.IsUnlocked;</c>
        /// </summary>
        public static Func<Scene, bool> SceneFilter;

        static readonly int[] s_Pool = new int[SceneCount];

        static Scene PickScene()
        {
            int count = 0;
            for (int i = 0; i < SceneCount; i++)
                if (SceneFilter == null || SceneFilter((Scene)i)) s_Pool[count++] = i;
            if (count == 0) s_Pool[count++] = (int)Scene.Twinkle;      // always keep one scene
            int n = s_Pool[Rng.Next(count)];
            if (count > 1)
                while (n == s_LastScene) n = s_Pool[Rng.Next(count)];  // never the same twice in a row
            s_LastScene = n;
            return (Scene)n;
        }

        static void FillParent(VisualElement ve)
        {
            ve.style.position = Position.Absolute;
            ve.style.left = 0; ve.style.top = 0; ve.style.right = 0; ve.style.bottom = 0;
        }

        // ---------------------------------------------------------------- scene setup (reseeded every open)

        void BeginScene(Scene scene)
        {
            _scene = scene;
            _t0 = Now;
            _count = _cometCount = 0;
            ClearLetters();
            if (_live)
            {
                switch (scene)
                {
                    case Scene.Twinkle:
                        SeedStars(56, 1.4f, 4.2f);
                        SeedComets(1, 7f, 5f);
                        _cometLife = 0.16f; // one quick shooting star every 7-12 s
                        break;
                    case Scene.Drift:
                        for (int i = 0; i < 44; i++)
                            _p[_count++] = new P { x = R(), y = 0f, size = 4f + R() * 10f, phase = R(), dur = 14f + R() * 10f, delay = R() * 24f, color = Rng.Next(3) };
                        break;
                    case Scene.Aurora:
                        SeedStars(24, 1.2f, 2.6f);
                        for (int i = 0; i < _blobs.Length; i++)
                            _blobs[i] = new P { x = -0.2f + R() * 0.77f, y = -0.07f + R() * 0.83f, size = 0.38f + R() * 0.22f, phase = R(), dur = 10f + R() * 8f, color = i % 2 + 1 };
                        break;
                    case Scene.Comets:
                        SeedStars(40, 1.2f, 2.4f);
                        SeedComets(3, 4f, 4f);
                        _cometLife = 0.6f;
                        break;
                    case Scene.Letters:
                        SeedLetters();
                        break;
                }
            }
            Repaint();
        }

        void SeedStars(int n, float minR, float rangeR)
        {
            for (int i = 0; i < n && _count < _p.Length; i++)
                _p[_count++] = new P { x = R(), y = R(), size = minR + R() * rangeR, phase = R(), dur = 2f + R() * 3f, color = Rng.Next(3) };
        }

        void SeedComets(int n, float minDur, float rangeDur)
        {
            _cometCount = Mathf.Min(n, _comets.Length);
            for (int i = 0; i < _cometCount; i++)
                _comets[i] = new P { x = 0.64f + R() * 0.67f, y = -0.05f + R() * 0.38f, dur = minDur + R() * rangeDur, delay = R() * 6f, color = 0 };
        }

        void SeedLetters()
        {
            bool km = Services.TryGet<SaveService>(out var save) && save.Data != null && save.Data.language == "km";
            string set = km ? KhmerLetters : LatinLetters;
            _letterCount = _letters.Length;
            for (int i = 0; i < _letterCount; i++)
            {
                _letterP[i] = new P { x = R() * 0.9f, size = 60f + R() * 85f, phase = R(), dur = 18f + R() * 12f, delay = R() * 30f, color = Rng.Next(3) };
                var label = new Label(set[Rng.Next(set.Length)].ToString()) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("live-bg-letter");
                label.AddToClassList(km ? "km-font" : "display");
                label.style.position = Position.Absolute;
                label.style.left = 0; label.style.top = 0;
                label.style.opacity = 0f; // shown on the first MoveLetters
                _letters[i] = label;
                _letterLayer.Add(label);
            }
            ApplyLetterColours();
            MoveLetters();
        }

        void ClearLetters()
        {
            _letterLayer.Clear();
            for (int i = 0; i < _letters.Length; i++) _letters[i] = null;
            _letterCount = 0;
        }

        void ApplyLetterColours()
        {
            for (int i = 0; i < _letterCount; i++)
            {
                var l = _letters[i];
                if (l != null) l.style.color = _cur.Pick(_letterP[i].color);
            }
        }

        void MoveLetters()
        {
            var r = contentRect;
            if (r.width < 1f || r.height < 1f) return;
            float k = r.width / RefWidth, t = Elapsed;
            float alpha = Mathf.Clamp01(0.22f * _cur.fxAlpha);
            for (int i = 0; i < _letterCount; i++)
            {
                var l = _letters[i];
                if (l == null) continue;
                var p = _letterP[i];
                l.style.fontSize = p.size * k;
                float v = 1.08f - Frac((t + p.delay) / p.dur) * 1.25f; // rises from below the bottom to above the top
                float x = p.x * r.width + Mathf.Sin(t * Tau / 4f + p.phase * Tau) * 39f * k;
                l.style.translate = new Translate(x, v * r.height);
                l.style.opacity = alpha;
            }
        }

        // ---------------------------------------------------------------- drawing: base layer (meshes)

        void DrawBase(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width < 1f || r.height < 1f) return;
            var pal = _cur;

            // vertical gradient, always (this is the whole picture when live background is off)
            var m = mgc.Allocate(4, 6);
            m.SetNextVertex(V(r.xMin, r.yMin, pal.bgA));
            m.SetNextVertex(V(r.xMax, r.yMin, pal.bgA));
            m.SetNextVertex(V(r.xMax, r.yMax, pal.bgB));
            m.SetNextVertex(V(r.xMin, r.yMax, pal.bgB));
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
            m.SetNextIndex(0); m.SetNextIndex(2); m.SetNextIndex(3);

            if (!_live) return;
            float t = Elapsed, w = r.width, h = r.height;

            if (_scene == Scene.Aurora)
            {
                float blobAlpha = Mathf.Clamp01(0.32f * pal.fxAlpha);
                for (int i = 0; i < _blobs.Length; i++)
                {
                    var b = _blobs[i];
                    float s = 0.5f - 0.5f * Mathf.Cos(Tau * (t / b.dur + b.phase));
                    var c = new Vector2(r.xMin + b.x * w + 0.18f * w * s, r.yMin + b.y * h - 0.128f * w * s);
                    Blob(mgc, c, b.size * w * (1f + 0.25f * s), pal.Pick(b.color), blobAlpha);
                }
                float ribbonAlpha = Mathf.Clamp01(0.26f * pal.fxAlpha);
                Ribbon(mgc, r, t, 0.20f, 1.3f, 0.35f, 0.0f, pal.fxA, ribbonAlpha);
                Ribbon(mgc, r, t, 0.34f, 1.9f, -0.27f, 0.4f, pal.fxB, ribbonAlpha * 0.85f);
            }
            else if (_scene == Scene.Comets || _scene == Scene.Twinkle)
            {
                float k = w / RefWidth;
                for (int i = 0; i < _cometCount; i++)
                    if (CometState(_comets[i], r, t, out var head, out var dir, out var a))
                        Tail(mgc, head, dir, 360f * k, 6f * k, pal.star, a * 0.9f);
            }
        }

        /// <summary>Soft radial blob: centre alpha, mid ring, transparent rim (stands in for a CSS blur).</summary>
        static void Blob(MeshGenerationContext mgc, Vector2 c, float radius, Color col, float alpha)
        {
            const int Seg = 28;
            var inner = col; inner.a = alpha;
            var mid = col; mid.a = alpha * 0.45f;
            var rim = col; rim.a = 0f;
            var m = mgc.Allocate(1 + Seg * 2, Seg * 9);
            m.SetNextVertex(V(c.x, c.y, inner));
            for (int i = 0; i < Seg; i++)
            {
                float ang = i * Tau / Seg;
                var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var pm = c + d * (radius * 0.5f);
                var pr = c + d * radius;
                m.SetNextVertex(V(pm.x, pm.y, mid));  // 1 + 2i
                m.SetNextVertex(V(pr.x, pr.y, rim));  // 2 + 2i
            }
            for (int i = 0; i < Seg; i++)
            {
                int j = (i + 1) % Seg;
                ushort m0 = (ushort)(1 + 2 * i), r0 = (ushort)(2 + 2 * i), m1 = (ushort)(1 + 2 * j), r1 = (ushort)(2 + 2 * j);
                m.SetNextIndex(0); m.SetNextIndex(m0); m.SetNextIndex(m1);
                m.SetNextIndex(m0); m.SetNextIndex(r0); m.SetNextIndex(r1);
                m.SetNextIndex(m0); m.SetNextIndex(r1); m.SetNextIndex(m1);
            }
        }

        /// <summary>Wavy aurora curtain across the screen: transparent top, bright core, quick fade below.</summary>
        static void Ribbon(MeshGenerationContext mgc, Rect r, float t, float baseV, float waves, float speed, float phase, Color col, float alpha)
        {
            const int Cols = 20;
            float w = r.width, h = r.height;
            var clear = col; clear.a = 0f;
            var m = mgc.Allocate(Cols * 3, (Cols - 1) * 12);
            for (int i = 0; i < Cols; i++)
            {
                float u = -0.05f + 1.1f * i / (Cols - 1);
                float x = r.xMin + u * w;
                float wave = Mathf.Sin(Tau * (u * waves + phase) + t * speed);
                float yc = r.yMin + (baseV + 0.035f * wave) * h;
                float th = h * 0.15f * (0.75f + 0.25f * Mathf.Sin(Tau * (u * 0.7f + phase) - t * speed * 0.8f));
                var core = col;
                core.a = alpha * (0.6f + 0.4f * Mathf.Sin(Tau * u * 2.3f + t * 0.9f + phase * 5f));
                m.SetNextVertex(V(x, yc - th, clear));
                m.SetNextVertex(V(x, yc, core));
                m.SetNextVertex(V(x, yc + th * 0.3f, clear));
            }
            for (int i = 0; i < Cols - 1; i++)
            {
                ushort t0 = (ushort)(3 * i), m0 = (ushort)(3 * i + 1), b0 = (ushort)(3 * i + 2);
                ushort t1 = (ushort)(3 * i + 3), m1 = (ushort)(3 * i + 4), b1 = (ushort)(3 * i + 5);
                m.SetNextIndex(t0); m.SetNextIndex(t1); m.SetNextIndex(m1);
                m.SetNextIndex(t0); m.SetNextIndex(m1); m.SetNextIndex(m0);
                m.SetNextIndex(m0); m.SetNextIndex(m1); m.SetNextIndex(b1);
                m.SetNextIndex(m0); m.SetNextIndex(b1); m.SetNextIndex(b0);
            }
        }

        /// <summary>Tapered comet tail: bright at the head, fading to nothing behind it.</summary>
        static void Tail(MeshGenerationContext mgc, Vector2 head, Vector2 dir, float length, float width, Color col, float alpha)
        {
            if (alpha <= 0.01f) return;
            var n = new Vector2(-dir.y, dir.x) * (width * 0.5f);
            var a = head + n;
            var b = head - n;
            var tail = head - dir * length;
            var hc = col; hc.a = alpha;
            var tc = col; tc.a = 0f;
            // keep clockwise winding (y down): swap if the cross product is negative
            if ((b.x - a.x) * (tail.y - a.y) - (b.y - a.y) * (tail.x - a.x) < 0f) { var s = a; a = b; b = s; }
            var m = mgc.Allocate(3, 3);
            m.SetNextVertex(V(a.x, a.y, hc));
            m.SetNextVertex(V(b.x, b.y, hc));
            m.SetNextVertex(V(tail.x, tail.y, tc));
            m.SetNextIndex(0); m.SetNextIndex(1); m.SetNextIndex(2);
        }

        bool CometState(in P c, Rect r, float t, out Vector2 head, out Vector2 dir, out float alpha)
        {
            // mockup: travels (-520, 300) mockup px over the first 60 % of its cycle, fades in by 8 %
            dir = new Vector2(-520f, 300f).normalized;
            head = default; alpha = 0f;
            if (t < c.delay) return false;
            float p = Frac((t - c.delay) / c.dur);
            if (p >= _cometLife) return false;
            float q = p / _cometLife;
            float travel = 1.54f * r.width;
            head = new Vector2(r.xMin + c.x * r.width, r.yMin + c.y * r.height) + dir * (travel * q);
            alpha = q < 0.13f ? q / 0.13f : 1f - (q - 0.13f) / 0.87f;
            return alpha > 0.01f;
        }

        static Vertex V(float x, float y, Color c) => new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = c };

        // ---------------------------------------------------------------- drawing: particle layer (Painter2D)

        void DrawFx(MeshGenerationContext mgc)
        {
            if (!_live) return;
            var r = _fx.contentRect;
            if (r.width < 1f || r.height < 1f) return;
            var p2 = mgc.painter2D;
            var pal = _cur;
            float t = Elapsed, w = r.width, h = r.height, k = w / RefWidth, fa = pal.fxAlpha;

            switch (_scene)
            {
                case Scene.Twinkle:
                    for (int i = 0; i < _count; i++)
                    {
                        var s = _p[i];
                        float tw = 0.5f + 0.5f * Mathf.Sin(Tau * (t / s.dur + s.phase));
                        var c = pal.Pick(s.color);
                        c.a = Mathf.Clamp01((0.15f + 0.85f * tw) * fa);
                        var pos = new Vector2(r.xMin + s.x * w, r.yMin + s.y * h);
                        float rad = s.size * k * (0.6f + 0.4f * tw);
                        Dot(p2, pos, rad, c);
                        if (s.size > 4.6f && tw > 0.6f) Glint(p2, pos, rad * 3.2f, 2f * k, c);
                    }
                    CometHeads(p2, r, t, k, pal);
                    break;

                case Scene.Drift:
                    for (int i = 0; i < _count; i++)
                    {
                        var s = _p[i];
                        float v = 1.05f - Frac((t + s.delay) / s.dur) * 1.15f;
                        float u = s.x + Mathf.Sin(t * 0.6f + s.phase * Tau) * 0.012f;
                        float edge = Mathf.Clamp01((v + 0.05f) * 6f) * Mathf.Clamp01((1.05f - v) * 6f);
                        var c = pal.Pick(s.color);
                        c.a = Mathf.Clamp01(0.55f * fa * edge);
                        var pos = new Vector2(r.xMin + u * w, r.yMin + v * h);
                        float rad = s.size * k;
                        if (s.size > 10f) { var halo = c; halo.a *= 0.25f; Dot(p2, pos, rad * 2.2f, halo); }
                        Dot(p2, pos, rad, c);
                    }
                    break;

                case Scene.Aurora:
                case Scene.Comets:
                    for (int i = 0; i < _count; i++)
                    {
                        var s = _p[i];
                        float tw = 0.5f + 0.5f * Mathf.Sin(Tau * (t / (s.dur * 1.6f) + s.phase));
                        var c = pal.Pick(s.color);
                        c.a = Mathf.Clamp01((0.3f + 0.3f * tw) * fa);
                        Dot(p2, new Vector2(r.xMin + s.x * w, r.yMin + s.y * h), s.size * k, c);
                    }
                    if (_scene == Scene.Comets) CometHeads(p2, r, t, k, pal);
                    break;
            }
        }

        void CometHeads(Painter2D p2, Rect r, float t, float k, ThemePalette pal)
        {
            for (int i = 0; i < _cometCount; i++)
            {
                if (!CometState(_comets[i], r, t, out var head, out _, out var a)) continue;
                var c = pal.star;
                var halo = c; halo.a = 0.22f * a;
                Dot(p2, head, 11f * k, halo);
                c.a = a;
                Dot(p2, head, 4f * k, c);
            }
        }

        static void Dot(Painter2D p2, Vector2 c, float radius, Color col)
        {
            if (col.a <= 0.01f || radius < 0.3f) return;
            p2.fillColor = col;
            p2.BeginPath();
            p2.Arc(c, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            p2.ClosePath();
            p2.Fill();
        }

        static void Glint(Painter2D p2, Vector2 c, float half, float width, Color col)
        {
            col.a *= 0.55f;
            p2.strokeColor = col;
            p2.lineWidth = width;
            p2.lineCap = LineCap.Round;
            p2.BeginPath();
            p2.MoveTo(new Vector2(c.x - half, c.y));
            p2.LineTo(new Vector2(c.x + half, c.y));
            p2.MoveTo(new Vector2(c.x, c.y - half));
            p2.LineTo(new Vector2(c.x, c.y + half));
            p2.Stroke();
        }
    }
}
