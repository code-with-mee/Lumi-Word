using System;
using Lumi.Core;
using Lumi.Gameplay;
using NUnit.Framework;

namespace Lumi.Tests
{
    public class ShopServiceTests
    {
        PlayerData _data; Economy _eco; ShopService _shop;

        [SetUp] public void SetUp()
        {
            _data = new PlayerData(); _eco = new Economy(_data);
            _shop = new ShopService(_data, _eco);
        }

        static ShopItem Item(string id) => ShopCatalog.Find(id);

        [Test] public void TwinkleAndDrift_AreFreeAndOwned_OthersLocked()
        {
            Assert.IsTrue(ShopService.IsSceneUnlocked(_data, ShopCatalog.Twinkle));
            Assert.IsTrue(ShopService.IsSceneUnlocked(_data, ShopCatalog.Drift));
            Assert.IsFalse(ShopService.IsSceneUnlocked(_data, ShopCatalog.Aurora));
            Assert.IsFalse(ShopService.IsSceneUnlocked(_data, ShopCatalog.Comets));
            Assert.IsFalse(ShopService.IsSceneUnlocked(_data, ShopCatalog.Letters));
            Assert.AreEqual(ShopItemState.Owned, _shop.State(Item("scene_twinkle")));
        }

        [Test] public void UnknownScene_IsNeverHidden() => Assert.IsTrue(ShopService.IsSceneUnlocked(_data, "future_scene"));

        [Test] public void BuyHints_SpendsSparks_AddsExtraHints()
        {
            _data.sparks = 300;
            Assert.AreEqual(PurchaseResult.Bought, _shop.Buy("hints_5"));
            Assert.AreEqual(165, _data.sparks);
            Assert.AreEqual(5, _data.hints.extra);
            Assert.AreEqual(PurchaseResult.Bought, _shop.Buy("hints_1"));
            Assert.AreEqual(6, _data.hints.extra);
            Assert.AreEqual(6, _data.shop.hintsBought);
        }

        [Test] public void BundlesAreCheaperPerHint()
        {
            var h = ShopCatalog.HintPacks;
            for (int i = 1; i < h.Length; i++)
                Assert.Less(h[i].Price / (float)h[i].Hints, h[i - 1].Price / (float)h[i - 1].Hints);
            Assert.AreEqual(ShopCatalog.SingleHintPrice, h[0].Price);
        }

        [Test] public void CantAfford_ShowsShortfall_AndNothingChanges()
        {
            _data.sparks = 100;
            var aurora = Item("scene_aurora");
            Assert.AreEqual(ShopItemState.CantAfford, _shop.State(aurora));
            Assert.AreEqual(50, _shop.Shortfall(aurora));
            Assert.AreEqual(PurchaseResult.CantAfford, _shop.Buy(aurora));
            Assert.AreEqual(100, _data.sparks);
            Assert.IsFalse(ShopService.IsSceneUnlocked(_data, ShopCatalog.Aurora));
        }

        [Test] public void BuyScene_UnlocksOnce()
        {
            _data.sparks = 500;
            var comets = Item("scene_comets");
            Assert.AreEqual(ShopItemState.CanAfford, _shop.State(comets));
            Assert.AreEqual(PurchaseResult.Bought, _shop.Buy(comets));
            Assert.AreEqual(300, _data.sparks);
            Assert.IsTrue(ShopService.IsSceneUnlocked(_data, ShopCatalog.Comets));
            Assert.AreEqual(ShopItemState.Owned, _shop.State(comets));
            Assert.AreEqual(0, _shop.Shortfall(comets));
            Assert.AreEqual(PurchaseResult.AlreadyOwned, _shop.Buy(comets));
            Assert.AreEqual(300, _data.sparks);
            Assert.AreEqual(1, _data.shop.ownedScenes.Count);
        }

        [Test] public void FreeScene_CannotBeBought() =>
            Assert.AreEqual(PurchaseResult.AlreadyOwned, _shop.Buy("scene_drift"));

        [Test] public void UnknownItem_IsRejected()
        {
            _data.sparks = 1000;
            Assert.AreEqual(PurchaseResult.Unknown, _shop.Buy("nope"));
            Assert.AreEqual(PurchaseResult.Unknown, _shop.Buy(new ShopItem("fake", ShopItemKind.Hints, "x", "y", 1, hints: 99)));
            Assert.AreEqual(1000, _data.sparks);
        }

        [Test] public void ScenePrices_InRange_AndTwoFree()
        {
            int free = 0;
            foreach (var s in ShopCatalog.Scenes)
            {
                if (s.IsFree) { free++; continue; }
                Assert.That(s.Price, Is.InRange(150, 300));
            }
            Assert.AreEqual(2, free);
        }

        [Test] public void NullShopState_FromOldSave_IsRepaired()
        {
            var data = new PlayerData { shop = null, sparks = 200 };
            var shop = new ShopService(data, new Economy(data));
            Assert.AreEqual(PurchaseResult.Bought, shop.Buy("scene_aurora"));
            Assert.IsTrue(ShopService.IsSceneUnlocked(data, ShopCatalog.Aurora));
        }

        [Test] public void Buy_PublishesCoinCue()
        {
            _data.sparks = 30;
            string cue = null;
            Action<UiCueEvent> h = e => cue = e.Cue;
            EventBus.Subscribe(h);
            try { _shop.Buy("hints_1"); }
            finally { EventBus.Unsubscribe(h); }
            Assert.AreEqual("coin", cue);
        }
    }
}
