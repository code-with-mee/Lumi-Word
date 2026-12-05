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

            _root.Need<Button>("pause").clicked += GoBack;
            _root.Need<Button>("erase").clicked += () => _session?.Erase();
            _root.Need<Button>("shuffle").clicked += () => { if (_session == null) return; _session.Shuffle(_rng); UiUtil.Stagger(_dock, "enter", 18); };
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
            StartWord();
        }

        void OnDisable()
        {
            if (_session != null) _session.Changed -= OnChanged;
        }

        string[] _lastSlots = new string[0];

        void StartWord()
        {
            if (_session != null) _session.Changed -= OnChanged;
            var word = _progress.CurrentWord;
            if (word == null)
            {
                _session = null;
                _done.Open();
                return;
            }
            _session = GameSession.Start(word, _progress.Progress.current, _cfg, _rng, _progress.Pack.words);
            _session.Changed += OnChanged;
            bool km = TileSplitter.IsKhmer(word.lang);
            _root.EnableInClassList("lang-km", km);
            _clue.text = word.clue;
            _clueTag.text = km ? $"CLUE · {word.tiles.Count} TILES" : $"CLUE · {word.tiles.Count} LETTERS";
            _wordNo.text = $"Word {_progress.Progress.solved + 1}";
            _rank.text = $"{word.lang.ToUpper()} · RANK {Mathf.Max(1, word.rank)}";
            BuildSlots();
            _lastSlots = new string[_session.SlotCount];
            Render();
            UiUtil.Stagger(_slots, "enter", 40);
            UiUtil.Stagger(_dock, "enter", 30, 120);
            UiUtil.Pop(_clueCard);
            _save.Save();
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
            if (_session.IsFull) Evaluate(false);
        }

        void OnChanged()
        {
            Render();
            _save.Save();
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
                    if (fromButton) ShowToast("Fill every slot first");
                    break;
                case CheckResult.Wrong:
                    UiUtil.Shake(_slots);
                    ShowToast("Not quite, try again");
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
            if (hints == 0) Data.streak = Mathf.Min(Data.streak + 1, _cfg.maxStreakMultiplier);
            else Data.streak = 0;
            int reward = hints == 0 ? _cfg.solveReward * Mathf.Max(1, Data.streak) : 0;
            _eco.Add(reward);
            _progress.MarkSolved();
            _save.Save();                                    // reward saved before any animation
            EventBus.Publish(new WordSolvedEvent(word.id, hints));

            _session.Changed -= OnChanged;
            _session = null;                                 // board is finished: buttons do nothing until Next
            _solvedWord.text = word.answer;
            _solvedReward.text = reward > 0 ? $"+{reward} sparks · streak ×{Data.streak}" : "Solved with a hint · no sparks this time";
            _solvedFact.text = word.fact;
            _solvedFact.Show(!string.IsNullOrEmpty(word.fact));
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
            _solved.Close(150);
            StartWord();
        }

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
            _hintFree.text = _hints.Unlimited ? "Editor demo · unlimited free hints" : $"{free} of {_cfg.freeHintsPerDay} free hints left today" + (extra > 0 ? $" · +{extra} extra" : "");
            _hintBalance.text = $"You have {Data.sparks:N0} sparks";
            SetRow("reveal", HintKind.Reveal);
            SetRow("clear", HintKind.ClearWrong);
            SetRow("solve", HintKind.Solve);
            _root.Q<Label>("sub-clear").text = _session.State.clearedWrong ? "Already used on this word" : "Removes letters not in the word";
        }

        void SetRow(string id, HintKind kind)
        {
            var price = _root.Q<Label>("price-" + id);
            bool withHints = _hints.PaidWithHints(kind);
            price.text = withHints ? (_hints.HintCost(kind) > 1 && !_hints.Unlimited ? $"{_hints.HintCost(kind)} free" : "Free") : $"{_hints.SparkCost(kind)} sparks";
            price.EnableInClassList("sparks", !withHints);
            _root.Q<Button>("hint-" + id).SetEnabled(HintService.IsAvailable(kind, _session));
        }

        void UseHint(HintKind kind)
        {
            if (_session == null) return;
            switch (_hints.TryUse(kind, _session))
            {
                case HintResult.NotAvailable:
                    ShowToast(kind == HintKind.ClearWrong ? "No wrong letters to clear" : "Nothing left to reveal");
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
            _noHintsMsg.text = $"You've used today's {_cfg.freeHintsPerDay} free hints.";
            _noHintsBuy.text = $"Buy 1 hint for {_cfg.buyHintCostSparks} sparks";
            bool canBuy = _eco.CanAfford(_cfg.buyHintCostSparks);
            _noHintsBuy.SetEnabled(canBuy);
            _noHintsEarn.text = canBuy ? $"You have {Data.sparks:N0} sparks" : $"Solve more words to earn sparks ({Data.sparks:N0} / {_cfg.buyHintCostSparks})";
            UpdateRefillTimer();
            _noHints.Open();
        }

        void UpdateRefillTimer()
        {
            var t = _hints.TimeUntilRefill;
            _noHintsTimer.text = $"New free hints in {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
        }

        void BuyHint()
        {
            if (!_hints.BuyExtraHint()) return;
            _save.Save();
            _noHints.Close();
            _sparks.text = Data.sparks.ToString("N0");
            RenderBadge();
            ShowToast("+1 hint");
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
            if (_noHints.IsOpen()) _noHints.Close();
            else if (_sheet.IsOpen()) CloseHintSheet();
            else GoBack();
        }

        void GoBack() => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.MainScene, back: true);

        void Update()
        {
            BackButton.Poll(OnBack);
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
