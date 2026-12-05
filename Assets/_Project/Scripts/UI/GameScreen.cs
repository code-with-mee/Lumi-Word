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
        VisualElement _root, _slots, _dock, _clueCard, _solved, _done;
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

            _root = GetComponent<UIDocument>().rootVisualElement;
            new SafeArea(_root.Need<VisualElement>("safe"));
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

            _root.Need<Button>("pause").clicked += GoBack;
            _root.Need<Button>("erase").clicked += () => _session?.Erase();
            _root.Need<Button>("shuffle").clicked += () => { _session?.Shuffle(_rng); UiUtil.Pop(_dock); };
            _root.Need<Button>("check").clicked += () => Evaluate(true);
            _root.Need<Button>("hints").clicked += UseHint;
            _root.Need<Button>("next").clicked += NextWord;
            _root.Need<Button>("done-home").clicked += GoBack;

            _solved.Show(false);
            _done.Show(false);
            _toast.Show(false);
            StartWord();
        }

        void OnDisable()
        {
            if (_session != null) _session.Changed -= OnChanged;
        }

        void StartWord()
        {
            if (_session != null) _session.Changed -= OnChanged;
            var word = _progress.CurrentWord;
            if (word == null)
            {
                _session = null;
                _done.Show(true);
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
            Render();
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
            }
            for (int i = 0; i < _session.Dock.Count; i++)
            {
                var b = (Button)_dock[i];
                b.text = _session.Dock[i];
                bool used = _session.IsDockUsed(i);
                b.EnableInClassList("used", used);
                b.SetEnabled(!used);
            }
            _hintNote.Show(_session.State.hinted.Count > 0);
            _sparks.text = Data.sparks.ToString("N0");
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
            Data.sparks += reward;
            _progress.MarkSolved();
            _save.Save();                                    // reward saved before any animation
            EventBus.Publish(new WordSolvedEvent(word.id, hints));
            EventBus.Publish(new SparksChangedEvent(Data.sparks));

            _session.Changed -= OnChanged;
            _session = null;                                 // board is finished: buttons do nothing until Next
            _solvedWord.text = word.answer;
            _solvedReward.text = reward > 0 ? $"+{reward} sparks · streak ×{Data.streak}" : "Solved with a hint · no sparks this time";
            _solvedFact.text = word.fact;
            _solvedFact.Show(!string.IsNullOrEmpty(word.fact));
            _solved.Show(true);
            _sparks.text = Data.sparks.ToString("N0");
        }

        void NextWord()
        {
            _solved.Show(false);
            StartWord();
        }

        /// <summary>Phase 3 placeholder: reveal one tile for free. Phase 4 adds the 5-per-day limit and spark costs.</summary>
        void UseHint()
        {
            if (_session == null) return;
            if (_session.RevealOne() < 0) { ShowToast("Nothing left to reveal"); return; }
            if (_session.IsFull) Evaluate(false);
        }

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Show(true);
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Show(false)).StartingIn(1500);
        }

        void GoBack() => GameBootstrap.OpenScene(GameBootstrap.MainScene);

        void Update()
        {
            BackButton.Poll(GoBack);
            if (_session == null || _solved.resolvedStyle.display == DisplayStyle.Flex) { if (_solved.resolvedStyle.display == DisplayStyle.Flex && EnterPressed()) NextWord(); return; }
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
