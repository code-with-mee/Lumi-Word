using System;
using Lumi.Core;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Pause popup [15] over the Game screen: Resume, Settings, Main menu, Quit to star map, and Music / Sound quick toggles
    /// (PlayerData.settings.music / sfx, saved instantly). Expects the "pause" overlay from PauseOverlay.uxml.fragment
    /// inside <paramref name="root"/>. Back while open = Resume (SCREENS.md #15).
    /// </summary>
    public sealed class PauseController
    {
        readonly VisualElement _overlay;
        readonly Label _note, _musicLabel, _soundLabel;
        readonly Button _music, _sound;
        readonly LumiIcon _musicIcon, _soundIcon;
        readonly Action _onQuit, _onSettings, _onHome;

        /// <summary>Raised after Close() (Resume button, Back, or code).</summary>
        public event Action Resumed;
        /// <summary>Raised after a quick toggle changed (so an audio system can react).</summary>
        public event Action<Lumi.Core.Settings> SettingsChanged;

        public PauseController(VisualElement root, Action onQuit, Action onSettings, Action onHome = null)
        {
            _onQuit = onQuit;
            _onHome = onHome;
            _onSettings = onSettings;
            _overlay = root.Need<VisualElement>("pause-overlay");
            _note = root.Need<Label>("pause-note");
            _music = root.Need<Button>("pause-music");
            _sound = root.Need<Button>("pause-sound");
            _musicLabel = root.Need<Label>("pause-music-label");
            _soundLabel = root.Need<Label>("pause-sound-label");

            LumiIcon.Into(root.Need<VisualElement>("pause-settings-icon"), LumiIcon.Shape.Gear);
            LumiIcon.Into(root.Need<VisualElement>("pause-home-icon"), LumiIcon.Shape.Home);
            _musicIcon = LumiIcon.Into(root.Need<VisualElement>("pause-music-icon"), LumiIcon.Shape.Music);
            _soundIcon = LumiIcon.Into(root.Need<VisualElement>("pause-sound-icon"), LumiIcon.Shape.Sound);

            root.Need<Button>("pause-resume").clicked += Close;
            root.Need<Button>("pause-settings").clicked += () => _onSettings?.Invoke();
            root.Need<Button>("pause-quit").clicked += () => _onQuit?.Invoke();
            root.Need<Button>("pause-home").clicked += () => _onHome?.Invoke();
            _music.clicked += () => { Data.settings.music = !Data.settings.music; Changed(_music); };
            _sound.clicked += () => { Data.settings.sfx = !Data.settings.sfx; Changed(_sound); };
            // tap on the dim area outside the card = Resume
            _overlay.RegisterCallback<PointerDownEvent>(e => { if (e.target == _overlay) Close(); });

            _overlay.Show(false);
        }

        static SaveService Save => Services.Get<SaveService>();
        static PlayerData Data => Save.Data;

        public bool IsOpen => _overlay.IsOpen();

        /// <param name="wordNumber">Shown in the saved-progress note ("Your letters on word 47 are saved."); 0 = generic.</param>
        public void Open(int wordNumber = 0)
        {
            if (IsOpen) return;
            _note.text = wordNumber > 0
                ? Loc.F("Your letters on word {0} are saved. Hints you used stay used.", wordNumber)
                : Loc.T("Your letters are saved. Hints you used stay used.");
            RenderToggles();
            _overlay.Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            _overlay.Close(150);
            Resumed?.Invoke();
        }

        void Changed(VisualElement button)
        {
            Save.Save();
            RenderToggles();
            UiUtil.Pop(button);
            SettingsChanged?.Invoke(Data.settings);
        }

        void RenderToggles()
        {
            bool m = Data.settings.music, s = Data.settings.sfx;
            _music.EnableInClassList("hp-off", !m);
            _sound.EnableInClassList("hp-off", !s);
            _musicIcon.shape = m ? LumiIcon.Shape.Music : LumiIcon.Shape.MusicOff;
            _soundIcon.shape = s ? LumiIcon.Shape.Sound : LumiIcon.Shape.SoundOff;
            _musicLabel.text = Loc.T(m ? "Music on" : "Music off");
            _soundLabel.text = Loc.T(s ? "Sound on" : "Sound off");
        }
    }
}
