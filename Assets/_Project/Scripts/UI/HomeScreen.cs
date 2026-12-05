using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Home [04] (Main scene): Settings, sparks pill, Lumi, rank card, Play word N, and the Star map / Daily gift /
    /// Trophies / Shop grid. Language is chosen only in Settings (D16). Free game, nothing here involves money (D4).
    /// Back = confirm exit dialog.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HomeScreen : MonoBehaviour
    {
        VisualElement _root, _lumiRoot, _stack, _grid, _rankFill, _exit, _giftDot;
        Label _sparks, _rankName, _rankCount, _rankNext, _rankNextName, _playLabel, _toast;
        Button _play;
        LumiOwl _owl;
        DailyGiftPopup _gift;
        IVisualElementScheduledItem _toastJob, _twinkleJob;
        float _fillTarget;
        bool _finished;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _root = GetComponent<UIDocument>().rootVisualElement;
            _lumiRoot = _root.Need<VisualElement>("root");
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_lumiRoot);
            DisplayPrefs.Apply(_lumiRoot);
            AudioService.HookButtons(GetComponent<UIDocument>().rootVisualElement);
            ThemeService.Apply(_lumiRoot);
            LiveBackground.AttachTo(_lumiRoot);

            _stack = _root.Need<VisualElement>("home-stack");
            _grid = _root.Need<VisualElement>("home-grid");
            _sparks = _root.Need<Label>("sparks");
            _rankName = _root.Need<Label>("rank-name");
            _rankCount = _root.Need<Label>("rank-count");
            _rankNext = _root.Need<Label>("rank-next");
            _rankNextName = _root.Need<Label>("rank-next-name");
            _rankFill = _root.Need<VisualElement>("rank-fill");
            _play = _root.Need<Button>("play");
            _playLabel = _root.Need<Label>("play-label");
            _giftDot = _root.Need<VisualElement>("gift-dot");
            _toast = _root.Need<Label>("toast");
            _exit = _root.Need<VisualElement>("exit-confirm");

            // drawn art: owl + icons (no image assets)
            _owl = new LumiOwl();
            _owl.AddToClassList("hp-owl");
            _root.Need<VisualElement>("owl-slot").Add(_owl);
            var dialogOwl = new LumiOwl { animate = false };
            dialogOwl.AddToClassList("hp-owl");
            _root.Need<VisualElement>("exit-owl-slot").Add(dialogOwl);
            LumiIcon.Into(_root.Need<VisualElement>("settings-icon"), LumiIcon.Shape.Gear);
            LumiIcon.Into(_root.Need<VisualElement>("plus-icon"), LumiIcon.Shape.Plus);
            LumiIcon.Into(_root.Need<VisualElement>("play-icon"), LumiIcon.Shape.Play);
            LumiIcon.Into(_root.Need<VisualElement>("starmap-icon"), LumiIcon.Shape.StarMap);
            LumiIcon.Into(_root.Need<VisualElement>("gift-icon"), LumiIcon.Shape.Gift);
            LumiIcon.Into(_root.Need<VisualElement>("trophies-icon"), LumiIcon.Shape.Trophy);
            LumiIcon.Into(_root.Need<VisualElement>("shop-icon"), LumiIcon.Shape.Bag);

            // navigation
            _root.Need<Button>("settings").clicked += () => Go(GameBootstrap.SettingsScene);
            _play.clicked += OnPlay;
            _root.Need<Button>("starmap").clicked += OpenStarMap;
            _gift = new DailyGiftPopup(_root);
            _root.Need<Button>("gift").clicked += _gift.Open;
            _root.Need<Button>("trophies").clicked += () => Go(TrophiesScreen.SceneName);
            _root.Need<Button>("shop").clicked += OpenShop;
            _root.Need<Button>("sparks-pill").clicked += OpenShop;
            _root.Need<VisualElement>("hero").RegisterCallback<PointerDownEvent>(_ => _owl.Blink());

            // exit dialog
            _root.Need<Button>("exit-no").clicked += () => _exit.Close();
            _root.Need<Button>("exit-yes").clicked += QuitGame;
            _exit.RegisterCallback<PointerDownEvent>(e => { if (e.target == _exit) _exit.Close(); });

            _toast.Show(false);
            _exit.Show(false);
            _giftDot.Show(DailyGiftPopup.ShouldShowBadge());

            Refresh();
            Loc.Apply(_lumiRoot);

            // staggered entrance: the stack rows, then the four grid tiles, then the rank bar fills
            UiUtil.Stagger(_stack, "hp-enter", 70, 60);
            UiUtil.Stagger(_grid, "hp-enter", 55, 380);
            _rankFill.style.width = Length.Percent(0);
            _rankFill.schedule.Execute(() => _rankFill.style.width = Length.Percent(_fillTarget * 100f)).StartingIn(420);
            StartTwinkle();
        }

        void OnDisable()
        {
            _toastJob?.Pause();
            _twinkleJob?.Pause();
            _gift?.Stop();
        }

        static SaveService Save => Services.Get<SaveService>();
        static PlayerData Data => Save.Data;

        void Refresh()
        {
            _sparks.text = Data.sparks.ToString("N0");
            _root.Need<VisualElement>("trophies-dot").Show(AchievementService.AnyClaimable(Data, Services.Get<GameConfig>().wordsPerRank));

            var cfg = Services.Get<GameConfig>();
            int perRank = Mathf.Max(1, cfg.wordsPerRank);
            var wp = new WordProgress(Data, Services.Get<WordDatabase>());
            int total = wp.TotalWords;

            if (wp.Pack == null || total == 0)
            {
                _finished = true;
                _rankName.text = Loc.F("RANK {0} · {1}", 1, Loc.Rank(1).ToUpperInvariant());
                _rankCount.text = "";
                _rankNext.text = Loc.F("No words for '{0}' yet.", Data.language);
                _rankNextName.text = "";
                _playLabel.text = Loc.T("More coming");
                _fillTarget = 0f;
                return;
            }

            int solved = Mathf.Clamp(wp.Progress.solved, 0, total);
            _finished = solved >= total;
            int index = _finished ? total - 1 : solved;                 // 0-based word being played (or the last one)
            int rank = Ranks.RankOfIndex(index, perRank);
            int first = Ranks.FirstIndexOfRank(rank, perRank);
            int rankSize = Mathf.Clamp(total - first, 1, perRank);      // a short pack may end mid-rank
            int doneInRank = Mathf.Clamp(solved - first, 0, rankSize);

            _rankName.text = Loc.F("RANK {0} · {1}", rank, Loc.Rank(rank).ToUpperInvariant());
            _fillTarget = doneInRank / (float)rankSize;

            if (_finished)
            {
                _rankCount.text = Loc.F("{0} of {1}", rankSize, rankSize);
                _rankNext.text = Loc.T("Every star is lit. More words are coming soon!");
                _rankNextName.text = "";
                _playLabel.text = Loc.T("More coming");
                return;
            }

            _rankCount.text = Loc.F("Word {0} of {1}", doneInRank + 1, rankSize);
            int left = rankSize - doneInRank;
            bool lastRank = rank >= Ranks.Count || first + rankSize >= total;
            if (lastRank)
            {
                _rankNext.text = left == 1 ? Loc.T("1 word left in the final rank") : Loc.F("{0} words left in the final rank", left);
                _rankNextName.text = "";
            }
            else
            {
                _rankNext.text = left == 1 ? Loc.T("1 word until you reach") : Loc.F("{0} words until you reach", left);
                _rankNextName.text = Loc.Rank(rank + 1);
            }
            _playLabel.text = Loc.F("Play word {0}", solved + 1);
        }

        void OnPlay()
        {
            if (_finished) { ShowToast(Loc.T("More words are coming soon")); return; }
            GameLaunch.Next();
            Go(GameBootstrap.GameScene);
        }

        void OpenStarMap()
        {
            Go(GameBootstrap.StarMapScene);
        }

        void Go(string scene) => ScreenTransition.Go(_lumiRoot, scene);

        void OpenShop() => ShopScreen.Open(_lumiRoot, GameBootstrap.MainScene);

        void ComingSoon(string what) => ShowToast(Loc.F("{0} · coming soon", Loc.T(what)));

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1500);
        }

        /// <summary>The little background stars fade in and out at random.</summary>
        void StartTwinkle()
        {
            var stars = _root.Query<VisualElement>(className: "hp-star").ToList();
            if (stars.Count == 0) return;
            var rng = new System.Random();
            _twinkleJob = _stack.schedule.Execute(() =>
            {
                var s = stars[rng.Next(stars.Count)];
                s.ToggleInClassList("hp-dim");
            }).Every(700);
        }

        void OnBack()
        {
            if (_gift != null && _gift.HandleBack()) return;
            if (_exit.IsOpen()) _exit.Close();
            else _exit.Open();
        }

        static void QuitGame()
        {
            Save.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update() => BackButton.Poll(OnBack);
    }
}
