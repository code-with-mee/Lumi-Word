using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    /// <summary>Pads a UI Toolkit element so its content stays inside Screen.safeArea (F-L4).</summary>
    public sealed class SafeArea
    {
        readonly VisualElement _target;
        Rect _last;

        public SafeArea(VisualElement target)
        {
            _target = target;
            _target.RegisterCallback<GeometryChangedEvent>(_ => Apply());
            _target.schedule.Execute(Apply).Every(500);
        }

        void Apply()
        {
            var panel = _target.panel;
            if (panel == null) return;
            var sa = Screen.safeArea;
            if (sa == _last) return;
            _last = sa;
            var tl = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(sa.xMin, Screen.height - sa.yMax));
            var br = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(Screen.width - sa.xMax, sa.yMin));
            _target.style.paddingTop = tl.y;
            _target.style.paddingLeft = tl.x;
            _target.style.paddingRight = br.x;
            _target.style.paddingBottom = br.y;
        }
    }
}
