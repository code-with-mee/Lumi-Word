using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Lumi.UI
{
    /// <summary>
    /// Smooth screen-to-screen transitions (SCREENS.md "Transitions & timing"): the current page fades and
    /// slides out (0.2 s) while the next scene loads in the background, then the new page fades and slides in
    /// (0.42 s, soft ease-out with a tiny overshoot, plus a 0.96→1 scale). Forward slides in from the right, back from the left. The background colour
    /// never changes, so there is no flash between scenes.
    /// </summary>
    public static class ScreenTransition
    {
        const int ExitMs = 200;
        const int EnterMs = 420;
        const float SlidePx = 70f;
        const float StartScale = 0.96f;

        /// <summary>Ease-out with a very small overshoot (about 1.5 %), so pages settle softly instead of stopping dead.</summary>
        static float OutSoftBack(float t)
        {
            const float c = 0.6f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }
        static bool _back;
        static bool _busy;

        /// <summary>Editor: forget a transition left half-way when Play Mode was stopped (domain reload is off).</summary>
        internal static void ResetStatics() { _back = false; _busy = false; }

        /// <summary>Call from a screen's OnEnable with the UXML root (".lumi-root").</summary>
        public static void PlayEnter(VisualElement lumiRoot)
        {
            _busy = false;
            lumiRoot.RemoveFromClassList("screen-exit");
            var page = lumiRoot.Q(className: "safe") ?? lumiRoot;
            if (ReducedMotion.On) return;                                        // Settings › Reduce motion: no slide
            float dir = _back ? -1f : 1f;
            page.style.opacity = 0f;
            page.style.translate = new Translate(SlidePx * dir, 0);
            page.style.scale = new Scale(new Vector2(StartScale, StartScale));
            // start on the first layout pass and one frame later, so the scene-load hitch doesn't eat the animation
            EventCallback<GeometryChangedEvent> onLayout = null;
            onLayout = _ =>
            {
                page.UnregisterCallback(onLayout);
                page.schedule.Execute(() =>
                    page.experimental.animation.Start(0f, 1f, EnterMs, (e, t) =>
                    {
                        e.style.opacity = Mathf.Clamp01(t * 1.6f);                 // fades in a bit ahead of the motion
                        e.style.translate = new Translate(SlidePx * dir * (1f - t), 0);
                        float s = Mathf.LerpUnclamped(StartScale, 1f, t);
                        e.style.scale = new Scale(new Vector2(s, s));
                    })
                    .Ease(OutSoftBack)
                    .OnCompleted(() =>
                    {
                        page.style.opacity = StyleKeyword.Null; page.style.translate = StyleKeyword.Null; page.style.scale = StyleKeyword.Null;
                    }));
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
