using System;
using System.Collections.Generic;
using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;
using LumiSettings = Lumi.Core.Settings;

namespace Lumi.UI
{
    /// <summary>
    /// Settings [13] (F-G1, F-E2, F-E6, F-G4, F-K3). Every toggle applies instantly and saves.
    /// Theme · Sound &amp; feel (music, sound effects, vibration, live background, new background, daily reminder) ·
    /// Language · Game (how to play, text size, reduced motion, reset) · About (credits, privacy policy, version).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SettingsScreen : MonoBehaviour
    {
        public const string CreditsScene = "Credits";

        static readonly (string code, string name, bool km)[] Languages =
        {
            ("en", "English", false), ("fr", "Français", false), ("es", "Español", false), ("km", "ភាសាខ្មែរ", true),
        };

        static readonly (string button, TextSize size)[] TextSizes =
        {
            ("ts-small", TextSize.Small), ("ts-normal", TextSize.Normal), ("ts-large", TextSize.Large),
        };

        VisualElement _root, _lumiRoot, _list;
        LiveBackground _bg;
        Label _toast;
        IVisualElementScheduledItem _toastJob;
        readonly List<Action> _renderers = new();

        static SaveService Save => Services.Get<SaveService>();
        static LumiSettings Prefs => Save.Data.settings;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            AudioService.Ensure();
            _renderers.Clear();
            _root = GetComponent<UIDocument>().rootVisualElement;
            _lumiRoot = _root.Need<VisualElement>("root");
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_lumiRoot);
            ThemeService.Apply(_lumiRoot);
            DisplayPrefs.Apply(_lumiRoot);
            AudioService.HookButtons(_root);
            _bg = LiveBackground.AttachTo(_lumiRoot);

            ThemeService.BuildPicker(_root.Need<VisualElement>("theme-list"), id =>
            {
                UiUtil.Pop(_root.Q("theme-" + id));
                ShowToast(Loc.F("Theme: {0}", Loc.T(Array.Find(ThemeService.All, t => t.id == id).name)));
            });

            // Sound & feel
            BindToggle("music", s => s.music, (s, v) => s.music = v, _ => AudioService.Refresh());
            BindToggle("sfx", s => s.sfx, (s, v) => s.sfx = v, on => { AudioService.Refresh(); if (on) AudioService.Play("place"); });
            BindToggle("vibration", s => s.vibration, (s, v) => s.vibration = v, on => { if (on) Haptics.Success(); });
            BindLiveBackground();
            _root.Need<Button>("bg-shuffle").clicked += () => _bg?.Shuffle();
            BindToggle("reminder", s => s.reminder, (s, v) => s.reminder = v,
                on => ShowToast(Loc.T(on ? "Daily reminder on" : "Daily reminder off")));

            // Language
            _list = _root.Need<VisualElement>("lang-list");
            BuildLanguages();

            // Game
            _root.Need<Button>("how-to-play").clicked += HowToPlay;
            BindTextSize();
            BindToggle("reduced-motion", s => s.reducedMotion, (s, v) => s.reducedMotion = v, _ => ReducedMotion.Apply(_lumiRoot));
            _root.Need<Button>("reset").clicked += ResetProgress;

            // About
            _root.Need<Button>("credits").clicked += () => ScreenTransition.Go(_lumiRoot, CreditsScene);
            _root.Need<Button>("privacy-row").clicked += () => PrivacyPopup.Show(_lumiRoot);
            _root.Need<Label>("version").text = "v" + Application.version;

            _toast = _root.Need<Label>("toast");
            _toast.Show(false);
            _root.Need<Button>("back").clicked += GoBack;

