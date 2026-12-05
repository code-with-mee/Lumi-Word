using Lumi.Core;
using Lumi.Gameplay;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Text size (F-G1). Puts one of "text-s" / "text-m" / "text-l" on the ".lumi-root" element from
    /// PlayerData.settings.textScale (0.9 / 1 / 1.15). The classes (Accessibility.uss, appended to Lumi.uss) scale the
    /// root font-size and the main reading text (clues, facts, settings rows, dialogs, toasts, buttons); tiles, slots
    /// and titles keep their size so layouts never break.
    /// Call <c>TextScale.Apply(root)</c> in OnEnable of every screen, next to ThemeService.Apply.
    /// </summary>
    public static class TextScale
    {
        public static float Current =>
            Services.TryGet<SaveService>(out var s) && s.Data != null ? s.Data.settings.textScale : TextScaleRules.NormalScale;

        public static void Apply(VisualElement root)
        {
            var target = LumiRoot(root);
            if (target == null) return;
            string cls = TextScaleRules.ClassOf(Current);
            foreach (var c in TextScaleRules.AllClasses) target.EnableInClassList(c, c == cls);
        }

        internal static VisualElement LumiRoot(VisualElement root) =>
            root == null ? null : root.ClassListContains("lumi-root") ? root : root.Q(className: "lumi-root") ?? root;
    }

    /// <summary>
    /// Reduced motion (F-G1). Adds ".reduce-motion" to the ".lumi-root" element when PlayerData.settings.reducedMotion
    /// is on; the USS class zeroes transition durations, so popups, toasts and pages snap instead of sliding.
    /// Call <c>ReducedMotion.Apply(root)</c> in OnEnable of every screen. Code-driven animation (ScreenTransition.PlayEnter,
    /// UiUtil.Shake / Stagger, LiveBackground, LumiOwl bob) should check <see cref="On"/> and skip or shorten itself.
    /// </summary>
    public static class ReducedMotion
    {
        public const string ClassName = "reduce-motion";

        public static bool On =>
            Services.TryGet<SaveService>(out var s) && s.Data != null && s.Data.settings.reducedMotion;

        public static void Apply(VisualElement root)
        {
            var target = TextScale.LumiRoot(root);
            target?.EnableInClassList(ClassName, On);
        }
    }

    /// <summary>Applies all player display preferences (text size + reduced motion) to a screen root in one call.</summary>
    public static class DisplayPrefs
    {
        public static void Apply(VisualElement root)
        {
            TextScale.Apply(root);
            ReducedMotion.Apply(root);
        }
    }
}
