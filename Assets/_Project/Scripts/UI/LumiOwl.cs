using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Lumi the owl, drawn with Painter2D (no image assets) on a 96×96 grid scaled to the element size.
    /// Idle motion: gentle bob + tilt, blinks every few seconds, eyes glance left/right now and then.
    /// Colours come from USS custom properties so themes can restyle it:
    /// --owl-body, --owl-shade, --owl-face, --owl-eye, --owl-beak (defaults = Night Sky).
    /// Use in code (<c>new LumiOwl()</c>) or in UXML (&lt;Lumi.UI.LumiOwl /&gt;).
    /// </summary>
    [UxmlElement]
    public partial class LumiOwl : VisualElement
    {
        static readonly CustomStyleProperty<Color> BodyProp = new("--owl-body");
        static readonly CustomStyleProperty<Color> ShadeProp = new("--owl-shade");
        static readonly CustomStyleProperty<Color> FaceProp = new("--owl-face");
        static readonly CustomStyleProperty<Color> EyeProp = new("--owl-eye");
        static readonly CustomStyleProperty<Color> BeakProp = new("--owl-beak");

        Color _body = new(0.498f, 0.698f, 1f);        // #7FB2FF
        Color _shade = new(0.353f, 0.545f, 0.878f);   // #5A8BE0
        Color _face = new(0.953f, 0.945f, 0.918f);    // #F3F1EA
        Color _eye = new(0.071f, 0.094f, 0.227f);     // #12183A
        Color _beak = new(1f, 0.71f, 0.278f);         // #FFB547

        /// <summary>Turn the idle bob/blink on or off (e.g. a still owl inside a dialog).</summary>
        [UxmlAttribute] public bool animate { get; set; } = true;
        /// <summary>Bob height in px.</summary>
        [UxmlAttribute] public float bobAmount { get; set; } = 12f;

        IVisualElementScheduledItem _tick;
        float _t0, _nextBlink, _blinkStart = -10f, _nextGlance;
        float _gaze, _gazeTarget;
        float _blink;          // 0 = open, 1 = closed
        readonly System.Random _rng = new();

        const float BlinkDuration = 0.16f;

        public LumiOwl()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("lumi-owl");
            generateVisualContent += Paint;
            RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyle);
            RegisterCallback<AttachToPanelEvent>(_ => Start());
            RegisterCallback<DetachFromPanelEvent>(_ => Stop());
        }

        /// <summary>Blink right now (e.g. when the player taps Lumi).</summary>
        public void Blink() => _blinkStart = Now;

        static float Now => Time.realtimeSinceStartup;

        void OnCustomStyle(CustomStyleResolvedEvent e)
        {
            var cs = e.customStyle;
            if (cs.TryGetValue(BodyProp, out var c)) _body = c;
            if (cs.TryGetValue(ShadeProp, out c)) _shade = c;
            if (cs.TryGetValue(FaceProp, out c)) _face = c;
            if (cs.TryGetValue(EyeProp, out c)) _eye = c;
            if (cs.TryGetValue(BeakProp, out c)) _beak = c;
            MarkDirtyRepaint();
        }

        void Start()
        {
            _t0 = Now;
            _nextBlink = _t0 + 1.2f + (float)_rng.NextDouble() * 2f;
            _nextGlance = _t0 + 2.5f;
            _tick?.Pause();
            _tick = schedule.Execute(Tick).Every(16);
        }

        void Stop()
        {
            _tick?.Pause();
            _tick = null;
        }

        void Tick()
        {
            if (!animate)
            {
                style.translate = StyleKeyword.Null;
                style.rotate = StyleKeyword.Null;
                return;
            }
            float now = Now, t = now - _t0;

            // bob (3 s period) with a slower, slightly offset tilt
            float bob = Mathf.Sin(t * Mathf.PI * 2f / 3f);
            style.translate = new Translate(0, -bob * bobAmount);
            style.rotate = new Rotate(Angle.Degrees(Mathf.Sin(t * Mathf.PI * 2f / 4.6f) * 2.5f));

            bool repaint = false;

            // blink: quick close/open, sometimes a double blink
            if (now >= _nextBlink)
            {
                _blinkStart = now;
                bool twice = _rng.NextDouble() < 0.25;
                _nextBlink = now + (twice ? BlinkDuration + 0.12f : 2.6f + (float)_rng.NextDouble() * 2.8f);
            }
            float bt = (now - _blinkStart) / BlinkDuration;
            float blink = bt >= 0f && bt <= 1f ? Mathf.Sin(bt * Mathf.PI) : 0f;
            if (!Mathf.Approximately(blink, _blink)) { _blink = blink; repaint = true; }

            // glance: eyes drift to a new spot every few seconds
            if (now >= _nextGlance)
            {
                _gazeTarget = _rng.Next(3) - 1;            // -1, 0, 1
                _nextGlance = now + 2f + (float)_rng.NextDouble() * 3f;
            }
            float g = Mathf.MoveTowards(_gaze, _gazeTarget, 0.08f);
            if (!Mathf.Approximately(g, _gaze)) { _gaze = g; repaint = true; }

            if (repaint) MarkDirtyRepaint();
        }

        void Paint(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width < 1f || r.height < 1f) return;
            float s = Mathf.Min(r.width, r.height) / 96f;
            var o = new Vector2(r.x + (r.width - 96f * s) * 0.5f, r.y + (r.height - 96f * s) * 0.5f);
            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;
            var p = mgc.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;

            // body with ear tufts
            p.fillColor = _body;
            p.BeginPath();
            p.MoveTo(P(20, 30));
            p.LineTo(P(28, 14));
            p.LineTo(P(38, 26));
            p.QuadraticCurveTo(P(48, 22), P(58, 26));
            p.LineTo(P(68, 14));
            p.LineTo(P(76, 30));
            p.QuadraticCurveTo(P(84, 44), P(80, 62));
            p.QuadraticCurveTo(P(74, 86), P(48, 86));
            p.QuadraticCurveTo(P(22, 86), P(16, 62));
            p.QuadraticCurveTo(P(12, 44), P(20, 30));
            p.ClosePath();
            p.Fill(FillRule.NonZero);

            // little wings
            p.fillColor = _shade;
            p.BeginPath(); p.MoveTo(P(19, 56)); p.QuadraticCurveTo(P(12, 68), P(24, 78)); p.QuadraticCurveTo(P(22, 66), P(19, 56)); p.ClosePath(); p.Fill(FillRule.NonZero);
            p.BeginPath(); p.MoveTo(P(77, 56)); p.QuadraticCurveTo(P(84, 68), P(72, 78)); p.QuadraticCurveTo(P(74, 66), P(77, 56)); p.ClosePath(); p.Fill(FillRule.NonZero);

            // eyes
            float open = 1f - _blink;
            Eye(p, P(36, 46), P(38 + _gaze * 2.5f, 47), s, open);
            Eye(p, P(60, 46), P(58 + _gaze * 2.5f, 47), s, open);

            // beak
            p.fillColor = _beak;
            p.BeginPath(); p.MoveTo(P(44, 58)); p.LineTo(P(52, 58)); p.LineTo(P(48, 66)); p.ClosePath(); p.Fill(FillRule.NonZero);

            // belly smile
            p.strokeColor = _shade;
            p.lineWidth = 3f * s;
            p.BeginPath(); p.MoveTo(P(30, 70)); p.QuadraticCurveTo(P(48, 80), P(66, 70)); p.Stroke();
        }

        void Eye(Painter2D p, Vector2 c, Vector2 pupil, float s, float open)
        {
            const float R = 13f, PR = 6f;
            if (open < 0.18f)
            {
                // closed: a soft lid line
                p.strokeColor = _eye;
                p.lineWidth = 3f * s;
                p.BeginPath();
                p.MoveTo(c + new Vector2(-R * 0.75f, 0) * s);
                p.QuadraticCurveTo(c + new Vector2(0, R * 0.55f) * s, c + new Vector2(R * 0.75f, 0) * s);
                p.Stroke();
                return;
            }
            p.fillColor = _face;
            Ellipse(p, c, R * s, R * s * open);
            p.Fill(FillRule.NonZero);
            p.fillColor = _eye;
            Ellipse(p, pupil, PR * s, PR * s * Mathf.Min(1f, open * 1.2f));
            p.Fill(FillRule.NonZero);
            // tiny highlight
            p.fillColor = _face;
            Ellipse(p, pupil + new Vector2(1.8f, -1.8f) * s, 1.6f * s, 1.6f * s * open);
            p.Fill(FillRule.NonZero);
        }

        static void Ellipse(Painter2D p, Vector2 c, float rx, float ry)
        {
            const float k = 0.5523f;
            p.BeginPath();
            p.MoveTo(c + new Vector2(rx, 0));
            p.BezierCurveTo(c + new Vector2(rx, ry * k), c + new Vector2(rx * k, ry), c + new Vector2(0, ry));
            p.BezierCurveTo(c + new Vector2(-rx * k, ry), c + new Vector2(-rx, ry * k), c + new Vector2(-rx, 0));
            p.BezierCurveTo(c + new Vector2(-rx, -ry * k), c + new Vector2(-rx * k, -ry), c + new Vector2(0, -ry));
            p.BezierCurveTo(c + new Vector2(rx * k, -ry), c + new Vector2(rx, -ry * k), c + new Vector2(rx, 0));
            p.ClosePath();
        }
    }
}
