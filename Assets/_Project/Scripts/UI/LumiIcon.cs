using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Small stroke icons drawn with Painter2D (no image assets). Shapes are authored on a 24×24 grid and scale to the
    /// element size. Colour: the USS custom property <c>--icon-color</c> if set on the element, else the inherited text colour.
    /// Use <see cref="Into"/> to fill an existing (empty) UXML element, or put &lt;Lumi.UI.LumiIcon shape="Gear" /&gt; in UXML.
    /// </summary>
    [UxmlElement]
    public partial class LumiIcon : VisualElement
    {
        public enum Shape { None, Gear, Play, Plus, StarMap, Gift, Trophy, Bag, Music, MusicOff, Sound, SoundOff, Home }

        static readonly CustomStyleProperty<Color> IconColorProp = new("--icon-color");

        Shape _shape;
        Color? _custom;

        [UxmlAttribute]
        public Shape shape
        {
            get => _shape;
            set { if (_shape == value) return; _shape = value; MarkDirtyRepaint(); }
        }

        public LumiIcon() : this(Shape.None) { }

        public LumiIcon(Shape s)
        {
            _shape = s;
            pickingMode = PickingMode.Ignore;
            AddToClassList("lumi-icon");
            generateVisualContent += Paint;
            RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                _custom = e.customStyle.TryGetValue(IconColorProp, out var c) ? c : (Color?)null;
                MarkDirtyRepaint();
            });
        }

        /// <summary>Adds an icon that fills <paramref name="host"/> and returns it.</summary>
        public static LumiIcon Into(VisualElement host, Shape s)
        {
            var icon = new LumiIcon(s);
            icon.style.position = Position.Absolute;
            icon.style.left = 0; icon.style.top = 0; icon.style.right = 0; icon.style.bottom = 0;
            host.Add(icon);
            return icon;
        }

        void Paint(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (_shape == Shape.None || r.width < 1f || r.height < 1f) return;
            float s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2(r.x + (r.width - 24f * s) * 0.5f, r.y + (r.height - 24f * s) * 0.5f);
            var col = _custom ?? resolvedStyle.color;
            var p = mgc.painter2D;
            p.strokeColor = col;
            p.fillColor = col;
            p.lineWidth = 2.2f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;

            void Line(float x1, float y1, float x2, float y2)
            {
                p.BeginPath(); p.MoveTo(P(x1, y1)); p.LineTo(P(x2, y2)); p.Stroke();
            }

            void Circle(float cx, float cy, float rad, bool fill = false)
            {
                p.BeginPath();
                p.MoveTo(P(cx + rad, cy));
                p.Arc(P(cx, cy), rad * s, Angle.Degrees(0f), Angle.Degrees(360f), ArcDirection.Clockwise);
                p.ClosePath();
                if (fill) p.Fill(FillRule.NonZero); else p.Stroke();
            }

            switch (_shape)
            {
                case Shape.Gear:
                    Circle(12, 12, 3.2f);
                    Line(12, 2.5f, 12, 5.5f); Line(12, 18.5f, 12, 21.5f); Line(2.5f, 12, 5.5f, 12); Line(18.5f, 12, 21.5f, 12);
                    Line(5.3f, 5.3f, 7.4f, 7.4f); Line(16.6f, 16.6f, 18.7f, 18.7f); Line(5.3f, 18.7f, 7.4f, 16.6f); Line(16.6f, 7.4f, 18.7f, 5.3f);
                    break;

                case Shape.Play:
                    p.BeginPath(); p.MoveTo(P(7, 4.5f)); p.LineTo(P(19.5f, 12)); p.LineTo(P(7, 19.5f)); p.ClosePath();
                    p.Fill(FillRule.NonZero); p.Stroke();
                    break;

                case Shape.Plus:
                    p.lineWidth = 3f * s;
                    Line(12, 5, 12, 19); Line(5, 12, 19, 12);
                    break;

                case Shape.StarMap:
                    p.BeginPath(); p.MoveTo(P(4, 18)); p.LineTo(P(9, 8)); p.LineTo(P(15, 14)); p.LineTo(P(20, 5)); p.Stroke();
                    Circle(4, 18, 2, true); Circle(9, 8, 2, true); Circle(15, 14, 2, true); Circle(20, 5, 2, true);
                    break;

                case Shape.Gift:
                    p.BeginPath(); p.MoveTo(P(3, 9)); p.LineTo(P(21, 9)); p.LineTo(P(21, 21)); p.LineTo(P(3, 21)); p.ClosePath(); p.Stroke();
                    Line(12, 9, 12, 21); Line(3, 13.5f, 21, 13.5f);
                    p.BeginPath(); p.MoveTo(P(12, 9)); p.QuadraticCurveTo(P(6, 8), P(8, 4.5f)); p.QuadraticCurveTo(P(10.5f, 3), P(12, 9)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(12, 9)); p.QuadraticCurveTo(P(18, 8), P(16, 4.5f)); p.QuadraticCurveTo(P(13.5f, 3), P(12, 9)); p.Stroke();
                    break;

                case Shape.Trophy:
                    p.BeginPath(); p.MoveTo(P(8, 4)); p.LineTo(P(16, 4)); p.LineTo(P(16, 9));
                    p.Arc(P(12, 9), 4 * s, Angle.Degrees(0f), Angle.Degrees(180f), ArcDirection.Clockwise);
                    p.ClosePath(); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(8, 6)); p.LineTo(P(4.5f, 6)); p.QuadraticCurveTo(P(4, 10), P(8.3f, 10.5f)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(16, 6)); p.LineTo(P(19.5f, 6)); p.QuadraticCurveTo(P(20, 10), P(15.7f, 10.5f)); p.Stroke();
                    Line(12, 13, 12, 17); Line(8, 20, 16, 20);
                    break;

                case Shape.Bag:
                    p.BeginPath(); p.MoveTo(P(4, 8)); p.LineTo(P(20, 8)); p.LineTo(P(18.5f, 20)); p.LineTo(P(5.5f, 20)); p.ClosePath(); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(9, 8)); p.LineTo(P(9, 6));
                    p.Arc(P(12, 6), 3 * s, Angle.Degrees(180f), Angle.Degrees(360f), ArcDirection.Clockwise);
                    p.LineTo(P(15, 8)); p.Stroke();
                    break;

                case Shape.Home:
                    p.BeginPath(); p.MoveTo(P(3, 11.5f)); p.LineTo(P(12, 3.5f)); p.LineTo(P(21, 11.5f)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(5.5f, 10)); p.LineTo(P(5.5f, 20.5f)); p.LineTo(P(18.5f, 20.5f)); p.LineTo(P(18.5f, 10)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(10, 20.5f)); p.LineTo(P(10, 14.5f)); p.LineTo(P(14, 14.5f)); p.LineTo(P(14, 20.5f)); p.Stroke();
                    break;

                case Shape.Music:
                case Shape.MusicOff:
                    p.BeginPath(); p.MoveTo(P(9, 18)); p.LineTo(P(9, 5)); p.LineTo(P(20, 3)); p.LineTo(P(20, 16)); p.Stroke();
                    Circle(6, 18, 3); Circle(17, 16, 3);
                    if (_shape == Shape.MusicOff) Line(3, 3, 21, 21);
                    break;

                case Shape.Sound:
                case Shape.SoundOff:
                    p.BeginPath(); p.MoveTo(P(4, 9)); p.LineTo(P(4, 15)); p.LineTo(P(8, 15)); p.LineTo(P(13, 19)); p.LineTo(P(13, 5)); p.LineTo(P(8, 9)); p.ClosePath(); p.Stroke();
                    if (_shape == Shape.SoundOff)
                    {
                        Line(16.5f, 9.5f, 21.5f, 14.5f); Line(21.5f, 9.5f, 16.5f, 14.5f);
                    }
                    else
                    {
                        p.BeginPath(); p.MoveTo(P(16, 9)); p.QuadraticCurveTo(P(19, 12), P(16, 15)); p.Stroke();
                        p.BeginPath(); p.MoveTo(P(18.5f, 6)); p.QuadraticCurveTo(P(23.5f, 12), P(18.5f, 18)); p.Stroke();
                    }
                    break;
            }
        }
    }
}
