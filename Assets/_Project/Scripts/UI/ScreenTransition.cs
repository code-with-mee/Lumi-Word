using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Lumi.UI
{
    /// <summary>
    /// Smooth screen-to-screen transitions (SCREENS.md "Transitions & timing"): the current page fades and
    /// slides out (0.2 s) while the next scene loads in the background, then the new page fades and slides in
    /// (0.3 s, ease-out cubic). Forward slides in from the right, back from the left. The background colour
    /// never changes, so there is no flash between scenes.
    /// </summary>
    public static class ScreenTransition
    {
        const int ExitMs = 200;
        static bool _back;
        static bool _busy;

        /// <summary>Call from a screen's OnEnable with the UXML root (".lumi-root").</summary>
        public static void PlayEnter(VisualElement lumiRoot)
        {
            _busy = false;
            lumiRoot.RemoveFromClassList("screen-exit");
            var page = lumiRoot.Q(className: "safe") ?? lumiRoot;
            float dir = _back ? -1f : 1f;
            page.style.opacity = 0f;
            page.style.translate = new Translate(90f * dir, 0);
            // start on the first layout pass and one frame later, so the scene-load hitch doesn't eat the animation
            EventCallback<GeometryChangedEvent> onLayout = null;
            onLayout = _ =>
            {
                page.UnregisterCallback(onLayout);
                page.schedule.Execute(() =>
                    page.experimental.animation.Start(0f, 1f, 320, (e, t) =>
                    {
                        e.style.opacity = t;
                        e.style.translate = new Translate(90f * dir * (1f - t), 0);
                    })
                    .Ease(Easing.OutCubic)
                    .OnCompleted(() => { page.style.opacity = StyleKeyword.Null; page.style.translate = StyleKeyword.Null; }));
            };
            page.RegisterCallback(onLayout);
        }

        public static void Go(VisualElement lumiRoot, string scene, bool back = false)
        {
            if (_busy) return;
            _busy = true;
            _back = back;
            lumiRoot.EnableInClassList("to-right", back);
            lumiRoot.AddToClassList("screen-exit");
            lumiRoot.pickingMode = PickingMode.Ignore;
            var op = SceneManager.LoadSceneAsync(scene);
            if (op == null) { _busy = false; return; }
            op.allowSceneActivation = false;
            lumiRoot.schedule.Execute(() => op.allowSceneActivation = true).StartingIn(ExitMs);
        }
    }
}
