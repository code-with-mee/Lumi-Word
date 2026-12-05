using Lumi.Core;
using Lumi.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumi.UI
{
    /// <summary>
    /// Boot scene entry (F-D1): loads config, save and word packs, registers services, then opens Main.
    /// Any scene can call <see cref="EnsureBooted"/> so pressing Play on Game or Main also works in the Editor.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public const string MainScene = "Main";
        public const string GameScene = "Game";
        public const string SettingsScene = "Settings";
        public const string StarMapScene = "StarMap";

        void Start()
        {
            EnsureBooted();
            SceneManager.LoadScene(MainScene);
        }

        public static void EnsureBooted()
        {
            if (Services.Has<SaveService>()) return;
            Application.targetFrameRate = 60;
            var cfg = GameConfig.LoadDefault();
            var db = WordDatabase.LoadDefault();
            if (db == null) Debug.LogError("[Lumi] Resources/WordDatabase missing. Run Lumi > Import Word Packs.");
            var save = new SaveService();
            save.Load();
            Services.Register(cfg);
            Services.Register(db);
            Services.Register(save);
            Services.Register<ITimeProvider>(new SystemTimeProvider());
        }

        public static void OpenScene(string name) => SceneManager.LoadScene(name);
    }
}
