using System;
using Lumi.Core;
using Lumi.Gameplay;

namespace Lumi.UI
{
    /// <summary>
    /// Bridges LiveBackground scenes and the Rewards shop: scene ids are the enum names in lower case.
    /// Hook for the live background rotation: <c>LiveBackground.SceneFilter = ShopScenes.IsUnlocked;</c>
    /// (see INTEGRATION.md for the LiveBackground change).
    /// </summary>
    public static class ShopScenes
    {
        public static string IdOf(LiveBackground.Scene s) => s.ToString().ToLowerInvariant();

        public static bool TryParse(string id, out LiveBackground.Scene scene) =>
            Enum.TryParse(id, true, out scene) && Enum.IsDefined(typeof(LiveBackground.Scene), scene);

        /// <summary>True if the scene may be picked for the background. Before boot every scene is allowed.</summary>
        public static bool IsUnlocked(LiveBackground.Scene s)
        {
            if (!Services.TryGet<SaveService>(out var save) || save.Data == null) return true;
            return ShopService.IsSceneUnlocked(save.Data, IdOf(s));
        }
    }
}
