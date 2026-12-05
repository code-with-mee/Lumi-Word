using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>Temporary Home (Main scene) until Phase 6: progress, Play, language switch for testing.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HomeScreen : MonoBehaviour
    {
        VisualElement _root;
        Label _progress, _sparks;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _root = GetComponent<UIDocument>().rootVisualElement;
            new SafeArea(_root.Need<VisualElement>("safe"));
            _progress = _root.Need<Label>("progress");
            _sparks = _root.Need<Label>("sparks");
            _root.Need<Button>("play").clicked += () => GameBootstrap.OpenScene(GameBootstrap.GameScene);
            foreach (var lang in new[] { "en", "fr", "es", "km" })
            {
                var b = _root.Q<Button>("lang-" + lang);
                if (b == null) continue;
                var l = lang;
                b.clicked += () => { Data.language = l; Save.Save(); Refresh(); };
            }
            _root.Need<Button>("reset").clicked += () => { Save.ResetAll(); Save.Save(); Refresh(); };
            Refresh();
        }

        static SaveService Save => Services.Get<SaveService>();
        static PlayerData Data => Save.Data;

        void Refresh()
        {
            var wp = new WordProgress(Data, Services.Get<WordDatabase>());
            _progress.text = wp.Pack == null
                ? $"No word pack for '{Data.language}' yet"
                : $"{Data.language.ToUpper()} · word {Mathf.Min(wp.Progress.solved + 1, wp.TotalWords)} of {wp.TotalWords}";
            _sparks.text = Data.sparks.ToString("N0");
            foreach (var lang in new[] { "en", "fr", "es", "km" })
                _root.Q<Button>("lang-" + lang)?.EnableInClassList("selected", Data.language == lang);
        }

        void Update() => BackButton.Poll(() => Application.Quit());
    }
}
