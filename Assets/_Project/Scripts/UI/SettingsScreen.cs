using Lumi.Core;
using Lumi.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Settings [13] (early version): language switch (D16 — English by default, other languages only here)
    /// and reset progress. Theme, sound and other toggles are added in Phase 7.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class SettingsScreen : MonoBehaviour
    {
        static readonly (string code, string name, bool km)[] Languages =
        {
            ("en", "English", false), ("fr", "Français", false), ("es", "Español", false), ("km", "ភាសាខ្មែរ", true),
        };

        VisualElement _root, _list;
        Label _toast;
        IVisualElementScheduledItem _toastJob, _resetJob;
        bool _resetArmed;

        static SaveService Save => Services.Get<SaveService>();

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _root = GetComponent<UIDocument>().rootVisualElement;
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_root.Need<VisualElement>("root"));
            _list = _root.Need<VisualElement>("lang-list");
            _toast = _root.Need<Label>("toast");
            _toast.Show(false);
            _root.Need<Button>("back").clicked += GoBack;
            _root.Need<Button>("reset").clicked += ResetProgress;
            BuildLanguages();
        }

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
                var sub = new Label(pack == null ? "Coming soon" : $"{pack.words.Count} words · {solved} solved") { pickingMode = PickingMode.Ignore };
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
            foreach (var row in _list.Children()) row.EnableInClassList("selected", row.name == "lang-" + code);
            UiUtil.Pop(_list.Q("lang-" + code));
            ShowToast($"Language: {name}");
        }

        void ResetProgress()
        {
            var note = _root.Q<Label>("reset-note");
            var row = _root.Q<Button>("reset");
            if (!_resetArmed)
            {
                _resetArmed = true;
                note.text = "Tap again to erase everything";
                row.AddToClassList("danger");
                _resetJob?.Pause();
                _resetJob = row.schedule.Execute(() => { _resetArmed = false; note.text = "All languages, sparks and hints"; row.RemoveFromClassList("danger"); }).StartingIn(3000);
                return;
            }
            _resetJob?.Pause();
            _resetArmed = false;
            Save.ResetAll();
            Save.Save();
            note.text = "All languages, sparks and hints";
            row.RemoveFromClassList("danger");
            BuildLanguages();
            ShowToast("Progress reset");
        }

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1400);
        }

        void GoBack() => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.MainScene, back: true);

        void Update() => BackButton.Poll(GoBack);
    }
}
