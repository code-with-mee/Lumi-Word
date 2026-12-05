using System;
using System.Collections.Generic;
using Lumi.Core;

namespace Lumi.Gameplay
{
    public enum ShopItemKind { Hints, Scene }
    public enum ShopItemState { CanAfford, CantAfford, Owned }
    public enum PurchaseResult { Bought, CantAfford, AlreadyOwned, Unknown }

    /// <summary>One thing the Rewards shop sells for sparks (never for money, D4).</summary>
    public sealed class ShopItem
    {
        public readonly string Id;
        public readonly ShopItemKind Kind;
        public readonly string Title;
        public readonly string Subtitle;
        public readonly int Price;      // sparks
        public readonly int Hints;      // Kind == Hints: extra hints granted
        public readonly string SceneId; // Kind == Scene: background scene id (LiveBackground.Scene name, lower case)

        public ShopItem(string id, ShopItemKind kind, string title, string subtitle, int price, int hints = 0, string sceneId = null)
        { Id = id; Kind = kind; Title = title; Subtitle = subtitle; Price = price; Hints = hints; SceneId = sceneId; }

        /// <summary>A free scene is owned from the start and never shown with a price.</summary>
        public bool IsFree => Price <= 0;
    }

    /// <summary>
    /// Catalogue and prices of the Rewards shop (D6, F-B9). Hint prices follow buy-hint 30 with a bundle discount.
    /// Scene ids match LiveBackground.Scene names in lower case (twinkle, drift, aurora, comets, letters).
    /// </summary>
    public static class ShopCatalog
    {
        public const int SingleHintPrice = 30;

        public const string Twinkle = "twinkle";
        public const string Drift = "drift";
        public const string Aurora = "aurora";
        public const string Comets = "comets";
        public const string Letters = "letters";

        public static readonly ShopItem[] HintPacks =
        {
            new ShopItem("hints_1",  ShopItemKind.Hints, "1 extra hint",   "Use it any time",       30,  hints: 1),
            new ShopItem("hints_5",  ShopItemKind.Hints, "5 extra hints",  "Save 10%",             135,  hints: 5),
            new ShopItem("hints_10", ShopItemKind.Hints, "10 extra hints", "Best value · save 17%", 250, hints: 10),
        };

        public static readonly ShopItem[] Scenes =
        {
            new ShopItem("scene_twinkle", ShopItemKind.Scene, "Twinkle", "Soft stars that glow and fade",        0, sceneId: Twinkle),
            new ShopItem("scene_drift",   ShopItemKind.Scene, "Drift",   "Slow lights floating upward",          0, sceneId: Drift),
            new ShopItem("scene_aurora",  ShopItemKind.Scene, "Aurora",  "Ribbons of northern light",          150, sceneId: Aurora),
            new ShopItem("scene_comets",  ShopItemKind.Scene, "Comets",  "Shooting stars across the sky",      200, sceneId: Comets),
            new ShopItem("scene_letters", ShopItemKind.Scene, "Letters", "Letters drifting like snowflakes",   300, sceneId: Letters),
        };

        public static IEnumerable<ShopItem> All
        {
            get { foreach (var i in HintPacks) yield return i; foreach (var i in Scenes) yield return i; }
        }

        public static ShopItem Find(string id)
        {
            foreach (var i in All) if (i.Id == id) return i;
            return null;
        }

        public static ShopItem SceneItem(string sceneId)
        {
            foreach (var i in Scenes) if (i.SceneId == sceneId) return i;
            return null;
        }
    }

    /// <summary>
    /// Rewards shop [11] (F-B9): buy extra hints and background scenes with earned sparks. Purchases are instant;
    /// the caller saves (SaveService.Save) after <see cref="Buy"/>.
    /// </summary>
    public sealed class ShopService
    {
        readonly PlayerData _data;
        readonly Economy _economy;

        public ShopService(PlayerData data, Economy economy)
        {
            _data = data; _economy = economy;
            _data.shop ??= new ShopState();
            _data.shop.ownedScenes ??= new List<string>();
        }

        public int Balance => _economy.Balance;
        public int ExtraHints => _data.hints?.extra ?? 0;

        public bool IsOwned(ShopItem item) =>
            item != null && item.Kind == ShopItemKind.Scene && IsSceneUnlocked(_data, item.SceneId);

        /// <summary>Sparks still missing to afford the item (0 if affordable or owned).</summary>
        public int Shortfall(ShopItem item) =>
            item == null || IsOwned(item) ? 0 : Math.Max(0, item.Price - _economy.Balance);

        public ShopItemState State(ShopItem item)
        {
            if (IsOwned(item)) return ShopItemState.Owned;
            return _economy.CanAfford(item.Price) ? ShopItemState.CanAfford : ShopItemState.CantAfford;
        }

        public PurchaseResult Buy(ShopItem item)
        {
            if (item == null || ShopCatalog.Find(item.Id) == null) return PurchaseResult.Unknown;
            if (IsOwned(item)) return PurchaseResult.AlreadyOwned;
            if (!_economy.TrySpend(item.Price)) return PurchaseResult.CantAfford;

            if (item.Kind == ShopItemKind.Hints)
            {
                _data.hints ??= new HintState();
                _data.hints.extra += item.Hints;
                _data.shop.hintsBought += item.Hints;
            }
            else if (!_data.shop.ownedScenes.Contains(item.SceneId))
            {
                _data.shop.ownedScenes.Add(item.SceneId);
            }
            EventBus.Publish(new UiCueEvent("coin"));
            return PurchaseResult.Bought;
        }

        public PurchaseResult Buy(string itemId) => Buy(ShopCatalog.Find(itemId));

        /// <summary>
        /// True if the scene may appear in the live background rotation: free scenes always, priced scenes once
        /// bought. Unknown ids are unlocked so a scene added later is never hidden by mistake.
        /// </summary>
        public static bool IsSceneUnlocked(PlayerData data, string sceneId)
        {
            if (string.IsNullOrEmpty(sceneId)) return false;
            var item = ShopCatalog.SceneItem(sceneId);
            if (item == null || item.IsFree) return true;
            return data?.shop?.ownedScenes != null && data.shop.ownedScenes.Contains(sceneId);
        }
    }
}
