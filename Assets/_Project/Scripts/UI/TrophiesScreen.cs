using System.Collections.Generic;
using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Trophies [14] (F-F2, F-F3): tabs Achievements / My stats with a sliding indicator.
    /// Achievements: drawn icon, name, description, progress bar, spark reward, Claim (grants once via Economy) or DONE.
    /// My stats: big-number cards and per-language progress bars (word totals from the WordDatabase packs).
    /// Offline only (D10), no money anywhere (D4). Back → Home.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class TrophiesScreen : MonoBehaviour
    {
        public const string SceneName = "Trophies";

        static readonly (string code, string name, bool km)[] LanguageNames =
        {
            ("en", "English", false), ("fr", "Français", false), ("es", "Español", false), ("km", "ភាសាខ្មែរ", true),
        };

        VisualElement _root, _lumiRoot, _tabs, _indicator, _achPane, _statsPane, _achList, _empty, _statsGrid, _langList;
        Button _tabAch, _tabStats;
        Label _sparks, _summary, _tabBadge, _toast;
        IVisualElementScheduledItem _toastJob, _sparksJob;
        AchievementService _ach;
        GameConfig _cfg;
        int _tab = -1;
        int _shownSparks;

        static SaveService Save => Services.Get<SaveService>();
        static PlayerData Data => Save.Data;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _cfg = Services.Get<GameConfig>();
            _ach = Services.TryGet<AchievementService>(out var a) ? a : new AchievementService(Save, _cfg.wordsPerRank);

            _root = GetComponent<UIDocument>().rootVisualElement;
            _lumiRoot = _root.Need<VisualElement>("root");
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_lumiRoot);
            DisplayPrefs.Apply(_lumiRoot);
            AudioService.HookButtons(GetComponent<UIDocument>().rootVisualElement);
            ThemeService.Apply(_lumiRoot);
            LiveBackground.AttachTo(_lumiRoot);

            _tabs = _root.Need<VisualElement>("tabs");
            _indicator = _root.Need<VisualElement>("tab-indicator");
            _tabAch = _root.Need<Button>("tab-ach");
            _tabStats = _root.Need<Button>("tab-stats");
            _tabBadge = _root.Need<Label>("tab-badge");
            _achPane = _root.Need<VisualElement>("ach-pane");
            _statsPane = _root.Need<VisualElement>("stats-pane");
            _achList = _root.Need<VisualElement>("ach-list");
            _empty = _root.Need<VisualElement>("ach-empty");
            _statsGrid = _root.Need<VisualElement>("stats-grid");
            _langList = _root.Need<VisualElement>("lang-list");
            _sparks = _root.Need<Label>("sparks");
            _summary = _root.Need<Label>("summary");
            _toast = _root.Need<Label>("toast");

            _root.Need<Button>("back").clicked += GoBack;
            _root.Need<Button>("empty-play").clicked += PlayNext;
            _tabAch.clicked += () => SelectTab(0);
            _tabStats.clicked += () => SelectTab(1);
            _tabs.RegisterCallback<GeometryChangedEvent>(_ => PlaceIndicator(false));

            var emptyIcon = new TrophyIcon(AchievementIcon.Star);
            _root.Need<VisualElement>("empty-icon").Add(emptyIcon);

            _toast.Show(false);
            _shownSparks = Data.sparks;
            _sparks.text = _shownSparks.ToString("N0");

            BuildAchievements();
            BuildStats();
            _statsPane.Show(false);
            SelectTab(0, animate: false);
            Loc.Apply(_lumiRoot);
        }

        void OnDisable()
        {
            _toastJob?.Pause();
            _sparksJob?.Pause();
        }

        // ---------- tabs ----------

        void SelectTab(int tab, bool animate = true)
        {
            if (tab == _tab) return;
            int from = _tab;
            _tab = tab;
            _tabAch.EnableInClassList("selected", tab == 0);
            _tabStats.EnableInClassList("selected", tab == 1);
            PlaceIndicator(animate);
            if (from >= 0) EventBus.Publish(new UiCueEvent("tap"));

            var show = tab == 0 ? _achPane : _statsPane;
            var hide = tab == 0 ? _statsPane : _achPane;
            if (from >= 0 && animate)
            {
                // outgoing pane slides away from the new tab's side, incoming slides in from it
                string outClass = tab == 1 ? "tr-off-left" : "tr-off-right";
                string inClass = tab == 1 ? "tr-off-right" : "tr-off-left";
                hide.AddToClassList(outClass);
                hide.schedule.Execute(() => { hide.Show(false); hide.RemoveFromClassList(outClass); }).StartingIn(260);
                show.AddToClassList(inClass);
                show.Show(true);
                show.schedule.Execute(() => show.RemoveFromClassList(inClass)).StartingIn(30);
            }
            else
            {
                hide.Show(false);
                show.Show(true);
            }

            if (tab == 0)
            {
                _summary.text = SummaryText();
                UiUtil.Stagger(_achList, "tr-enter", 45, from < 0 ? 140 : 60);
                if (_empty.style.display == DisplayStyle.Flex) UiUtil.Pop(_empty);
            }
            else
            {
                _summary.text = Loc.T("Your personal records");
                AnimateStats();
            }
        }

        void PlaceIndicator(bool animate)
        {
            float w = _tabs.contentRect.width;
            if (w <= 0) return;
            float half = w * 0.5f;
            _indicator.EnableInClassList("tr-no-anim", !animate);
            _indicator.style.width = half;
            _indicator.style.translate = new Translate(_tab == 1 ? half : 0, 0);
        }

        // ---------- achievements ----------

        void BuildAchievements()
        {
            _achList.Clear();
            var list = _ach.Sorted();
            bool any = false;
            foreach (var st in list)
            {
                if (st.State != AchievementState.Locked) any = true;
                _achList.Add(MakeRow(st));
            }
            // "nothing unlocked yet": no trophy has any progress
            _empty.Show(!any);
            RefreshBadge();
        }

        VisualElement MakeRow(AchievementStatus st)
        {
            var def = st.Def;
            var row = new VisualElement { name = "ach-" + def.Id };
            row.AddToClassList("tr-row");
            row.AddToClassList(ToneOf(def.Icon));

            var iconBox = new VisualElement { pickingMode = PickingMode.Ignore };
            iconBox.AddToClassList("tr-icon");
            iconBox.Add(new TrophyIcon(def.Icon));
            row.Add(iconBox);

            var mid = new VisualElement { pickingMode = PickingMode.Ignore };
            mid.AddToClassList("tr-mid");
            var name = new Label(Loc.T(def.Name));
            name.AddToClassList("display");
            name.AddToClassList("tr-name");
            var desc = new Label(Loc.T(def.Description));
            desc.AddToClassList("tr-desc");
            var progRow = new VisualElement();
            progRow.AddToClassList("tr-prog-row");
            var bar = new VisualElement();
            bar.AddToClassList("bar");
            bar.AddToClassList("tr-bar");
            var fill = new VisualElement { name = "fill" };
            fill.AddToClassList("bar-fill");
            fill.AddToClassList("tr-bar-fill");
            bar.Add(fill);
            var count = new Label { name = "count" };
            count.AddToClassList("tr-count");
            progRow.Add(bar);
            progRow.Add(count);
            mid.Add(name); mid.Add(desc); mid.Add(progRow);
            row.Add(mid);

            var right = new VisualElement();
            right.AddToClassList("tr-right");
            var reward = new VisualElement { name = "reward", pickingMode = PickingMode.Ignore };
            reward.AddToClassList("tr-reward");
            var coin = new VisualElement();
            coin.AddToClassList("coin");
            coin.AddToClassList("tr-coin");
            var amount = new Label("+" + def.Reward);
            amount.AddToClassList("tr-reward-text");
            reward.Add(coin); reward.Add(amount);
            var claim = new Button { name = "claim", text = Loc.T("Claim") };
            claim.AddToClassList("btn");
            claim.AddToClassList("btn-primary");
            claim.AddToClassList("tr-claim");
            claim.clicked += () => Claim(def.Id, row);
            var done = new Label(Loc.T("DONE")) { name = "done" };
            done.AddToClassList("tr-done");
            right.Add(reward); right.Add(claim); right.Add(done);
            row.Add(right);

            ApplyState(row, st, animateBar: true);
            return row;
        }

        static void ApplyState(VisualElement row, AchievementStatus st, bool animateBar)
        {
            row.EnableInClassList("locked", st.State == AchievementState.Locked);
            row.EnableInClassList("claimable", st.State == AchievementState.Claimable);
            row.EnableInClassList("claimed", st.State == AchievementState.Claimed);
            row.Q<Label>("count").text = $"{st.Current}/{st.Def.Target}";
            row.Q("claim").Show(st.State == AchievementState.Claimable);
            row.Q("done").Show(st.State == AchievementState.Claimed);
            row.Q("reward").Show(st.State != AchievementState.Claimed);
            var fill = row.Q("fill");
            float pct = st.Fraction * 100f;
            if (!animateBar) { fill.style.width = Length.Percent(pct); return; }
            fill.style.width = Length.Percent(0);
            fill.schedule.Execute(() => fill.style.width = Length.Percent(pct)).StartingIn(350);
        }

        static string ToneOf(AchievementIcon icon) => icon switch
        {
            AchievementIcon.Comet or AchievementIcon.Burst or AchievementIcon.Sun or AchievementIcon.Lantern
                or AchievementIcon.Calendar or AchievementIcon.Orbit => "tr-tone-b",
            _ => "tr-tone-a",
        };

        void Claim(string id, VisualElement row)
        {
            int before = Data.sparks;
            if (_ach.TryClaim(id) != ClaimResult.Claimed) return;
            var st = _ach.Status(id);
            ApplyState(row, st, animateBar: false);
            UiUtil.Pop(row);
            UiUtil.Pop(row.Q("done"));
            EventBus.Publish(new UiCueEvent("coin"));
            CountSparks(before, Data.sparks);
            ShowToast(Loc.F("+{0} sparks · {1}", st.Def.Reward, Loc.T(st.Def.Name)));
            _summary.text = SummaryText();
            RefreshBadge();
        }

        string SummaryText()
        {
            int done = _ach.CompletedCount, total = AchievementDefs.All.Count, claim = _ach.ClaimableCount;
            return claim > 0 ? Loc.F("{0} of {1} unlocked · {2} to claim", done, total, claim) : Loc.F("{0} of {1} unlocked", done, total);
        }

        void RefreshBadge()
        {
            int n = _ach.ClaimableCount;
            _tabBadge.text = n.ToString();
            _tabBadge.Show(n > 0);
        }

        void CountSparks(int from, int to)
        {
            _sparksJob?.Pause();
            var pill = _sparks.parent;
            UiUtil.Pop(pill);
            int steps = 18, i = 0;
            _sparksJob = _sparks.schedule.Execute(() =>
            {
                i++;
                float t = 1f - Mathf.Pow(1f - i / (float)steps, 3f);      // ease-out cubic
                _shownSparks = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
                _sparks.text = _shownSparks.ToString("N0");
            }).Every(28).Until(() => i >= steps);
        }

        // ---------- stats ----------

        readonly List<(Label label, int value)> _counters = new();
        readonly List<(VisualElement fill, float pct)> _langBars = new();

        void BuildStats()
        {
            _statsGrid.Clear();
            _langList.Clear();
            _counters.Clear();
            _langBars.Clear();

            var s = StatsService.Ensure(Data, _cfg.wordsPerRank);
            var time = Services.TryGet<ITimeProvider>(out var t) ? t : new SystemTimeProvider();
            int dayStreak = StatsService.LiveDailyStreak(s, time);
            int ranks = s.highestRank;

            AddCard(s.wordsSolved, Loc.T("Words solved"), s.solvedNoHints == 1 ? Loc.T("1 without hints") : Loc.F("{0} without hints", s.solvedNoHints), true);
            AddCard(s.bestStreak, Loc.T("Best streak"), Loc.T("in a row, no hints"), false);
            AddCard(s.daysPlayed, Loc.T("Days played"), Loc.T(s.daysPlayed == 1 ? "1 day under the stars" : "under the stars"), false);
            AddCard(dayStreak, Loc.T("Day streak"), Loc.F("best {0} in a row", s.longestDailyStreak), false);
            AddCard(s.HintsUsedTotal(), Loc.T("Hints used"), Loc.F("{0} reveal · {1} clear · {2} solve", s.hintsReveal, s.hintsClear, s.hintsSolve), false);
            AddCard(s.ranksCompleted, Loc.T("Ranks completed"), ranks > 0 ? Loc.F("best: {0}", Loc.Rank(ranks)) : Loc.T("first rank ahead"), false);
            AddCard(_ach.CompletedCount, Loc.T("Trophies"), Loc.F("of {0} unlocked", AchievementDefs.All.Count), false);
            AddCard(s.wrongAnswers, Loc.T("Wrong guesses"), Loc.T("every miss is a lesson"), false);

            var db = Services.Get<WordDatabase>();
            foreach (var (code, name, km) in LanguageNames)
            {
                var pack = db != null ? db.GetPack(code) : null;
                int total = pack != null ? pack.words.Count : 0;
                var prog = Data.progress.Find(p => p.language == code);
                int solved = Mathf.Clamp(prog != null ? prog.solved : 0, 0, Mathf.Max(0, total));

                var row = new VisualElement { name = "lang-" + code };
                row.AddToClassList("tr-lang");
                row.EnableInClassList("current", Data.language == code);
                var head = new VisualElement();
                head.AddToClassList("tr-lang-head");
                var title = new Label(name);
                title.AddToClassList("tr-lang-name");
                if (km) title.AddToClassList("km-font");
                var count = new Label(total > 0 ? $"{solved} / {total}" : Loc.T("Coming soon"));
                count.AddToClassList("tr-lang-count");
                head.Add(title); head.Add(count);
                var bar = new VisualElement();
                bar.AddToClassList("bar");
                bar.AddToClassList("tr-lang-bar");
                var fill = new VisualElement();
                fill.AddToClassList("bar-fill");
                bar.Add(fill);
                var sub = new Label(LanguageSub(code, solved, total, s));
                sub.AddToClassList("tr-lang-sub");
                row.Add(head); row.Add(bar); row.Add(sub);
                _langList.Add(row);
                _langBars.Add((fill, total > 0 ? 100f * solved / total : 0f));
            }
        }

        string LanguageSub(string code, int solved, int total, PlayerStats s)
        {
            if (total <= 0) return Loc.T("This word pack is on its way");
            if (solved >= total) return Loc.T("Every star lit!");
            int perRank = Mathf.Max(1, _cfg.wordsPerRank);
            int rank = Ranks.RankOfIndex(solved, perRank);
            return Loc.F(Data.language == code ? "Rank {0} · {1} · playing now" : "Rank {0} · {1}", rank, Loc.Rank(rank));
        }

        void AddCard(int value, string label, string sub, bool wide)
        {
            var card = new VisualElement();
            card.AddToClassList("tr-card");
            if (wide) card.AddToClassList("wide");
            var num = new Label("0");
            num.AddToClassList("display");
            num.AddToClassList("tr-card-num");
            var lab = new Label(label);
            lab.AddToClassList("tr-card-label");
            var sl = new Label(sub);
            sl.AddToClassList("tr-card-sub");
            card.Add(num); card.Add(lab); card.Add(sl);
            _statsGrid.Add(card);
            _counters.Add((num, value));
        }

        void AnimateStats()
        {
            UiUtil.Stagger(_statsGrid, "tr-enter", 45, 60);
            UiUtil.Stagger(_langList, "tr-enter", 60, 60 + 45 * _counters.Count);
            foreach (var (label, value) in _counters)
            {
                var l = label; int v = value;
                l.text = "0";
                if (v <= 0) continue;
                int steps = 22, i = 0;
                l.schedule.Execute(() =>
                {
                    i++;
                    float k = 1f - Mathf.Pow(1f - i / (float)steps, 3f);
                    l.text = Mathf.RoundToInt(v * k).ToString("N0");
                }).Every(30).Until(() => i >= steps).StartingIn(200);
            }
            foreach (var (fill, pct) in _langBars)
            {
                var f = fill; float p = pct;
                f.style.width = Length.Percent(0);
                f.schedule.Execute(() => f.style.width = Length.Percent(p)).StartingIn(420);
            }
        }

        // ---------- navigation ----------

        void PlayNext()
        {
            GameLaunch.Next();
            ScreenTransition.Go(_lumiRoot, GameBootstrap.GameScene);
        }

        void GoBack() => ScreenTransition.Go(_lumiRoot, GameBootstrap.MainScene, back: true);

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1600);
        }

        void Update() => BackButton.Poll(GoBack);
    }
}
