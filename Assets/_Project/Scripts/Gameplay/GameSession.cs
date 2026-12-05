using System;
using System.Collections.Generic;
using System.Linq;
using Lumi.Core;
using Lumi.Data;

namespace Lumi.Gameplay
{
    public enum CheckResult { Incomplete, Wrong, Correct }

    /// <summary>
    /// Pure game logic for one word (F-A2…F-A7): answer slots point at dock tiles.
    /// A dock tile is "used" while a slot holds its index, so letters can never be lost or duplicated.
    /// State lives in a <see cref="CurrentWord"/> so it can be saved and resumed (F-A10).
    /// </summary>
    public sealed class GameSession
    {
        public WordEntry Word { get; }
        public CurrentWord State { get; }

        public event Action Changed;

        public IReadOnlyList<string> Dock => State.dock;
        public int SlotCount => Word.tiles.Count;

        GameSession(WordEntry word, CurrentWord state) { Word = word; State = state; }

        /// <summary>Start a word, resuming saved state if it matches this word.</summary>
        public static GameSession Start(WordEntry word, CurrentWord saved, GameConfig cfg, Random rng, IReadOnlyList<WordEntry> pool = null)
        {
            if (saved != null && saved.IsActive && saved.wordId == word.id && saved.slots.Count == word.tiles.Count
                && DockGenerator.CanSpell(word.tiles, saved.dock))
                return new GameSession(word, saved);

            var state = saved ?? new CurrentWord();
            state.Clear();
            state.wordId = word.id;
            bool km = TileSplitter.IsKhmer(word.lang);
            int dockSize = km ? Math.Min(cfg.khmerDockMax, word.tiles.Count + cfg.khmerDistractors) : cfg.letterDockSize;
            state.dock.AddRange(DockGenerator.Build(word, dockSize, km ? Math.Min(cfg.khmerDistractors, dockSize - word.tiles.Count) : cfg.minDistractors, rng, pool));
            for (int i = 0; i < word.tiles.Count; i++) state.slots.Add(-1);
            return new GameSession(word, state);
        }

        public string SlotTile(int slot) => State.slots[slot] >= 0 ? State.dock[State.slots[slot]] : null;
        public bool IsSlotHinted(int slot) => State.hinted.Contains(slot);
        public bool IsDockUsed(int dockIndex) => State.slots.Contains(dockIndex);
        public bool IsFull => State.slots.All(s => s >= 0);
        public int NextEmptySlot => State.slots.IndexOf(-1);

        /// <summary>Tap a dock tile: it fills the next empty slot.</summary>
        public bool Place(int dockIndex)
        {
            if (dockIndex < 0 || dockIndex >= State.dock.Count || IsDockUsed(dockIndex)) return false;
            int slot = NextEmptySlot;
            if (slot < 0) return false;
            State.slots[slot] = dockIndex;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Tap a filled slot: its tile goes back to the dock. Hint tiles stay.</summary>
        public bool ReturnSlot(int slot)
        {
            if (slot < 0 || slot >= SlotCount || State.slots[slot] < 0 || IsSlotHinted(slot)) return false;
            State.slots[slot] = -1;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Erase: return the last placed tile that isn't a hint (F-A5).</summary>
        public bool Erase()
        {
            if (State.slots.Count != SlotCount) return false;   // word already finished and cleared
            for (int s = SlotCount - 1; s >= 0; s--)
                if (State.slots[s] >= 0 && !IsSlotHinted(s)) return ReturnSlot(s);
            return false;
        }

        /// <summary>Return every non-hint tile to the dock.</summary>
        public void ClearAll()
        {
            for (int s = 0; s < SlotCount; s++) if (!IsSlotHinted(s)) State.slots[s] = -1;
            Changed?.Invoke();
        }

        /// <summary>Shuffle the dock order; slots keep their tiles (F-A6).</summary>
        public void Shuffle(Random rng)
        {
            var order = Enumerable.Range(0, State.dock.Count).ToList();
            DockGenerator.Shuffle(order, rng);
            var newDock = order.Select(i => State.dock[i]).ToList();
            var remap = new int[order.Count];
            for (int newIdx = 0; newIdx < order.Count; newIdx++) remap[order[newIdx]] = newIdx;
            for (int s = 0; s < SlotCount; s++) if (State.slots[s] >= 0) State.slots[s] = remap[State.slots[s]];
            State.dock.Clear(); State.dock.AddRange(newDock);
            Changed?.Invoke();
        }

        public CheckResult Check()
        {
            if (State.slots.Count != SlotCount || !IsFull) return CheckResult.Incomplete;
            for (int s = 0; s < SlotCount; s++)
                if (State.dock[State.slots[s]] != Word.tiles[s]) return CheckResult.Wrong;
            return CheckResult.Correct;
        }

        // ---------- Hint support (used by HintService in Phase 4) ----------

        /// <summary>Reveal one correct tile in the first empty or wrong slot. Returns the slot, or -1.</summary>
        public int RevealOne()
        {
            for (int s = 0; s < SlotCount; s++)
            {
                if (IsSlotHinted(s)) continue;
                var current = SlotTile(s);
                if (current == Word.tiles[s]) continue;
                if (State.slots[s] >= 0) State.slots[s] = -1;                 // free a wrong tile
                int dockIdx = FindFreeDockTile(Word.tiles[s]);
                if (dockIdx < 0)
                {
                    // the needed tile sits in a later wrong slot: free it
                    for (int o = 0; o < SlotCount; o++)
                        if (o != s && !IsSlotHinted(o) && SlotTile(o) == Word.tiles[s] && SlotTile(o) != Word.tiles[o]) { State.slots[o] = -1; break; }
                    dockIdx = FindFreeDockTile(Word.tiles[s]);
                }
                if (dockIdx < 0) return -1;
                State.slots[s] = dockIdx;
                State.hinted.Add(s);
                State.hintsUsed++;
                Changed?.Invoke();
                return s;
            }
            return -1;
        }

        int FindFreeDockTile(string tile)
        {
            for (int i = 0; i < State.dock.Count; i++)
                if (State.dock[i] == tile && !IsDockUsed(i)) return i;
            return -1;
        }
    }
}
