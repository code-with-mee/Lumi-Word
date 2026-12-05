using System;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>Reusable confirm dialog (F-G5): title, message, two buttons. Built in code so every screen can use it.</summary>
    public static class ConfirmDialog
    {
        public static VisualElement Show(VisualElement lumiRoot, string title, string message, string yes, string no, Action onYes, Action onNo = null, bool danger = false)
        {
            var overlay = new VisualElement { name = "confirm" };
            overlay.AddToClassList("overlay");
            overlay.EnableInClassList(Loc.KhmerFontClass, Loc.IsKhmer);
            var card = new VisualElement();
            card.AddToClassList("overlay-card");
            var t = new Label(Loc.T(title)); t.AddToClassList("display"); t.AddToClassList("confirm-title");
            var m = new Label(Loc.T(message)); m.AddToClassList("solved-fact");
            var yesBtn = new Button { text = Loc.T(yes) }; yesBtn.AddToClassList("btn"); yesBtn.AddToClassList("btn-primary");
            if (danger) yesBtn.AddToClassList("btn-danger");
            var noBtn = new Button { text = Loc.T(no) }; noBtn.AddToClassList("btn"); noBtn.AddToClassList("btn-plain");
            card.Add(t); card.Add(m); card.Add(yesBtn); card.Add(noBtn);
            overlay.Add(card);
            lumiRoot.Add(overlay);

            void Close(Action then)
            {
                overlay.Close();
                overlay.schedule.Execute(() => overlay.RemoveFromHierarchy()).StartingIn(260);
                then?.Invoke();
            }
            yesBtn.clicked += () => Close(onYes);
            noBtn.clicked += () => Close(onNo);
            overlay.RegisterCallback<PointerDownEvent>(e => { if (e.target == overlay) Close(onNo); });
            overlay.Open();
            return overlay;
        }

        /// <summary>True while a confirm dialog is open under this root (used by Android back handling).</summary>
        public static bool CloseIfOpen(VisualElement lumiRoot)
        {
            var open = lumiRoot.Q("confirm");
            if (open == null) return false;
            open.Close();
            open.schedule.Execute(() => open.RemoveFromHierarchy()).StartingIn(260);
            return true;
        }
    }
}
