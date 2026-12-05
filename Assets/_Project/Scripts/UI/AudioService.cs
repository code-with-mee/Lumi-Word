using System.Collections.Generic;
using System.Threading.Tasks;
using Lumi.Core;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Music and sound effects (F-I1, F-I2) plus haptic cues (F-I3). One persistent GameObject created by
    /// <see cref="Ensure"/> (called from GameBootstrap.EnsureBooted). All sounds are original and synthesised at
    /// start-up by <see cref="SoundSynth"/> (no audio assets). SFX play on a pool of 4 AudioSources; the ambient
    /// loop is generated once on a worker thread, then loops with a cross-fade on start/stop.
    /// Listens to UiCueEvent, WordSolvedEvent, WrongAnswerEvent, RankUpEvent, SparksChangedEvent (increase = coin)
    /// and HintUsedEvent. PlayerData.settings.music / .sfx / .vibration are honoured live: <see cref="Refresh"/>
    /// applies them at once, and the service also re-reads them 4× per second, so toggles made anywhere
    /// (Settings, Pause quick toggles, Reset progress) take effect without extra wiring.
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        const int PoolSize = 4;
        const float SfxVolume = 0.85f;
        const float MusicVolume = 0.32f;
        const float MusicFadeSeconds = 1.4f;
        const float SettingsPollSeconds = 0.25f;
        const string HookedClass = "audio-hooked";

        /// <summary>Buttons with this USS class are skipped by <see cref="HookButtons"/> (they play their own cue, e.g. erase / shuffle / tiles).</summary>
        public const string NoTapClass = "no-tap";

        static AudioService _instance;

        readonly Dictionary<string, AudioClip> _clips = new();
        readonly AudioSource[] _pool = new AudioSource[PoolSize];
        readonly List<(float at, string cue)> _pending = new();
        readonly CuePlanner _planner = new();
        AudioSource _music;
        AudioListener _listener;
        Task<float[]> _musicJob;
        int _next;
        float _musicTarget, _pollTimer;
        bool _musicOn, _sfxOn;

        /// <summary>Creates the persistent audio object once; later calls return the same instance.</summary>
        public static AudioService Ensure()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("[Lumi Audio]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AudioService>();
            return _instance;
        }

        public static AudioService Instance => _instance;

        /// <summary>Re-read music / sfx settings now (call after changing PlayerData.settings).</summary>
        public static void Refresh() { if (_instance != null) _instance.ApplySettings(); }

        /// <summary>Play a cue by name ("tap", "place", ...). Honours the sfx setting; also fires the matching haptic.</summary>
        public static void Play(string cue) { if (_instance != null) _instance.Request(cue); }

        /// <summary>
        /// Plays "tap" for every Button click under <paramref name="root"/> (one TrickleDown ClickEvent callback on the
        /// root; safe to call more than once). Call once per screen in OnEnable with the UIDocument root.
        /// Add the class "no-tap" (<see cref="NoTapClass"/>) to buttons that publish their own cue.
        /// </summary>
        public static void HookButtons(VisualElement root)
        {
            if (root == null || root.ClassListContains(HookedClass)) return;
            root.AddToClassList(HookedClass);
            root.RegisterCallback<ClickEvent>(e =>
            {
                for (var el = e.target as VisualElement; el != null; el = el.parent)
                {
                    if (el is Button b) { if (b.enabledInHierarchy && !SkipsTap(b)) Play("tap"); return; }
                    if (el == root) return;
                }
            }, TrickleDown.TrickleDown);
        }

        /// <summary>Game tiles and slots play "place" / "erase" from GameScreen instead of "tap".</summary>
        static bool SkipsTap(Button b) => b.ClassListContains(NoTapClass) || b.ClassListContains("tile") || b.ClassListContains("slot");

        static Settings CurrentSettings =>
            Services.TryGet<SaveService>(out var save) && save.Data != null ? save.Data.settings : null;

        // ---------- lifecycle ----------

        void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;

            foreach (var name in SoundSynth.CueNames)
            {
                var data = SoundSynth.Cue(name);
                var clip = AudioClip.Create("lumi-" + name, data.Length, 1, SoundSynth.SampleRate, false);
                clip.SetData(data, 0);
                _clips[name] = clip;
            }
            for (int i = 0; i < PoolSize; i++) _pool[i] = NewSource(false);
            _music = NewSource(true);
            _music.volume = 0f;
            _musicJob = Task.Run(() => SoundSynth.MusicLoop());

            EnsureListener();
            SceneManager.sceneLoaded += OnSceneLoaded;
            EventBus.Subscribe<UiCueEvent>(OnCue);
            EventBus.Subscribe<WordSolvedEvent>(OnSolved);
            EventBus.Subscribe<WrongAnswerEvent>(OnWrong);
            EventBus.Subscribe<RankUpEvent>(OnRankUp);
            EventBus.Subscribe<SparksChangedEvent>(OnSparks);
            EventBus.Subscribe<HintUsedEvent>(OnHint);

            if (Services.TryGet<SaveService>(out var save) && save.Data != null) _planner.SetSparksBaseline(save.Data.sparks);
            ApplySettings();
        }

        void OnDestroy()
        {
            if (_instance != this) return;
            _instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EventBus.Unsubscribe<UiCueEvent>(OnCue);
            EventBus.Unsubscribe<WordSolvedEvent>(OnSolved);
            EventBus.Unsubscribe<WrongAnswerEvent>(OnWrong);
            EventBus.Unsubscribe<RankUpEvent>(OnRankUp);
            EventBus.Unsubscribe<SparksChangedEvent>(OnSparks);
            EventBus.Unsubscribe<HintUsedEvent>(OnHint);
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            return s;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;

            // music clip ready (generated on a worker thread)
            if (_musicJob != null && _musicJob.IsCompleted)
            {
                if (_musicJob.Status == TaskStatus.RanToCompletion)
                {
                    var data = _musicJob.Result;
                    var clip = AudioClip.Create("lumi-music", data.Length, 1, SoundSynth.SampleRate, false);
                    clip.SetData(data, 0);
                    _music.clip = clip;
                    if (_musicOn) _music.Play();
                }
                else Debug.LogWarning("[Lumi] Music generation failed: " + _musicJob.Exception?.GetBaseException().Message);
                _musicJob = null;
            }

            // live settings (cheap: two bools)
            _pollTimer -= dt;
            if (_pollTimer <= 0f) { _pollTimer = SettingsPollSeconds; ApplySettings(); }

            // music cross-fade
            if (_music.clip != null && !Mathf.Approximately(_music.volume, _musicTarget))
            {
                _music.volume = Mathf.MoveTowards(_music.volume, _musicTarget, MusicVolume / MusicFadeSeconds * dt);
                if (_music.volume <= 0f && _musicTarget <= 0f) _music.Pause();
            }

            // delayed cues
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                if (_pending[i].at > now) continue;
                var cue = _pending[i].cue;
                _pending.RemoveAt(i);
                PlayNow(cue);
            }
        }

        void ApplySettings()
        {
            var s = CurrentSettings;
            bool music = s == null || s.music, sfx = s == null || s.sfx;
            if (sfx != _sfxOn)
            {
                _sfxOn = sfx;
                if (!sfx) { foreach (var src in _pool) src.Stop(); _pending.Clear(); }
            }
            if (music != _musicOn || (music && _music.clip != null && !_music.isPlaying))
            {
                _musicOn = music;
                _musicTarget = music ? MusicVolume : 0f;
                if (music && _music.clip != null && !_music.isPlaying)
                {
                    if (_music.time > 0f) _music.UnPause(); else _music.Play();
                }
            }
        }

        // ---------- events ----------

        void OnCue(UiCueEvent e) => Request(e.Cue);
        void OnSolved(WordSolvedEvent e) => Request("solved");
        void OnWrong(WrongAnswerEvent e) => Request("wrong");
        void OnRankUp(RankUpEvent e) => Request("rankup");
        void OnHint(HintUsedEvent e) => Request(CuePlanner.ForHint(e.Kind));
        void OnSparks(SparksChangedEvent e) { var cue = _planner.OnSparks(e.Balance); if (cue != null) Request(cue); }

        void Request(string cue)
        {
            float now = Time.unscaledTime;
            if (!_planner.TryPlan(cue, now, out var at)) return;
            if (at <= now) PlayNow(cue);
            else if (_sfxOn) _pending.Add((at, cue));
        }

        void PlayNow(string cue)
        {
            switch (CuePlanner.HapticFor(cue))
            {
                case HapticKind.Light: Haptics.Light(); break;
                case HapticKind.Error: Haptics.Error(); break;
                case HapticKind.Success: Haptics.Success(); break;
            }
            if (!_sfxOn || !_clips.TryGetValue(cue, out var clip)) return;
            var src = _pool[_next];
            _next = (_next + 1) % PoolSize;
            src.clip = clip;
            src.volume = SfxVolume;
            src.pitch = cue == "tap" || cue == "place" ? Random.Range(0.97f, 1.03f) : 1f;   // tiny variation for repeated taps
            src.Play();
        }

        // ---------- listener ----------

        void OnSceneLoaded(Scene s, LoadSceneMode m) => EnsureListener();

        /// <summary>UI Toolkit scenes have no camera, so the service owns the AudioListener unless a scene brings its own.</summary>
        void EnsureListener()
        {
            if (_listener == null) _listener = gameObject.AddComponent<AudioListener>();
            bool other = false;
            foreach (var l in FindObjectsByType<AudioListener>())
                if (l != _listener && l.isActiveAndEnabled) { other = true; break; }
            _listener.enabled = !other;
        }
    }
}
