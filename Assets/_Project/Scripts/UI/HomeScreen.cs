using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>Temporary Home (Main scene) until Phase 6: progress, Play, Settings. Language is chosen in Settings (D16).</summary>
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
            ScreenTransition.PlayEnter(_root.Need<VisualElement>("root"));
            _progress = _root.Need<Label>("progress");
            _sparks = _root.Need<Label>("sparks");
            _root.Need<Button>("play").clicked += () => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.GameScene);
            _root.Need<Button>("settings").clicked += () => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.SettingsScene);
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
        }

        void Update() => BackButton.Poll(() => Application.Quit());
    }
}
