using System;

namespace Lumi.Gameplay
{
    public enum TextSize { Small, Normal, Large }

    /// <summary>
    /// Text size setting (F-G1): Small / Normal / Large saved as PlayerData.settings.textScale 0.9 / 1 / 1.15
    /// and shown through the USS classes "text-s" / "text-m" / "text-l" on the ".lumi-root" element.
    /// </summary>
    public static class TextScaleRules
    {
        public const float SmallScale = 0.9f;
        public const float NormalScale = 1f;
        public const float LargeScale = 1.15f;

        public const string SmallClass = "text-s";
        public const string NormalClass = "text-m";
        public const string LargeClass = "text-l";

        public static readonly string[] AllClasses = { SmallClass, NormalClass, LargeClass };

        public static float ScaleOf(TextSize size) => size switch
        {
            TextSize.Small => SmallScale,
            TextSize.Large => LargeScale,
            _ => NormalScale,
        };

        /// <summary>Nearest size for a saved value. Missing / broken values (0, NaN) read as Normal.</summary>
        public static TextSize SizeOf(float scale)
        {
            if (float.IsNaN(scale) || scale <= 0f) return TextSize.Normal;
            float ds = Math.Abs(scale - SmallScale), dn = Math.Abs(scale - NormalScale), dl = Math.Abs(scale - LargeScale);
            if (ds < dn && ds <= dl) return TextSize.Small;
            if (dl < dn) return TextSize.Large;
            return TextSize.Normal;
        }

        public static string ClassOf(TextSize size) => size switch
        {
            TextSize.Small => SmallClass,
            TextSize.Large => LargeClass,
            _ => NormalClass,
        };

        public static string ClassOf(float scale) => ClassOf(SizeOf(scale));

        public static string LabelOf(TextSize size) => size switch
        {
            TextSize.Small => "Small",
            TextSize.Large => "Large",
            _ => "Normal",
        };
    }
}
