using System.Collections.Generic;
using Lumi.Core;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Rewards shop [11] (F-B9, D6), scene "Shop": spend earned sparks on extra hints (1 / 5 / 10) and live
    /// background scenes. Every row shows can afford / can't afford ("Earn N more") / owned. Purchases are instant,
    /// saved at once, and the balance counts to its new value. Nothing here involves real money (D4).
    /// Back returns to the screen that opened the shop.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class ShopScreen : MonoBehaviour
    {
        public const string SceneName = "Shop";

        /// <summary>Scene that Back returns to (set by <see cref="Open"/>).</summary>
        static string s_ReturnScene = GameBootstrap.MainScene;

        /// <summary>Opens the shop with a screen transition; Back comes back to <paramref name="returnTo"/>.</summary>
        public static void Open(VisualElement lumiRoot, string returnTo = GameBootstrap.MainScene)
        {
            s_ReturnScene = string.IsNullOrEmpty(returnTo) ? GameBootstrap.MainScene : returnTo;
            ScreenTransition.Go(lumiRoot, SceneName);
        }

        sealed class Row
        {
            public ShopItem Item;
            public VisualElement Root, Swatch;
            public Button Price;
            public Label PriceLabel, Sub;
        }

        VisualElement _root, _lumiRoot, _pill;
        Label _sparks, _toast, _hintHelp;
        LiveBackground _bg;
        IVisualElementScheduledItem _toastJob;
        ShopService _shop;
        readonly List<Row> _rows = new();

        static SaveService Save => Services.Get<SaveService>();
        static PlayerData Data => Save.Data;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _shop = new ShopService(Data, new Economy(Data));

            _root = GetComponent<UIDocument>().rootVisualElement;
            _lumiRoot = _root.Need<VisualElement>("root");
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_lumiRoot);
            DisplayPrefs.Apply(_lumiRoot);
            AudioService.HookButtons(GetComponent<UIDocument>().rootVisualElement);
            ThemeService.Apply(_lumiRoot);
            _bg = LiveBackground.AttachTo(_lumiRoot);

            _pill = _root.Need<VisualElement>("sparks-pill");
            _sparks = _root.Need<Label>("sparks");
            _toast = _root.Need<Label>("toast");
            _hintHelp = _root.Need<Label>("hint-help");
            _toast.Show(false);
            _root.Need<Button>("back").clicked += GoBack;
            var scroll = _root.Need<ScrollView>("shop-scroll");
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;

            _rows.Clear();
            var hintList = _root.Need<VisualElement>("hint-list");
            var sceneList = _root.Need<VisualElement>("scene-list");
            hintList.Clear();
            sceneList.Clear();
            foreach (var item in ShopCatalog.HintPacks) hintList.Add(BuildRow(item));
            foreach (var item in ShopCatalog.Scenes) sceneList.Add(BuildRow(item));

            _sparks.text = Data.sparks.ToString("N0");
            RefreshAll();
            Loc.Apply(_lumiRoot);

            UiUtil.Stagger(hintList, "sh-enter", 60, 140);
            UiUtil.Stagger(sceneList, "sh-enter", 60, 140 + 60 * ShopCatalog.HintPacks.Length);
        }

        void OnDisable() => _toastJob?.Pause();

        void GoBack() => ScreenTransition.Go(_lumiRoot, s_ReturnScene, back: true);

        void Update() => BackButton.Poll(GoBack);

        // ---------------------------------------------------------------- rows

        VisualElement BuildRow(ShopItem item)
        {
            var row = new Row { Item = item };
            row.Root = new VisualElement { name = item.Id };
            row.Root.AddToClassList("sh-row");

            if (item.Kind == ShopItemKind.Hints) row.Root.Add(BuildHintIcon(item.Hints));
            else { row.Swatch = BuildSwatch(item.SceneId); row.Root.Add(row.Swatch); }

            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("sh-row-text");
            var title = new Label(Loc.T(item.Title)) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("sh-row-title");
            row.Sub = new Label(Loc.T(item.Subtitle)) { pickingMode = PickingMode.Ignore };
            row.Sub.AddToClassList("sh-row-sub");
            text.Add(title);
            text.Add(row.Sub);
            row.Root.Add(text);

            row.Price = new Button { name = item.Id + "-buy" };
            row.Price.AddToClassList("sh-price");
            var coin = new VisualElement { pickingMode = PickingMode.Ignore };
            coin.AddToClassList("sh-price-coin");
            row.PriceLabel = new Label(item.Price.ToString("N0")) { pickingMode = PickingMode.Ignore };
            row.PriceLabel.AddToClassList("sh-price-label");
            row.Price.Add(coin);
            row.Price.Add(row.PriceLabel);
            row.Price.clicked += () => OnBuy(row);
            row.Root.Add(row.Price);

            // tapping a scene row previews it (owned) on the shop's own live background
            if (item.Kind == ShopItemKind.Scene)
                row.Root.RegisterCallback<ClickEvent>(e => { if (e.target != row.Price && !row.Price.Contains(e.target as VisualElement)) Preview(row); });

            _rows.Add(row);
            return row.Root;
        }

        void RefreshAll()
        {
            int extra = _shop.ExtraHints;
            _hintHelp.text = extra > 0
                ? (extra == 1 ? Loc.T("You have 1 extra hint. It is used after your free daily hints and never expires.") : Loc.F("You have {0} extra hints. They are used after your free daily hints and never expire.", extra))
                : Loc.T("Used after your free daily hints. They never expire.");
            foreach (var r in _rows) RefreshRow(r);
        }

        void RefreshRow(Row r)
        {
            var state = _shop.State(r.Item);
            r.Price.EnableInClassList("sh-cant", state == ShopItemState.CantAfford);
            r.Price.EnableInClassList("sh-owned", state == ShopItemState.Owned);
            r.Sub.RemoveFromClassList("sh-short");
            switch (state)
            {
                case ShopItemState.Owned:
                    r.PriceLabel.text = Loc.T(r.Item.IsFree ? "Free" : "Owned");
                    r.Sub.text = Loc.F("{0} · tap to preview", Loc.T(r.Item.Subtitle));
                    break;
                case ShopItemState.CantAfford:
                    r.PriceLabel.text = r.Item.Price.ToString("N0");
                    r.Sub.text = Loc.F("Earn {0:N0} more", _shop.Shortfall(r.Item));
                    r.Sub.AddToClassList("sh-short");
                    break;
                default:
                    r.PriceLabel.text = r.Item.Price.ToString("N0");
                    r.Sub.text = Loc.T(r.Item.Subtitle);
                    break;
            }
            if (r.Swatch != null)
            {
                r.Swatch.Q("lock")?.Show(state != ShopItemState.Owned);
                bool current = _bg != null && ShopScenes.TryParse(r.Item.SceneId, out var sc) && _bg.CurrentScene == sc;
                r.Swatch.EnableInClassList("sh-current", current);
            }
        }

        // ---------------------------------------------------------------- actions

        void OnBuy(Row r)
        {
            var state = _shop.State(r.Item);
            if (state == ShopItemState.Owned) { Preview(r); return; }
            if (state == ShopItemState.CantAfford)
            {
                EventBus.Publish(new UiCueEvent("wrong"));
                UiUtil.Shake(r.Price);
                ShowToast(Loc.F("Earn {0:N0} more sparks by solving words", _shop.Shortfall(r.Item)));
                return;
            }

            int before = Data.sparks;
            var result = _shop.Buy(r.Item);
            if (result != PurchaseResult.Bought) { RefreshAll(); return; }
            Save.Save();

            SparkCountUp.Animate(_sparks, before, Data.sparks, _pill);
            UiUtil.Pop(r.Price);
            if (r.Item.Kind == ShopItemKind.Hints)
                ShowToast(r.Item.Hints == 1 ? Loc.T("1 extra hint added") : Loc.F("{0} extra hints added", r.Item.Hints));
            else
            {
                ShowToast(Loc.F("{0} unlocked!", Loc.T(r.Item.Title)));
                Preview(r);
            }
            RefreshAll();
        }

        void Preview(Row r)
        {
            if (_bg == null || r.Item.Kind != ShopItemKind.Scene) return;
            if (!_shop.IsOwned(r.Item))
            {
                ShowToast(Loc.F("Unlock {0} for {1:N0} sparks", Loc.T(r.Item.Title), r.Item.Price));
                return;
            }
            if (!ShopScenes.TryParse(r.Item.SceneId, out var scene)) return;
            if (!_bg.IsLive) { ShowToast(Loc.T("Live background is off in Settings")); return; }
            EventBus.Publish(new UiCueEvent("tap"));
            _bg.ShowScene(scene);
            foreach (var row in _rows) if (row.Swatch != null) RefreshRow(row);
        }

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1600);
        }

        // ---------------------------------------------------------------- drawn art (no image assets)

        static VisualElement BuildHintIcon(int count)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("sh-hint-icon");
            var letter = new Label("A") { pickingMode = PickingMode.Ignore };
            letter.AddToClassList("display");
            letter.AddToClassList("sh-hint-letter");
            icon.Add(letter);
            var badge = new Label("×" + count) { pickingMode = PickingMode.Ignore };
            badge.AddToClassList("sh-hint-count");
            icon.Add(badge);
            return icon;
        }

        /// <summary>A tiny motif per scene, coloured by theme variables (Meta.uss sh-* classes).</summary>
        static VisualElement BuildSwatch(string sceneId)
        {
            var sw = new VisualElement { pickingMode = PickingMode.Ignore };
            sw.AddToClassList("sh-swatch");

            void Dot(float x, float y, float size, string tint = null)
            {
                var d = new VisualElement { pickingMode = PickingMode.Ignore };
                d.AddToClassList("sh-dot");
                if (tint != null) d.AddToClassList(tint);
                d.style.left = Length.Percent(x); d.style.top = Length.Percent(y);
                d.style.width = size; d.style.height = size;
                sw.Add(d);
            }
            void Band(float x, float y, float w, string tint = null)
            {
                var b = new VisualElement { pickingMode = PickingMode.Ignore };
                b.AddToClassList("sh-band");
                if (tint != null) b.AddToClassList(tint);
                b.style.left = Length.Percent(x); b.style.top = Length.Percent(y); b.style.width = Length.Percent(w);
                sw.Add(b);
            }
            void Streak(float x, float y, float w)
            {
                var s = new VisualElement { pickingMode = PickingMode.Ignore };
                s.AddToClassList("sh-streak");
                s.style.left = Length.Percent(x); s.style.top = Length.Percent(y); s.style.width = Length.Percent(w);
                sw.Add(s);
            }
            void Glyph(string t, float x, float y, float size)
            {
                var g = new Label(t) { pickingMode = PickingMode.Ignore };
                g.AddToClassList("display");
                g.AddToClassList("sh-glyph");
                g.style.left = Length.Percent(x); g.style.top = Length.Percent(y); g.style.fontSize = size;
                sw.Add(g);
            }

            switch (sceneId)
            {
                case ShopCatalog.Twinkle:
                    Dot(18, 22, 9); Dot(62, 14, 12); Dot(40, 52, 8); Dot(78, 60, 10, "sh-a"); Dot(22, 72, 7); Dot(56, 80, 6);
                    break;
                case ShopCatalog.Drift:
                    Dot(14, 52, 26, "sh-b"); Dot(52, 24, 20, "sh-a"); Dot(70, 66, 30, "sh-b"); Dot(36, 78, 14);
                    break;
                case ShopCatalog.Aurora:
                    Band(-10, 30, 120); Band(-6, 58, 110, "sh-a"); Dot(20, 12, 7); Dot(80, 80, 7);
                    break;
                case ShopCatalog.Comets:
                    Streak(8, 26, 46); Dot(52, 44, 12, "sh-a"); Streak(36, 56, 34); Dot(66, 70, 9, "sh-a"); Dot(80, 16, 6);
                    break;
                case ShopCatalog.Letters:
                    Glyph("A", 14, 10, 46); Glyph("w", 52, 34, 38); Glyph("k", 26, 54, 34); Glyph("E", 70, 2, 30);
                    break;
                default:
                    Dot(45, 45, 12);
                    break;
            }

            var lockMark = new VisualElement { name = "lock", pickingMode = PickingMode.Ignore };
            lockMark.AddToClassList("sh-lock");
            sw.Add(lockMark);
            return sw;
        }
    }
}
