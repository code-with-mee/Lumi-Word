using System;
using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Gameplay screen [06] (Phase 3): clue, answer slots, letter dock, Erase / Shuffle / Check.
    /// Mouse or touch taps tiles; in the Editor you can also type letters, Backspace and Enter.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameScreen : MonoBehaviour
    {
        VisualElement _rankUp, _tutorial;
        PauseController _pause;
        int _tutStep = -1;
        Button _nextBtn;
        VisualElement _root, _slots, _dock, _clueCard, _solved, _done, _sheet, _sheetPanel, _noHints;
        Label _badge, _hintFree, _hintBalance, _noHintsMsg, _noHintsTimer, _noHintsEarn;
        Button _noHintsBuy;
        Economy _eco;
        HintService _hints;
        Label _clue, _clueTag, _wordNo, _rank, _sparks, _hintNote, _toast, _solvedWord, _solvedReward, _solvedFact;

        GameConfig _cfg;
        SaveService _save;
        WordProgress _progress;
        GameSession _session;
        readonly System.Random _rng = new();
        IVisualElementScheduledItem _toastJob;

        PlayerData Data => _save.Data;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _cfg = Services.Get<GameConfig>();
            _save = Services.Get<SaveService>();
            _progress = new WordProgress(Data, Services.Get<WordDatabase>());
            _eco = new Economy(Data);
            _hints = new HintService(Data, _cfg, Services.Get<ITimeProvider>(), _eco)
            {
                Unlimited = Application.isEditor && _cfg.unlimitedHintsInEditor,   // demo only, never in builds
            };

            _root = GetComponent<UIDocument>().rootVisualElement;
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_root.Need<VisualElement>("root"));
            DisplayPrefs.Apply(_root.Need<VisualElement>("root"));
            AudioService.HookButtons(GetComponent<UIDocument>().rootVisualElement);
            ThemeService.Apply(_root.Need<VisualElement>("root"));
            LiveBackground.AttachTo(_root.Need<VisualElement>("root"));
            _slots = _root.Need<VisualElement>("slots");
            _dock = _root.Need<VisualElement>("dock");
            _clueCard = _root.Need<VisualElement>("clue-card");
            _clue = _root.Need<Label>("clue");
            _clueTag = _root.Need<Label>("clue-tag");
            _wordNo = _root.Need<Label>("word-no");
            _rank = _root.Need<Label>("rank");
            _sparks = _root.Need<Label>("sparks");
            _hintNote = _root.Need<Label>("hint-note");
            _toast = _root.Need<Label>("toast");
            _solved = _root.Need<VisualElement>("solved");
            _solvedWord = _root.Need<Label>("solved-word");
            _solvedReward = _root.Need<Label>("solved-reward");
            _solvedFact = _root.Need<Label>("solved-fact");
            _done = _root.Need<VisualElement>("done");
            _rankUp = _root.Need<VisualElement>("rankup");
            _tutorial = _root.Need<VisualElement>("tutorial");
            _root.Need<Button>("tut-next").clicked += NextTutorialStep;
            _root.Need<Button>("tut-skip").clicked += EndTutorial;
            _nextBtn = _root.Need<Button>("next");
            _root.Need<Button>("rankup-claim").clicked += ClaimRankUp;
            _root.Need<Button>("solved-map").clicked += () => { GameLaunch.Next(); GoToMap(); };
            _sheet = _root.Need<VisualElement>("hint-sheet");
            _sheetPanel = _root.Need<VisualElement>("hint-sheet-panel");
            _noHints = _root.Need<VisualElement>("nohints");
            _badge = _root.Need<Label>("hints-badge");
            _hintFree = _root.Need<Label>("hint-free");
            _hintBalance = _root.Need<Label>("hint-balance");
            _noHintsMsg = _root.Need<Label>("nohints-msg");
            _noHintsTimer = _root.Need<Label>("nohints-timer");
            _noHintsEarn = _root.Need<Label>("nohints-earn");
            _noHintsBuy = _root.Need<Button>("nohints-buy");
            _pause = new PauseController(_root,
                onQuit: () => { GameLaunch.Next(); GoToMap(); },
                onSettings: () => { SettingsScreen.ReturnScene = GameBootstrap.GameScene; ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.SettingsScene); },
                onHome: () => { GameLaunch.Next(); GoBack(); });   // letters on this word are saved; Play resumes them

            _root.Need<Button>("pause").clicked += OpenPause;
            _root.Need<Button>("erase").clicked += () => { if (_session != null && _session.Erase()) EventBus.Publish(new UiCueEvent("erase")); };
            _root.Need<Button>("shuffle").clicked += () => { if (_session == null) return; _session.Shuffle(_rng); UiUtil.Stagger(_dock, "enter", 18); EventBus.Publish(new UiCueEvent("shuffle")); };
            _root.Need<Button>("check").clicked += () => Evaluate(true);
            _root.Need<Button>("hints").clicked += OpenHintSheet;
            _root.Need<Button>("hint-close").clicked += CloseHintSheet;
            _sheet.RegisterCallback<PointerDownEvent>(e => { if (e.target == _sheet) CloseHintSheet(); });
            _root.Need<Button>("hint-reveal").clicked += () => UseHint(HintKind.Reveal);
            _root.Need<Button>("hint-clear").clicked += () => UseHint(HintKind.ClearWrong);
            _root.Need<Button>("hint-solve").clicked += () => UseHint(HintKind.Solve);
            _noHintsBuy.clicked += BuyHint;
            _root.Need<Button>("nohints-close").clicked += () => _noHints.Close();
            _root.Need<Button>("next").clicked += NextWord;
            _root.Need<Button>("done-home").clicked += GoBack;

            _solved.Show(false);
            _done.Show(false);
            _toast.Show(false);
            _sheet.Show(false);
            _noHints.Show(false);
            _rankUp.Show(false);
            _tutorial.Show(false);
            StartWord();
            Loc.Apply(_root.Need<VisualElement>("root"));
            if (!Data.flags.tutorialDone && !_replay && _session != null)
                _root.schedule.Execute(StartTutorial).StartingIn(600);
        }

        void OnDisable()
        {
            if (_session != null) _session.Changed -= OnChanged;
        }

        string[] _lastSlots = new string[0];
        int _wordIndex;            // index of the word being played in its pack
        bool _replay;              // replaying a solved word: no rewards, nothing saved (F-C3)
        bool _pendingRankUp;       // show Rank up [09] after the solved overlay
        int _rankUpRank;

        void StartWord()
        {
            if (_session != null) _session.Changed -= OnChanged;
            _replay = GameLaunch.ReplayIndex >= 0 && GameLaunch.ReplayIndex < _progress.Progress.solved;
            _wordIndex = _replay ? GameLaunch.ReplayIndex : _progress.Progress.solved;
            var word = _replay ? _progress.Pack.Get(_wordIndex) : _progress.CurrentWord;
            if (word == null)
            {
                _session = null;
                _done.Open();
                return;
            }
            _session = GameSession.Start(word, _replay ? new CurrentWord() : _progress.Progress.current, _cfg, _rng, _progress.Pack.words);
            _session.Changed += OnChanged;
            bool km = TileSplitter.IsKhmer(word.lang);
            _root.EnableInClassList("lang-km", km);
            _clue.text = word.clue;
            _clueTag.text = Loc.F(km ? "CLUE · {0} TILES" : "CLUE · {0} LETTERS", word.tiles.Count);
            _wordNo.text = Loc.F(_replay ? "Word {0} · replay" : "Word {0}", _wordIndex + 1);
            _rank.text = $"{word.lang.ToUpper()} · {Loc.Rank(Ranks.RankOfIndex(_wordIndex, _cfg.wordsPerRank)).ToUpper()}";
            _nextBtn.text = Loc.T(_replay ? "Back to star map" : "Next word");
            BuildSlots();
            _lastSlots = new string[_session.SlotCount];
            Render();
            UiUtil.Stagger(_slots, "enter", 40);
            UiUtil.Stagger(_dock, "enter", 30, 120);
            UiUtil.Pop(_clueCard);
            if (!_replay) _save.Save();
        }

        void BuildSlots()
        {
            _slots.Clear();
            for (int s = 0; s < _session.SlotCount; s++)
            {
                int slot = s;
                var b = new Button(() => _session.ReturnSlot(slot)) { name = "slot-" + s };
                b.AddToClassList("slot");
                _slots.Add(b);
            }
            _dock.Clear();
            for (int i = 0; i < _session.Dock.Count; i++)
            {
                int idx = i;
                var b = new Button(() => Tap(idx)) { name = "tile-" + i };
                b.AddToClassList("tile");
                _dock.Add(b);
            }
            _dock.EnableInClassList("dock-km", TileSplitter.IsKhmer(_session.Word.lang));
        }

        void Tap(int dockIndex)
        {
            if (_session == null || !_session.Place(dockIndex)) return;
            EventBus.Publish(new UiCueEvent("place"));
            if (_session.IsFull) Evaluate(false);
        }

        void OnChanged()
        {
            Render();
            if (!_replay) _save.Save();
        }

        void Render()
        {
            if (_session == null) return;
            int next = _session.NextEmptySlot;
            for (int s = 0; s < _session.SlotCount; s++)
            {
                var b = (Button)_slots[s];
                var tile = _session.SlotTile(s);
                b.text = tile ?? "";
                b.EnableInClassList("filled", tile != null && !_session.IsSlotHinted(s));
                b.EnableInClassList("hinted", _session.IsSlotHinted(s));
                b.EnableInClassList("active", s == next);
                if (tile != null && s < _lastSlots.Length && _lastSlots[s] != tile) UiUtil.Pop(b);
                if (s < _lastSlots.Length) _lastSlots[s] = tile;
            }
            for (int i = 0; i < _session.Dock.Count; i++)
            {
                var b = (Button)_dock[i];
                b.text = _session.Dock[i];
                bool used = _session.IsDockUsed(i);
                bool removed = _session.IsDockRemoved(i);
                b.EnableInClassList("used", used);
                b.EnableInClassList("removed", removed);
                b.SetEnabled(!used && !removed);
            }
            _hintNote.Show(_session.State.hinted.Count > 0);
            _sparks.text = Data.sparks.ToString("N0");
            RenderBadge();
        }

        void RenderBadge()
        {
            int n = _hints.FreeAndExtra;
            _badge.text = _hints.Unlimited ? "∞" : n.ToString();
            _badge.EnableInClassList("empty", n == 0 && !_hints.Unlimited);
            _badge.EnableInClassList("infinite", _hints.Unlimited);
        }

        void Evaluate(bool fromButton)
        {
            if (_session == null) return;
            switch (_session.Check())
            {
                case CheckResult.Incomplete:
                    if (fromButton) ShowToast(Loc.T("Fill every slot first"));
                    break;
                case CheckResult.Wrong:
                    UiUtil.Shake(_slots);
                    EventBus.Publish(new WrongAnswerEvent());
                    EventBus.Publish(new UiCueEvent("wrong"));
                    ShowToast(Loc.T("Not quite, try again"));
                    Data.streak = 0;
                    _save.Save();
                    break;
                case CheckResult.Correct:
                    Solved();
                    break;
            }
        }

        void Solved()
        {
            var word = _session.Word;
            int hints = _session.State.hintsUsed;
            int reward = 0;
            _pendingRankUp = false;
            if (!_replay)
            {
                if (hints == 0) Data.streak = Mathf.Min(Data.streak + 1, _cfg.maxStreakMultiplier);
                else Data.streak = 0;
                reward = hints == 0 ? _cfg.solveReward * Mathf.Max(1, Data.streak) : 0;
                _eco.Add(reward);
                if (Ranks.CompletesRank(_wordIndex, _cfg.wordsPerRank, _progress.TotalWords))
                {
                    _pendingRankUp = true;
                    _rankUpRank = Ranks.RankOfIndex(_wordIndex, _cfg.wordsPerRank);
                    RewardRules.GrantRankUp(Data, _cfg, _eco);
                    EventBus.Publish(new RankUpEvent(_rankUpRank));
                }
                _progress.MarkSolved();
                _save.Save();                                // every reward saved before any animation (exactly once)
                EventBus.Publish(new WordSolvedEvent(word.id, hints));
            }

            _session.Changed -= OnChanged;
            _session = null;                                 // board is finished: buttons do nothing until Next
            _solvedWord.text = word.answer;
            _solvedReward.text = _replay ? Loc.T("Replay · no sparks") : reward > 0 ? Loc.F("+{0} sparks · streak ×{1}", reward, Data.streak) : Loc.T("Solved with a hint · no sparks this time");
            _solvedFact.text = word.fact;
            _solvedFact.Show(!string.IsNullOrEmpty(word.fact));
            EventBus.Publish(new UiCueEvent("solved"));
            // celebrate: wave across the slots, then the overlay (reward is already saved above)
            int i = 0;
            foreach (var slot in _slots.Children())
            {
                var sl = slot;
                sl.schedule.Execute(() => sl.AddToClassList("win")).StartingIn(60 * i++);
            }
            _solved.style.display = DisplayStyle.Flex;           // block input during the wave
            _solved.RemoveFromClassList("open");
            _solved.schedule.Execute(() => _solved.AddToClassList("open")).StartingIn(60 * i + 260);
            _sparks.text = Data.sparks.ToString("N0");
        }

        void NextWord()
        {
            if (_replay) { GameLaunch.Next(); GoToMap(); return; }
            _solved.Close(150);
            if (_pendingRankUp) { ShowRankUp(); return; }
            StartWord();
        }

        void ShowRankUp()
        {
            _pendingRankUp = false;
            int next = Mathf.Min(_rankUpRank + 1, Ranks.Count);
            bool lastRank = _progress.Finished;
            _root.Q<Label>("rankup-title").text = lastRank ? Loc.T("All constellations lit!") : Loc.F("You are now a {0}", Loc.Rank(next));
            _root.Q<Label>("rankup-sub").text = Loc.F("{0} complete · rank {1} of {2}", Loc.Rank(_rankUpRank), _rankUpRank, Ranks.Count);
            _root.Q<Label>("rankup-reward").text = Loc.F("+{0} sparks   ·   +{1} hints", _cfg.rankUpReward, RewardRules.RankUpExtraHints);
            _rankUp.Open();
            UiUtil.Stagger(_root.Q("rankup-stars"), "enter", 70, 250);
        }

        void ClaimRankUp()
        {
            _rankUp.Close();
            StartWord();
        }

        // ---------- Tutorial [03]: 3 steps, skippable, once only (F-D3) ----------

        static readonly string[] TutorialText =
        {
            "Hi, I'm Lumi! Read the clue. It describes one word.",
            "Tap letters to fill the slots. Tap a slot to send its letter back. The glowing tile is a good start!",
            "Stuck? Hints reveal letters or clear wrong ones. You get 5 free hints every day.",
        };

        void StartTutorial()
        {
            if (_session == null) return;
            _tutStep = -1;
            _tutorial.Open();
            NextTutorialStep();
        }

        void NextTutorialStep()
        {
            _tutStep++;
            if (_tutStep >= TutorialText.Length) { EndTutorial(); return; }
            _root.Q<Label>("tut-text").text = Loc.T(TutorialText[_tutStep]);
            _root.Q<Button>("tut-next").text = Loc.T(_tutStep == TutorialText.Length - 1 ? "Let's play" : "Next");
            int d = 0;
            foreach (var dot in _root.Q("tut-dots").Children()) dot.EnableInClassList("on", d++ == _tutStep);
            var page = _slots.parent;
            VisualElement focus = _tutStep switch { 0 => _clueCard, 1 => _dock, _ => _root.Q(className: "actions") };
            foreach (var c in page.Children()) c.EnableInClassList("tut-dim", c != focus && !(c == _slots && _tutStep == 1));
            _tutorial.EnableInClassList("at-bottom", _tutStep == 0);
            _tutorial.EnableInClassList("at-top", _tutStep != 0);
            foreach (var t in _dock.Children()) t.RemoveFromClassList("tut-target");
            if (_tutStep == 1 && _session != null)
            {
                for (int i = 0; i < _session.Dock.Count; i++)
                    if (_session.Dock[i] == _session.Word.tiles[0] && !_session.IsDockUsed(i)) { _dock[i].AddToClassList("tut-target"); break; }
            }
            UiUtil.Pop(_root.Q(className: "tut-card"));
        }

        void EndTutorial()
        {
            _tutStep = -1;
            Data.flags.tutorialDone = true;
            _save.Save();
            foreach (var c in _slots.parent.Children()) c.RemoveFromClassList("tut-dim");
            foreach (var t in _dock.Children()) t.RemoveFromClassList("tut-target");
            _tutorial.Close(250);
        }

        void GoToMap() => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.StarMapScene, back: true);

        // ---------- Hints sheet [07] and Out of hints [10] ----------

        void OpenHintSheet()
        {
            if (_session == null) return;
            RefreshHintSheet();
            _sheet.Open();
        }

        void CloseHintSheet() => _sheet.Close(250);

        void RefreshHintSheet()
        {
            int free = _hints.FreeLeft, extra = _hints.Extra;
            _hintFree.text = _hints.Unlimited ? Loc.T("Editor demo · unlimited free hints") : Loc.F("{0} of {1} free hints left today", free, _cfg.freeHintsPerDay) + (extra > 0 ? " · " + Loc.F("+{0} extra", extra) : "");
            _hintBalance.text = Loc.F("You have {0:N0} sparks", Data.sparks);
            SetRow("reveal", HintKind.Reveal);
            SetRow("clear", HintKind.ClearWrong);
            SetRow("solve", HintKind.Solve);
            _root.Q<Label>("sub-clear").text = Loc.T(_session.State.clearedWrong ? "Already used on this word" : "Removes letters not in the word");
        }

        void SetRow(string id, HintKind kind)
        {
            var price = _root.Q<Label>("price-" + id);
            bool withHints = _hints.PaidWithHints(kind);
            price.text = withHints ? (_hints.HintCost(kind) > 1 && !_hints.Unlimited ? Loc.F("{0} free", _hints.HintCost(kind)) : Loc.T("Free")) : Loc.F("{0} sparks", _hints.SparkCost(kind));
            price.EnableInClassList("sparks", !withHints);
            _root.Q<Button>("hint-" + id).SetEnabled(HintService.IsAvailable(kind, _session));
        }

        void UseHint(HintKind kind)
        {
            if (_session == null) return;
            switch (_hints.TryUse(kind, _session))
            {
                case HintResult.NotAvailable:
                    ShowToast(Loc.T(kind == HintKind.ClearWrong ? "No wrong letters to clear" : "Nothing left to reveal"));
                    return;
                case HintResult.CantAfford:
                    CloseHintSheet();
                    OpenNoHints();
                    return;
            }
            _save.Save();
            CloseHintSheet();
            Render();
            if (_session.IsFull) Evaluate(false);
        }

        void OpenNoHints()
        {
            _noHintsMsg.text = Loc.F("You've used today's {0} free hints.", _cfg.freeHintsPerDay);
            _noHintsBuy.text = Loc.F("Buy 1 hint for {0} sparks", _cfg.buyHintCostSparks);
            bool canBuy = _eco.CanAfford(_cfg.buyHintCostSparks);
            _noHintsBuy.SetEnabled(canBuy);
            _noHintsEarn.text = canBuy ? Loc.F("You have {0:N0} sparks", Data.sparks) : Loc.F("Solve more words to earn sparks ({0:N0} / {1})", Data.sparks, _cfg.buyHintCostSparks);
            UpdateRefillTimer();
            _noHints.Open();
        }

        void UpdateRefillTimer()
        {
            var t = _hints.TimeUntilRefill;
            _noHintsTimer.text = Loc.F("New free hints in {0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
        }

        void BuyHint()
        {
            if (!_hints.BuyExtraHint()) return;
            _save.Save();
            _noHints.Close();
            _sparks.text = Data.sparks.ToString("N0");
            RenderBadge();
            ShowToast(Loc.T("+1 hint"));
        }

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1500);
        }

        void OnBack()
        {
            if (_pause.IsOpen) _pause.Close();
            else if (ConfirmDialog.CloseIfOpen(_root.Need<VisualElement>("root"))) { }
            else if (_tutorial.IsOpen()) EndTutorial();
            else if (_rankUp.IsOpen()) ClaimRankUp();
            else if (_noHints.IsOpen()) _noHints.Close();
            else if (_sheet.IsOpen()) CloseHintSheet();
            else if (_solved.IsOpen()) NextWord();
            else if (_done.IsOpen()) GoBack();
            else OpenPause();
        }

        /// <summary>Pause [15] (F-D5): from the button, Android back, or the app going to the background.</summary>
        void OpenPause()
        {
            if (_pause == null || _pause.IsOpen || _solved.IsOpen() || _done.IsOpen() || _rankUp.IsOpen()) return;
            if (_noHints.IsOpen()) _noHints.Close();
            if (_sheet.IsOpen()) CloseHintSheet();
            _pause.Open(_wordIndex + 1);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && _session != null) OpenPause();
        }

        void GoBack() => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.MainScene, back: true);

        void Update()
        {
            BackButton.Poll(OnBack);
            if (_pause.IsOpen) return;
            if (_rankUp.IsOpen()) { if (EnterPressed()) ClaimRankUp(); return; }
            if (_noHints.IsOpen()) { UpdateRefillTimer(); return; }
            if (_sheet.IsOpen()) return;
            if (_session == null || _solved.IsOpen()) { if (_solved.IsOpen() && EnterPressed()) NextWord(); return; }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.backspaceKey.wasPressedThisFrame) _session.Erase();
            if (EnterPressed()) Evaluate(true);
            if (TileSplitter.IsKhmer(_session.Word.lang)) return;
            for (var k = Key.A; k <= Key.Z; k++)
            {
                if (!kb[k].wasPressedThisFrame) continue;
                var letter = ((char)('A' + (k - Key.A))).ToString();
                for (int i = 0; i < _session.Dock.Count; i++)
                    if (_session.Dock[i] == letter && !_session.IsDockUsed(i)) { Tap(i); break; }
            }
        }

        static bool EnterPressed()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
        }
    }
}
