using System;
using UnityEngine.InputSystem;

namespace Lumi.UI
{
    /// <summary>Android back button / Escape key (F-D6). Call Poll() from Update.</summary>
    public static class BackButton
    {
        public static bool Pressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        public static void Poll(Action onBack)
        {
            if (Pressed) onBack?.Invoke();
        }
    }
}
