using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Privacy policy popup (F-G4), used by Settings and Credits. Built in code like ConfirmDialog, shown with the
    /// shared ".overlay" animation (UiUtil.Open / Close). The text matches the offline game (D4, D10).
    /// </summary>
    public static class PrivacyPopup
    {
        public const string Title = "Privacy";

        public static readonly string[] Points =
        {
            "Lumi Words does not collect any personal data.",
            "The game works fully offline and never connects to the internet.",
            "There are no ads, no purchases, no accounts and no tracking.",
            "Your progress and settings are saved only on this device. Android may include them in your own device backup.",
            "Reset progress in Settings erases everything the game has saved.",
        };

        const string Name = "privacy-popup";

        public static VisualElement Show(VisualElement lumiRoot)
        {
            var existing = lumiRoot.Q(Name);
            if (existing != null) return existing;

            var overlay = new VisualElement { name = Name };
            overlay.AddToClassList("overlay");
            var card = new VisualElement();
            card.AddToClassList("overlay-card");
            var t = new Label(Title); t.AddToClassList("display"); t.AddToClassList("confirm-title");
            card.Add(t);
            foreach (var p in Points)
            {
                var l = new Label(p);
                l.AddToClassList("solved-fact");
                l.AddToClassList("st-privacy-line");
                card.Add(l);
            }
            var ok = new Button { text = "Got it" };
            ok.AddToClassList("btn"); ok.AddToClassList("btn-primary");
            card.Add(ok);
            overlay.Add(card);
            Loc.Apply(overlay);
            lumiRoot.Add(overlay);

            ok.clicked += () => Close(overlay);
            overlay.RegisterCallback<PointerDownEvent>(e => { if (e.target == overlay) Close(overlay); });
            overlay.Open();
            return overlay;
        }

        /// <summary>Closes the popup if it is open under this root (Android back). Returns true if it was open.</summary>
        public static bool CloseIfOpen(VisualElement lumiRoot)
        {
            var open = lumiRoot.Q(Name);
            if (open == null) return false;
            Close(open);
            return true;
        }

        static void Close(VisualElement overlay)
        {
            overlay.name = Name + "-closing";
            overlay.Close();
            overlay.schedule.Execute(() => overlay.RemoveFromHierarchy()).StartingIn(260);
        }
    }
}
