using Lumi.Core;
using UnityEngine;

namespace Lumi.UI
{
    /// <summary>
    /// Haptic cues (F-I3): Light (tile placed), Error (wrong answer), Success (word solved).
    /// Android device builds only; a no-op in the Editor and on other platforms. Honours PlayerData.settings.vibration.
    /// Uses the Android Vibrator service for short, distinct pulses and falls back to Handheld.Vibrate
    /// (the reference to Handheld.Vibrate also makes Unity add the VIBRATE permission to the manifest).
    /// AudioService calls these for the matching cues, so screens normally don't need to.
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled =>
            !Services.TryGet<SaveService>(out var save) || save.Data == null || save.Data.settings.vibration;

        public static void Light() => Pulse(new long[] { 0, 12 }, allowFallback: false);
        public static void Error() => Pulse(new long[] { 0, 40, 60, 40 }, allowFallback: true);
        public static void Success() => Pulse(new long[] { 0, 25, 70, 35 }, allowFallback: true);

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static bool _looked;

        static AndroidJavaObject Vibrator
        {
            get
            {
                if (_looked) return _vibrator;
                _looked = true;
                try
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                catch (System.Exception e) { Debug.LogWarning("[Lumi] Vibrator unavailable: " + e.Message); _vibrator = null; }
                return _vibrator;
            }
        }

        static void Pulse(long[] pattern, bool allowFallback)
        {
            if (!Enabled) return;
            try
            {
                var v = Vibrator;
                if (v != null) { v.Call("vibrate", pattern, -1); return; }
            }
            catch (System.Exception) { /* fall through */ }
            if (allowFallback) Handheld.Vibrate();
        }
#else
        static void Pulse(long[] pattern, bool allowFallback) { }
#endif
    }
}
