using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Credits [17] (F-G3): Lumi, title, studio and roles (placeholders until the owner decides), word lists, font
    /// licences (SIL OFL 1.1), "Made with Unity", privacy policy, Back to playing. Back returns to Settings.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CreditsScreen : MonoBehaviour
    {
        VisualElement _root, _lumiRoot;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            AudioService.Ensure();
            _root = GetComponent<UIDocument>().rootVisualElement;
            _lumiRoot = _root.Need<VisualElement>("root");
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_lumiRoot);
            ThemeService.Apply(_lumiRoot);
            DisplayPrefs.Apply(_lumiRoot);
            AudioService.HookButtons(_root);
            LiveBackground.AttachTo(_lumiRoot);

            var owl = new LumiOwl { animate = !ReducedMotion.On };
            owl.AddToClassList("hp-owl");
            _root.Need<VisualElement>("cr-owl-slot").Add(owl);
            _root.Need<Label>("cr-version").text = Loc.F("Version {0}", Application.version);

            _root.Need<Button>("back").clicked += GoBack;
            _root.Need<Button>("cr-privacy").clicked += () => PrivacyPopup.Show(_lumiRoot);
            _root.Need<Button>("cr-play").clicked += BackToPlaying;
            _root.Need<Button>("cr-ofl").clicked += ShowLicence;

            Loc.Apply(_lumiRoot);
            if (!ReducedMotion.On) UiUtil.Stagger(_root.Need<VisualElement>("credits-stack"), "st-enter", 70, 120);
        }

        const string LicenceName = "licence-popup";

        /// <summary>Full SIL OFL 1.1 text (Resources/Licences/OFL.txt) in a scrolling popup.</summary>
        void ShowLicence()
        {
            if (_lumiRoot.Q(LicenceName) != null) return;
            var asset = Resources.Load<TextAsset>("Licences/OFL");
            var text = asset != null ? asset.text.Trim() :
                Loc.T("These fonts are licensed under the SIL Open Font License, Version 1.1. The full licence is available at openfontlicense.org.");
            var overlay = new VisualElement { name = LicenceName };
            overlay.AddToClassList("overlay");
            var card = new VisualElement();
            card.AddToClassList("overlay-card");
            card.AddToClassList("cr-licence-card");
            var title = new Label("Font licence");
            title.AddToClassList("display"); title.AddToClassList("confirm-title");
            var scroll = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("cr-licence-scroll");
            var body = new Label(text);
            body.AddToClassList("cr-licence-text");
            scroll.Add(body);
            var ok = new Button { text = "Close" };
            ok.AddToClassList("btn"); ok.AddToClassList("btn-primary");
            card.Add(title); card.Add(scroll); card.Add(ok);
            overlay.Add(card);
            Loc.Apply(overlay);
            _lumiRoot.Add(overlay);
            ok.clicked += () => CloseLicence(overlay);
            overlay.RegisterCallback<PointerDownEvent>(e => { if (e.target == overlay) CloseLicence(overlay); });
            overlay.Open();
        }

        static void CloseLicence(VisualElement overlay)
        {
            overlay.name = LicenceName + "-closing";
            overlay.Close();
            overlay.schedule.Execute(() => overlay.RemoveFromHierarchy()).StartingIn(260);
        }

        bool CloseLicenceIfOpen()
        {
            var open = _lumiRoot.Q(LicenceName);
            if (open == null) return false;
            CloseLicence(open);
            return true;
        }

        void GoBack() => ScreenTransition.Go(_lumiRoot, GameBootstrap.SettingsScene, back: true);

        /// <summary>Leaves Settings + Credits together: to the Game if Settings was opened from Pause, else Home.</summary>
        void BackToPlaying()
        {
            var to = SettingsScreen.ReturnScene;
            SettingsScreen.ReturnScene = GameBootstrap.MainScene;
            ScreenTransition.Go(_lumiRoot, to, back: true);
        }

        void Update() => BackButton.Poll(() => { if (!CloseLicenceIfOpen() && !PrivacyPopup.CloseIfOpen(_lumiRoot)) GoBack(); });
    }
}
