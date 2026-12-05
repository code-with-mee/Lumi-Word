using System;
using System.Collections.Generic;
using Lumi.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>Published by <see cref="ThemeService.Set"/> after the player picks a new theme (F-E2).</summary>
    public readonly struct ThemeChangedEvent
    {
        public readonly string id;
        public readonly string previousId;
        public ThemeChangedEvent(string id, string previousId) { this.id = id; this.previousId = previousId; }
    }

    /// <summary>Published by <see cref="ThemeService.SetLiveBackground"/> when the Settings toggle changes (F-E6).</summary>
    public readonly struct LiveBackgroundToggledEvent
    {
        public readonly bool on;
        public LiveBackgroundToggledEvent(bool on) { this.on = on; }
    }

    /// <summary>Colours used by the live background scenes. Mirrors the scene tokens in Themes.uss.</summary>
    public struct ThemePalette
    {
        public Color bgA, bgB, star, fxA, fxB;
        public float fxAlpha;

        public ThemePalette(string bgA, string bgB, string star, string fxA, string fxB, float fxAlpha)
        {
            this.bgA = ThemeService.Hex(bgA); this.bgB = ThemeService.Hex(bgB); this.star = ThemeService.Hex(star);
            this.fxA = ThemeService.Hex(fxA); this.fxB = ThemeService.Hex(fxB); this.fxAlpha = fxAlpha;
        }

        public Color Pick(int i) => i == 0 ? star : i == 1 ? fxA : fxB;

        public static ThemePalette Lerp(in ThemePalette a, in ThemePalette b, float t) => new ThemePalette
        {
            bgA = Color.Lerp(a.bgA, b.bgA, t), bgB = Color.Lerp(a.bgB, b.bgB, t), star = Color.Lerp(a.star, b.star, t),
            fxA = Color.Lerp(a.fxA, b.fxA, t), fxB = Color.Lerp(a.fxB, b.fxB, t), fxAlpha = Mathf.Lerp(a.fxAlpha, b.fxAlpha, t),
        };

        public bool SameAs(in ThemePalette o) =>
            Close(bgA, o.bgA) && Close(bgB, o.bgB) && Close(star, o.star) && Close(fxA, o.fxA) && Close(fxB, o.fxB) && Mathf.Abs(fxAlpha - o.fxAlpha) < 0.01f;

        static bool Close(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f && Mathf.Abs(a.a - b.a) < 0.004f;
    }

    /// <summary>
    /// Theme system (F-E1, F-E2): three free themes as USS classes on the ".lumi-root" element.
    /// Screens call <see cref="Apply"/> in OnEnable; Settings calls <see cref="Set"/>. A change saves to
    /// PlayerData.theme, publishes <see cref="ThemeChangedEvent"/> and swaps the class on every registered
    /// root with a 0.5 s colour fade (".theme-fade" in Themes.uss).
    /// </summary>
    public static class ThemeService
    {
        public const string NightSky = "night_sky";
        public const string Daybreak = "daybreak";
        public const string Aurora = "aurora";
        public const string FadeClass = "theme-fade";
        const int FadeMs = 500;

        public readonly struct ThemeInfo
        {
            public readonly string id, name, description;
            public readonly Color bg, surface, accent, accent2;
            public ThemeInfo(string id, string name, string description, string bg, string surface, string accent, string accent2)
            {
                this.id = id; this.name = name; this.description = description;
                this.bg = Hex(bg); this.surface = Hex(surface); this.accent = Hex(accent); this.accent2 = Hex(accent2);
            }
        }

        /// <summary>All themes in picker order (all free, PLAN.md D9).</summary>
        public static readonly ThemeInfo[] All =
        {
            new ThemeInfo(Daybreak, "Daybreak", "Warm sunrise, soft clouds", "#FFF4E8", "#FFFFFF", "#FF6F59", "#3E8E9E"),
            new ThemeInfo(NightSky, "Night Sky", "Indigo night, amber glow", "#12183A", "#1E2750", "#FFB547", "#7FB2FF"),
            new ThemeInfo(Aurora, "Aurora", "Deep teal, mint and violet", "#062A2E", "#0D3B40", "#6EF0B5", "#B794FF"),
        };

        static readonly List<VisualElement> Roots = new();
        static string _fallbackId = Daybreak; // used only if SaveService is not registered
        static int _fadeStamp;

        /// <summary>The saved theme id (normalised to a known id).</summary>
        public static string Current =>
            Services.TryGet<SaveService>(out var save) && save.Data != null ? Normalize(save.Data.theme) : _fallbackId;

        public static bool IsValid(string id) => id == NightSky || id == Daybreak || id == Aurora;
        public static string Normalize(string id) => IsValid(id) ? id : Daybreak;

        /// <summary>"night_sky" -> "theme-night-sky".</summary>
        public static string ClassFor(string id) => "theme-" + Normalize(id).Replace('_', '-');

        /// <summary>Applies the saved theme to a ".lumi-root" (no fade) and keeps it updated on later changes.</summary>
        public static void Apply(VisualElement lumiRoot)
        {
            if (lumiRoot == null) return;
            SetClass(lumiRoot, Current);
            if (!Roots.Contains(lumiRoot)) Roots.Add(lumiRoot);
            lumiRoot.UnregisterCallback<DetachFromPanelEvent>(OnRootDetached);
            lumiRoot.RegisterCallback<DetachFromPanelEvent>(OnRootDetached);
        }

        /// <summary>Saves a new theme, re-themes every registered root with a 0.5 s fade and publishes <see cref="ThemeChangedEvent"/>.</summary>
        public static void Set(string id)
        {
            id = Normalize(id);
            var previous = Current;
            if (id == previous) return;

            if (Services.TryGet<SaveService>(out var save) && save.Data != null)
            {
                save.Data.theme = id;
                save.Save();
            }
            else _fallbackId = id;

            int stamp = ++_fadeStamp;
            foreach (var root in Roots.ToArray())
            {
                if (root.panel == null) { Roots.Remove(root); continue; }
                FadeTo(root, id, stamp);
            }
            EventBus.Publish(new ThemeChangedEvent(id, previous));
        }

        /// <summary>Live background setting (F-E6): saves and notifies every <see cref="LiveBackground"/>.</summary>
        public static bool LiveBackgroundOn =>
            !Services.TryGet<SaveService>(out var save) || save.Data?.settings == null || save.Data.settings.liveBackground;

        public static void SetLiveBackground(bool on)
        {
            if (Services.TryGet<SaveService>(out var save) && save.Data?.settings != null)
            {
                if (save.Data.settings.liveBackground == on) return;
                save.Data.settings.liveBackground = on;
                save.Save();
            }
            EventBus.Publish(new LiveBackgroundToggledEvent(on));
        }

        /// <summary>Scene colours per theme. Fallback when Themes.uss scene tokens are not resolved; keep in sync with Themes.uss.</summary>
        public static ThemePalette Palette(string id)
        {
            switch (Normalize(id))
            {
                case Daybreak: return new ThemePalette("#FBEFEA", "#FFDDC2", "#FFB547", "#FF6F59", "#3E8E9E", 1.15f);
                case Aurora: return new ThemePalette("#03191D", "#0A3B3D", "#EAFBF6", "#6EF0B5", "#B794FF", 1f);
                default: return new ThemePalette("#0B1031", "#1E2A5E", "#F3F1EA", "#FFB547", "#7FB2FF", 1f);
            }
        }

        /// <summary>
        /// Builds the three theme rows (Settings [13], theme section) into <paramref name="list"/> using the
        /// existing ".settings-row" styles plus ".theme-*" picker styles from Themes.uss. Selection applies instantly.
        /// </summary>
        public static void BuildPicker(VisualElement list, Action<string> onPicked = null)
        {
            if (list == null) return;
            list.Clear();
            foreach (var info in All)
            {
                var id = info.id;
                var row = new Button { name = "theme-" + id };
                row.AddToClassList("settings-row");
                row.AddToClassList("theme-row");

                var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
                swatch.AddToClassList("theme-swatch");
                swatch.style.backgroundColor = info.bg;
                foreach (var c in new[] { info.accent, info.accent2, info.surface })
                {
                    var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                    dot.AddToClassList("theme-swatch-dot");
                    dot.style.backgroundColor = c;
                    swatch.Add(dot);
                }

                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.AddToClassList("theme-row-text");
                var title = new Label(info.name) { pickingMode = PickingMode.Ignore };
                title.AddToClassList("settings-row-title");
                var sub = new Label(info.description) { pickingMode = PickingMode.Ignore };
                sub.AddToClassList("settings-row-sub");
                text.Add(title);
                text.Add(sub);

                var check = new VisualElement { pickingMode = PickingMode.Ignore };
                check.AddToClassList("check");

                row.Add(swatch);
                row.Add(text);
                row.Add(check);
                row.EnableInClassList("selected", Current == id);
                row.clicked += () =>
                {
                    Set(id);
                    foreach (var r in list.Children()) r.EnableInClassList("selected", r.name == "theme-" + id);
                    onPicked?.Invoke(id);
                };
                list.Add(row);
            }
        }

        // ---------------------------------------------------------------------------------------------

        static void FadeTo(VisualElement root, string id, int stamp)
        {
            // 1) enable colour transitions, 2) swap the theme class after a style pass, 3) drop the transitions again
            root.AddToClassList(FadeClass);
            root.schedule.Execute(() => SetClass(root, id)).StartingIn(34);
            root.schedule.Execute(() => { if (stamp == _fadeStamp) root.RemoveFromClassList(FadeClass); }).StartingIn(34 + FadeMs + 120);
        }

        static void SetClass(VisualElement root, string id)
        {
            foreach (var info in All) root.RemoveFromClassList(ClassFor(info.id));
            root.AddToClassList(ClassFor(id));
        }

        static void OnRootDetached(DetachFromPanelEvent e)
        {
            if (e.currentTarget is not VisualElement ve || e.target != e.currentTarget) return;
            Roots.Remove(ve);
            ve.UnregisterCallback<DetachFromPanelEvent>(OnRootDetached);
            ve.RemoveFromClassList(FadeClass);
        }

        internal static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
