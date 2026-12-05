using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Achievement pictures for Trophies [14], drawn with Painter2D on a 24×24 grid (no image assets).
    /// Colour = the element's resolved text colour, so USS (theme variables) decides it.
    /// </summary>
    public sealed class TrophyIcon : VisualElement
    {
        AchievementIcon _icon;

        public AchievementIcon Icon
        {
            get => _icon;
            set { _icon = value; MarkDirtyRepaint(); }
        }

        public TrophyIcon(AchievementIcon icon)
        {
            _icon = icon;
            pickingMode = PickingMode.Ignore;
            AddToClassList("tr-icon-art");
            generateVisualContent += Paint;
            RegisterCallback<CustomStyleResolvedEvent>(_ => MarkDirtyRepaint());
        }

        void Paint(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (r.width < 1f || r.height < 1f) return;
            float s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2(r.x + (r.width - 24f * s) * 0.5f, r.y + (r.height - 24f * s) * 0.5f);
            var col = resolvedStyle.color;
            var p = mgc.painter2D;
            p.strokeColor = col;
            p.fillColor = col;
            p.lineWidth = 2.2f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            Vector2 P(float x, float y) => o + new Vector2(x, y) * s;

            void Line(float x1, float y1, float x2, float y2) { p.BeginPath(); p.MoveTo(P(x1, y1)); p.LineTo(P(x2, y2)); p.Stroke(); }

            void Circle(float cx, float cy, float rad, bool fill)
            {
                p.BeginPath();
                p.Arc(P(cx, cy), rad * s, Angle.Degrees(0f), Angle.Degrees(360f), ArcDirection.Clockwise);
                p.ClosePath();
                if (fill) p.Fill(FillRule.NonZero); else p.Stroke();
            }

            void Ellipse(float cx, float cy, float rx, float ry)
            {
                const float k = 0.5523f;
                p.BeginPath();
                p.MoveTo(P(cx + rx, cy));
                p.BezierCurveTo(P(cx + rx, cy + ry * k), P(cx + rx * k, cy + ry), P(cx, cy + ry));
                p.BezierCurveTo(P(cx - rx * k, cy + ry), P(cx - rx, cy + ry * k), P(cx - rx, cy));
                p.BezierCurveTo(P(cx - rx, cy - ry * k), P(cx - rx * k, cy - ry), P(cx, cy - ry));
                p.BezierCurveTo(P(cx + rx * k, cy - ry), P(cx + rx, cy - ry * k), P(cx + rx, cy));
                p.ClosePath();
                p.Stroke();
            }

            void Star(float cx, float cy, float outer, float inner, int points, float rotDeg)
            {
                p.BeginPath();
                for (int i = 0; i < points * 2; i++)
                {
                    float a = (rotDeg + i * 180f / points) * Mathf.Deg2Rad;
                    float rad = i % 2 == 0 ? outer : inner;
                    var pt = P(cx + Mathf.Cos(a) * rad, cy + Mathf.Sin(a) * rad);
                    if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
                }
                p.ClosePath();
                p.Fill(FillRule.NonZero);
            }

            void Sparkle(float cx, float cy, float rad)
            {
                p.BeginPath();
                p.MoveTo(P(cx, cy - rad));
                p.QuadraticCurveTo(P(cx, cy), P(cx + rad, cy));
                p.QuadraticCurveTo(P(cx, cy), P(cx, cy + rad));
                p.QuadraticCurveTo(P(cx, cy), P(cx - rad, cy));
                p.QuadraticCurveTo(P(cx, cy), P(cx, cy - rad));
                p.ClosePath();
                p.Fill(FillRule.NonZero);
            }

            switch (_icon)
            {
                case AchievementIcon.Star:
                    Star(12, 12.8f, 10f, 4.2f, 5, -90f);
                    break;

                case AchievementIcon.Moon:
                    // crescent: outer arc on the left, inner arc of a circle centred to the right
                    p.BeginPath();
                    p.MoveTo(P(12, 3));
                    p.Arc(P(12, 12), 9 * s, Angle.Degrees(-90f), Angle.Degrees(90f), ArcDirection.CounterClockwise);
                    p.Arc(P(17.5f, 12), 10.6f * s, Angle.Degrees(121.6f), Angle.Degrees(238.4f), ArcDirection.Clockwise);
                    p.ClosePath();
                    p.Fill(FillRule.NonZero);
                    Sparkle(18.5f, 6, 2.6f);
                    break;

                case AchievementIcon.Sparkle:
                    Sparkle(10, 13, 8.5f);
                    Sparkle(18.5f, 5.5f, 3.5f);
                    Sparkle(19, 18.5f, 2.4f);
                    break;

                case AchievementIcon.Galaxy:
                    Circle(12, 12, 2.6f, true);
                    p.BeginPath(); p.MoveTo(P(12, 5)); p.QuadraticCurveTo(P(21, 5), P(19.5f, 13)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(12, 19)); p.QuadraticCurveTo(P(3, 19), P(4.5f, 11)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(5.5f, 7)); p.QuadraticCurveTo(P(8, 3.5f), P(12, 5)); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(18.5f, 17)); p.QuadraticCurveTo(P(16, 20.5f), P(12, 19)); p.Stroke();
                    break;

                case AchievementIcon.Sun:
                    Circle(12, 12, 4.4f, true);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        Line(12 + Mathf.Cos(a) * 7.2f, 12 + Mathf.Sin(a) * 7.2f, 12 + Mathf.Cos(a) * 10f, 12 + Mathf.Sin(a) * 10f);
                    }
                    break;

                case AchievementIcon.Comet:
                    Circle(16.5f, 7.5f, 4f, true);
                    Line(13, 11, 4, 20);
                    Line(10.5f, 7.5f, 4.5f, 13.5f);
                    Line(16.5f, 13.5f, 10.5f, 19.5f);
                    break;

                case AchievementIcon.Burst:
                    Star(12, 12, 11f, 4.6f, 8, -90f);
                    break;

                case AchievementIcon.Lantern:
                    p.BeginPath();
                    p.MoveTo(P(9, 16));
                    p.QuadraticCurveTo(P(9, 13.5f), P(7.5f, 12));
                    p.Arc(P(12, 9), 5.6f * s, Angle.Degrees(147f), Angle.Degrees(33f), ArcDirection.Clockwise);
                    p.QuadraticCurveTo(P(15, 13.5f), P(15, 16));
                    p.ClosePath();
                    p.Stroke();
                    Line(9.5f, 19, 14.5f, 19);
                    Line(10.5f, 21.5f, 13.5f, 21.5f);
                    Line(12, 16, 12, 12);
                    break;

                case AchievementIcon.Constellation:
                    p.BeginPath(); p.MoveTo(P(3.5f, 18)); p.LineTo(P(8.5f, 9)); p.LineTo(P(14.5f, 14)); p.LineTo(P(20.5f, 5)); p.Stroke();
                    Line(14.5f, 14, 19, 20);
                    Circle(3.5f, 18, 2f, true); Circle(8.5f, 9, 2.2f, true); Circle(14.5f, 14, 2f, true); Circle(20.5f, 5, 2.4f, true); Circle(19, 20, 1.6f, true);
                    break;

                case AchievementIcon.Crown:
                    p.BeginPath();
                    p.MoveTo(P(3, 18)); p.LineTo(P(3, 8)); p.LineTo(P(8, 12.5f)); p.LineTo(P(12, 5)); p.LineTo(P(16, 12.5f));
                    p.LineTo(P(21, 8)); p.LineTo(P(21, 18)); p.ClosePath();
                    p.Fill(FillRule.NonZero);
                    p.lineWidth = 2.6f * s;
                    Line(3.5f, 21, 20.5f, 21);
                    break;

                case AchievementIcon.Calendar:
                    p.BeginPath(); p.MoveTo(P(4, 6)); p.LineTo(P(20, 6)); p.LineTo(P(20, 20.5f)); p.LineTo(P(4, 20.5f)); p.ClosePath(); p.Stroke();
                    Line(4, 10.5f, 20, 10.5f);
                    Line(8.5f, 3.5f, 8.5f, 7.5f); Line(15.5f, 3.5f, 15.5f, 7.5f);
                    Star(12, 15.6f, 3.6f, 1.6f, 5, -90f);
                    break;

                case AchievementIcon.Orbit:
                    Circle(12, 12, 3.4f, true);
                    Ellipse(12, 12, 10f, 4.6f);
                    Circle(19.5f, 8.6f, 1.9f, true);
                    break;

                case AchievementIcon.Globe:
                    Circle(12, 12, 9f, false);
                    Ellipse(12, 12, 4f, 9f);
                    Line(3, 12, 21, 12);
                    break;
            }
        }
    }
}
