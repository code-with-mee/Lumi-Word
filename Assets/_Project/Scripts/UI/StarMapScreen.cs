using System.Collections.Generic;
using System.Linq;
using Lumi.Core;
using Lumi.Data;
using Lumi.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>
    /// Star map [05] (F-C2, F-C3): a vertical constellation path of every word in the current language.
    /// The path climbs from the bottom (word 1) to the top: list row r shows word (total - 1 - r).
    /// Uses a virtualised ListView so only visible rows exist (node pooling for 480+ words).
    /// Solved stars replay without rewards; the current star plays; locked stars explain what to do.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class StarMapScreen : MonoBehaviour
    {
        const int RowHeight = 250;
        internal const float NodeCenterY = 110f;   // .map-node top 40 + half of 140 (Polish.uss)

        VisualElement _root;
        ListView _map;
        Label _toast;
        IVisualElementScheduledItem _toastJob;
        WordProgress _progress;
        GameConfig _cfg;
        int _solved, _total;

        void OnEnable()
        {
            GameBootstrap.EnsureBooted();
            _cfg = Services.Get<GameConfig>();
            var data = Services.Get<SaveService>().Data;
            _progress = new WordProgress(data, Services.Get<WordDatabase>());
            _solved = _progress.Progress.solved;
            _total = _progress.TotalWords;

            _root = GetComponent<UIDocument>().rootVisualElement;
            new SafeArea(_root.Need<VisualElement>("safe"));
            ScreenTransition.PlayEnter(_root.Need<VisualElement>("root"));
            DisplayPrefs.Apply(_root.Need<VisualElement>("root"));
            AudioService.HookButtons(GetComponent<UIDocument>().rootVisualElement);
            ThemeService.Apply(_root.Need<VisualElement>("root"));
            LiveBackground.AttachTo(_root.Need<VisualElement>("root"));
            _toast = _root.Need<Label>("toast");
            _toast.Show(false);
            _root.Need<Label>("sparks").text = data.sparks.ToString("N0");
            _root.Need<Button>("back").clicked += GoBack;
            _root.Need<Button>("map-play").clicked += () => Open(Mathf.Min(_solved, _total - 1));

            int current = Mathf.Min(_solved, Mathf.Max(0, _total - 1));
            int rank = Ranks.RankOfIndex(current, _cfg.wordsPerRank);
            int inRank = Ranks.IndexInRank(current, _cfg.wordsPerRank);
            int rankSize = Mathf.Min(_cfg.wordsPerRank, _total - Ranks.FirstIndexOfRank(rank, _cfg.wordsPerRank));
            bool finished = _progress.Finished;
            _root.Need<Label>("map-rank").text = finished ? Loc.T("All stars lit!") : Loc.Rank(rank);
            _root.Need<Label>("map-progress").text = finished ? Loc.F("{0} of {1} words", _total, _total) : Loc.F("Word {0} of {1} in this rank", inRank + 1, rankSize);
            _root.Need<VisualElement>("map-bar").style.width = Length.Percent(finished ? 100 : 100f * inRank / Mathf.Max(1, rankSize));
            var play = _root.Need<Button>("map-play");
            play.text = finished ? Loc.T("Done") : Loc.F("Play {0}", current + 1);
            play.SetEnabled(!finished);
            Loc.Apply(_root.Need<VisualElement>("root"));

            _map = _root.Need<ListView>("map");
            _map.fixedItemHeight = RowHeight;
            _map.virtualizationMethod = CollectionVirtualizationMethod.FixedHeight;
            _map.selectionType = SelectionType.None;
            _map.itemsSource = Enumerable.Range(0, _total).ToList();
            _map.makeItem = () => new MapRow(Open);
            _map.bindItem = (e, i) => ((MapRow)e).Bind(_total - 1 - i, _solved, _total, _cfg.wordsPerRank);
            // auto-scroll so the current star sits in view
            var scroll = _map.Q<ScrollView>();
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.mouseWheelScrollSize = RowHeight * 0.6f;
            _map.RegisterCallback<GeometryChangedEvent>(CenterOnCurrent);

            void CenterOnCurrent(GeometryChangedEvent e)
            {
                if (_map.layout.height <= 0) return;
                _map.UnregisterCallback<GeometryChangedEvent>(CenterOnCurrent);
                // current star sits in the lower part of the view, with the stars still to come above it
                float target = (_total - 1 - current) * RowHeight - _map.layout.height * 0.68f + RowHeight * 0.5f;
                _map.schedule.Execute(() => scroll.scrollOffset = new Vector2(0, Mathf.Max(0, target))).StartingIn(30);
            }
        }

        void Open(int index)
        {
            if (index > _solved) { ShowToast(Loc.F("Solve word {0} first", _solved + 1)); return; }
            if (index == _solved) { if (_progress.Finished) return; GameLaunch.Next(); }
            else GameLaunch.Replay(index);
            ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.GameScene);
        }

        void ShowToast(string text)
        {
            _toast.text = text;
            _toast.Open();
            _toastJob?.Pause();
            _toastJob = _toast.schedule.Execute(() => _toast.Close()).StartingIn(1400);
        }

        void GoBack() => ScreenTransition.Go(_root.Need<VisualElement>("root"), GameBootstrap.MainScene, back: true);

        void Update() => BackButton.Poll(GoBack);

        /// <summary>One star on the path, with the line down to the previous star and a rank banner under the first word of a rank.</summary>
        sealed class MapRow : VisualElement
        {
            readonly Button _node;
            readonly Label _banner;
            readonly System.Action<int> _onTap;
            int _index;
            float _x, _prevX;
            bool _hasPrev, _lineLit;
            Color _line = new(1f, 0.71f, 0.28f, 0.9f), _lineDim = new(0.66f, 0.69f, 0.84f, 0.25f);

            public MapRow(System.Action<int> onTap)
            {
                _onTap = onTap;
                AddToClassList("map-row");
                _banner = new Label { pickingMode = PickingMode.Ignore };
                _banner.AddToClassList("map-banner");
                _node = new Button(() => _onTap(_index));
                _node.AddToClassList("map-node");
                Add(_banner);
                Add(_node);
                generateVisualContent += Draw;
                RegisterCallback<GeometryChangedEvent>(_ => Place());
            }

            static float XFor(int i) => 0.5f + 0.28f * Mathf.Sin(i * 0.85f);

            public void Bind(int index, int solved, int total, int wordsPerRank)
            {
                _index = index;
                _x = XFor(index);
                _hasPrev = index > 0;                    // the line runs down to the previous word's star
                _prevX = XFor(index - 1);
                _lineLit = index <= solved;
                _node.text = (index + 1).ToString();
                _node.EnableInClassList("solved", index < solved);
                _node.EnableInClassList("current", index == solved);
                _node.EnableInClassList("locked", index > solved);
                bool first = Ranks.IndexInRank(index, wordsPerRank) == 0;
                int rank = Ranks.RankOfIndex(index, wordsPerRank);
                _banner.text = !first ? "" : Loc.F(index > solved ? "RANK {0} · {1} · LOCKED" : "RANK {0} · {1}", rank, Loc.Rank(rank).ToUpper());
                _banner.Show(first);
                Place();
                MarkDirtyRepaint();
            }

            void Place()
            {
                float w = contentRect.width;
                if (w <= 0) return;
                _node.style.left = w * _x - 70;
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                if (!_hasPrev) return;
                float w = contentRect.width, h = contentRect.height;
                var p = ctx.painter2D;
                p.lineWidth = 10;
                p.lineCap = LineCap.Round;
                p.strokeColor = _lineLit ? _line : _lineDim;
                float y0 = NodeCenterY, y1 = h + NodeCenterY;
                p.BeginPath();
                p.MoveTo(new Vector2(w * _x, y0));
                p.BezierCurveTo(new Vector2(w * _x, y0 + h * 0.45f), new Vector2(w * _prevX, y1 - h * 0.55f), new Vector2(w * _prevX, y1));
                p.Stroke();
            }
        }
    }
}
