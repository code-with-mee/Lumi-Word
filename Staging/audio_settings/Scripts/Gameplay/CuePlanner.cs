using System.Collections.Generic;

namespace Lumi.Gameplay
{
    public enum HapticKind { None, Light, Error, Success }

    /// <summary>
    /// Decides which sound cue plays for a game event and when (F-I2, F-I3). Pure logic, used by AudioService.
    /// - The same cue requested twice within <see cref="DedupeSeconds"/> plays once (GameScreen sends both
    ///   WrongAnswerEvent and UiCueEvent("wrong"), and both WordSolvedEvent and UiCueEvent("solved")).
    /// - On a solve the economy adds sparks and may finish a rank in the same frame, so "coin" and "rankup"
    ///   are delayed to play after the "solved" arpeggio instead of on top of it.
    /// </summary>
    public sealed class CuePlanner
    {
        public const float DedupeSeconds = 0.15f;
        public const float CoinDelay = 0.5f;
        public const float RankUpDelay = 0.85f;

        readonly Dictionary<string, float> _lastAt = new();
        int _lastSparks = int.MinValue;

        /// <summary>Seconds after the request that a cue should start.</summary>
        public static float DelayFor(string cue) => cue switch
        {
            "coin" => CoinDelay,
            "rankup" => RankUpDelay,
            _ => 0f,
        };

        /// <summary>
        /// True if the cue should be scheduled now (request time <paramref name="now"/> in seconds). Returns false for
        /// empty names and for duplicates whose play time falls within <see cref="DedupeSeconds"/> of the last one.
        /// </summary>
        public bool TryPlan(string cue, float now, out float playAt)
        {
            playAt = now + DelayFor(cue);
            if (string.IsNullOrEmpty(cue)) return false;
            if (_lastAt.TryGetValue(cue, out var last) && System.Math.Abs(playAt - last) < DedupeSeconds) return false;
            _lastAt[cue] = playAt;
            return true;
        }

        /// <summary>"coin" when the balance went up since the last observed value, else null. The first call only sets the baseline.</summary>
        public string OnSparks(int balance)
        {
            bool up = _lastSparks != int.MinValue && balance > _lastSparks;
            _lastSparks = balance;
            return up ? "coin" : null;
        }

        /// <summary>Sets the sparks baseline without producing a cue (e.g. at start-up, after a reset).</summary>
        public void SetSparksBaseline(int balance) => _lastSparks = balance;

        /// <summary>Cue for a used hint ("reveal", "clear", "solve").</summary>
        public static string ForHint(string kind) => kind == "clear" ? "erase" : "hint";

        /// <summary>Vibration that goes with a cue (only wrong / solved / place vibrate).</summary>
        public static HapticKind HapticFor(string cue) => cue switch
        {
            "wrong" => HapticKind.Error,
            "solved" => HapticKind.Success,
            "place" => HapticKind.Light,
            _ => HapticKind.None,
        };
    }
}
