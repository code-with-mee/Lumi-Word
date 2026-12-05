using System;
using System.Collections.Generic;

namespace Lumi.Core
{
    /// <summary>Type-keyed publish/subscribe for decoupled game events.</summary>
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> Handlers = new();

        public static void Subscribe<T>(Action<T> handler)
        {
            Handlers.TryGetValue(typeof(T), out var d);
            Handlers[typeof(T)] = Delegate.Combine(d, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (!Handlers.TryGetValue(typeof(T), out var d)) return;
            d = Delegate.Remove(d, handler);
            if (d == null) Handlers.Remove(typeof(T)); else Handlers[typeof(T)] = d;
        }

        public static void Publish<T>(T evt)
        {
            if (Handlers.TryGetValue(typeof(T), out var d)) ((Action<T>)d)?.Invoke(evt);
        }

        public static void Clear() => Handlers.Clear();
    }

    public readonly struct WordSolvedEvent
    {
        public readonly string WordId; public readonly int HintsUsed;
        public WordSolvedEvent(string wordId, int hintsUsed) { WordId = wordId; HintsUsed = hintsUsed; }
    }

    public readonly struct SparksChangedEvent
    {
        public readonly int Balance;
        public SparksChangedEvent(int balance) { Balance = balance; }
    }
}