            Loc.Apply(_lumiRoot);
            if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("settings-stack"), "st-enter", 60, 120);
        }

        // ---------- toggles ----------

        /// <summary>A row with a switch: flips the setting, saves, re-renders, then runs <paramref name="after"/> with the new value.</summary>
        void BindToggle(string name, Func<LumiSettings, bool> get, Action<LumiSettings, bool> set, Action<bool> after = null)
        {
            var row = _root.Need<Button>(name);
            void Render() => row.EnableInClassList("st-on", get(Prefs));
            Render();
            _renderers.Add(Render);
            row.clicked += () =>
            {
                bool v = !get(Prefs);
                set(Prefs, v);
                Save.Save();
                Render();
                UiUtil.Pop(row.Q(className: "st-switch") ?? row);
                after?.Invoke(v);
            };
        }

        void BindLiveBackground()
        {
            var row = _root.Need<Button>("live-bg");
            void Render() => row.EnableInClassList("st-on", ThemeService.LiveBackgroundOn);
            Render();
            _renderers.Add(Render);
            row.clicked += () =>
            {
                ThemeService.SetLiveBackground(!ThemeService.LiveBackgroundOn);
                Render();
                UiUtil.Pop(row.Q(className: "st-switch") ?? row);
            };
        }

        void BindTextSize()
        {
            void Render()
            {
                var current = TextScaleRules.SizeOf(Prefs.textScale);
                foreach (var (button, size) in TextSizes) _root.Need<Button>(button).EnableInClassList("st-seg-on", size == current);
            }
            foreach (var (button, size) in TextSizes)
            {
                var b = _root.Need<Button>(button);
                b.clicked += () =>
                {
                    if (TextScaleRules.SizeOf(Prefs.textScale) == size) return;
                    Prefs.textScale = TextScaleRules.ScaleOf(size);
                    Save.Save();
                    Render();
                    TextScale.Apply(_lumiRoot);
                    UiUtil.Pop(b);
                    ShowToast(Loc.F("Text size: {0}", Loc.T(TextScaleRules.LabelOf(size))));
                };
            }
            Render();
            _renderers.Add(Render);
        }

        void RenderAll()
        {
            foreach (var r in _renderers) r();
            DisplayPrefs.Apply(_lumiRoot);
            AudioService.Refresh();
        }

        // ---------- language ----------

        void BuildLanguages()
        {
            _list.Clear();
            var db = Services.Get<WordDatabase>();
            foreach (var (code, name, km) in Languages)
            {
                var pack = db != null ? db.GetPack(code) : null;
                var row = new Button(() => Pick(code, name)) { name = "lang-" + code };
                row.AddToClassList("settings-row");
                var left = new VisualElement { pickingMode = PickingMode.Ignore };
                var title = new Label(name) { pickingMode = PickingMode.Ignore };
                title.AddToClassList("settings-row-title");
                if (km) title.AddToClassList("km-font");
                int solved = Save.Data.GetProgress(code).solved;
                var sub = new Label(pack == null ? Loc.T("Coming soon") : Loc.F("{0} words · {1} solved", pack.words.Count, solved)) { pickingMode = PickingMode.Ignore };
                sub.AddToClassList("settings-row-sub");
                sub.style.unityTextAlign = TextAnchor.MiddleLeft;
                left.Add(title); left.Add(sub);
                var check = new VisualElement { pickingMode = PickingMode.Ignore };
                check.AddToClassList("check");
                row.Add(left); row.Add(check);
                row.SetEnabled(pack != null);
                row.EnableInClassList("selected", Save.Data.language == code);
                _list.Add(row);
            }
        }

        void Pick(string code, string name)
        {
            if (Save.Data.language == code) return;
            Save.Data.language = code;
            Save.Data.flags.languageChosen = true;
            Save.Save();
            BuildLanguages();
            Loc.Apply(_lumiRoot);
            UiUtil.Pop(_list.Q("lang-" + code));
            ShowToast(Loc.F("Language: {0}", name));
        }

        // ---------- game ----------

        void HowToPlay()
        {
            Save.Data.flags.tutorialDone = false;
            Save.Save();
            ShowToast(Loc.T("The tutorial will show on your next word"));
        }

        void ResetProgress()
        {
            ConfirmDialog.Show(_lumiRoot, "Reset progress?",
                "This erases solved words in every language, your sparks and hints. It can't be undone.",
                "Erase everything", "Keep my progress", () =>
                {
                    Save.ResetAll();
                    Save.Save();
                    BuildLanguages();
                    RenderAll();
                    ShowToast(Loc.T("Progress reset"));
                }, danger: true);
        }

        // ---------- misc ----------

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1600);
        }

        /// <summary>Where Back goes: Home by default, or the Game when Settings was opened from Pause.</summary>
        public static string ReturnScene = GameBootstrap.MainScene;

        void GoBack()
        {
            var to = ReturnScene;
            ReturnScene = GameBootstrap.MainScene;
            ScreenTransition.Go(_lumiRoot, to, back: true);
        }

        void Update() => BackButton.Poll(() =>
        {
            if (PrivacyPopup.CloseIfOpen(_lumiRoot)) return;
            if (ConfirmDialog.CloseIfOpen(_lumiRoot)) return;
            GoBack();
        });
    }
}
