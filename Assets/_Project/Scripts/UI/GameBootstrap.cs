using Lumi.Core;
using Lumi.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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
        public const string ShopScene = "Shop";

        /// <summary>Splash [01]: animated progress while services load, then a smooth transition to Home (D16: no language screen).</summary>
        void Start()
        {
            var doc = GetComponent<UnityEngine.UIElements.UIDocument>();
            if (doc == null) { EnsureBooted(); SceneManager.LoadScene(MainScene); return; }
            var root = doc.rootVisualElement;
            var lumiRoot = root.Q("root");
            new SafeArea(root.Q("safe"));
            EnsureBooted();
            ThemeService.Apply(lumiRoot);
            Loc.Apply(lumiRoot);
            LiveBackground.AttachTo(lumiRoot);
            DisplayPrefs.Apply(lumiRoot);
            var fill = root.Q("splash-fill");
            var status = root.Q<UnityEngine.UIElements.Label>("splash-status");
            var retry = root.Q<UnityEngine.UIElements.Button>("splash-retry");
            root.Q<UnityEngine.UIElements.Label>("splash-version").text = "v" + Application.version;
            retry.Show(false);
            UiUtil.Pop(root.Q("splash-logo"));
            fill.style.width = UnityEngine.UIElements.Length.Percent(15);

            void Boot()
            {
                retry.Show(false);
                status.text = Loc.T("Loading word packs…");
                EnsureBooted();
                var db = Services.Get<WordDatabase>();
                if (db == null || db.packs.Count == 0)
                {
                    status.text = Loc.T("Couldn't load the word packs.");
                    retry.Show(true);
                    return;
                }
                fill.style.width = UnityEngine.UIElements.Length.Percent(60);
                root.schedule.Execute(() => { fill.style.width = UnityEngine.UIElements.Length.Percent(100); status.text = Loc.T("Ready!"); }).StartingIn(350);
                root.schedule.Execute(() => ScreenTransition.Go(lumiRoot, MainScene)).StartingIn(1000);
            }
            retry.clicked += () => { Services.Clear(); Boot(); };
            root.schedule.Execute(Boot).StartingIn(250);
        }

        /// <summary>
        /// The project enters Play Mode without a domain reload (faster iteration), so static state from the last
        /// session survives. Reset it before any scene loads, or EnsureBooted would skip creating the audio object etc.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Services.Clear();
            EventBus.Clear();
            GameLaunch.ReplayIndex = -1;
            SettingsScreen.ReturnScene = MainScene;
            ScreenTransition.ResetStatics();
            LocalLog.Stop();                         // EnsureBooted starts it again
        }

        public static void EnsureBooted()
        {
            if (Services.Has<SaveService>()) return;
            Application.targetFrameRate = 60;
            LocalLog.Start();
            var cfg = GameConfig.LoadDefault();
            var db = WordDatabase.LoadDefault();
            if (db == null) Debug.LogError("[Lumi] Resources/WordDatabase missing. Run Lumi > Import Word Packs.");
            var save = new SaveService();
            save.Load();
            Services.Register(cfg);
            Services.Register(db);
            Services.Register(save);
            var time = new SystemTimeProvider();
            Services.Register<ITimeProvider>(time);
            var stats = new Lumi.Gameplay.StatsService(save, time, cfg.wordsPerRank);
            stats.Attach();                          // listens to the EventBus for the whole session
            Services.Register(stats);
            Services.Register(new Lumi.Gameplay.AchievementService(save, cfg.wordsPerRank));
            AudioService.Ensure();
            LiveBackground.SceneFilter = ShopScenes.IsUnlocked;      // Rewards shop: locked scenes are skipped
        }

        public static void OpenScene(string name) => SceneManager.LoadScene(name);
    }
}
