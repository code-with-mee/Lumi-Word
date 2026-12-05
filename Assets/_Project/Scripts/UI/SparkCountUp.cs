using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Lumi.UI
{
    /// <summary>Coin animation for spark balances (F-B9, SCREENS.md "Sparks pill"): the number counts to the new value.</summary>
    public static class SparkCountUp
    {
        /// <summary>Tweens <paramref name="label"/> from <paramref name="from"/> to <paramref name="to"/> and pops <paramref name="pop"/>.</summary>
        public static void Animate(Label label, int from, int to, VisualElement pop = null, int ms = 650)
        {
            if (label == null) return;
            if (label.userData is ValueAnimation<float> running && running.isRunning) running.Stop();
            if (from == to || ms <= 0) { label.text = to.ToString("N0"); return; }

            var anim = label.experimental.animation.Start(from, to, ms, (e, v) => ((Label)e).text = Mathf.RoundToInt(v).ToString("N0"))
                .Ease(Easing.OutCubic)
                .OnCompleted(() => label.text = to.ToString("N0"));
            anim.autoRecycle = false;
            label.userData = anim;
            if (pop != null)
            {
                pop.AddToClassList("pop");
                pop.schedule.Execute(() => pop.RemoveFromClassList("pop")).StartingIn(160);
            }
        }

        /// <summary>Reads the balance currently shown on a label (digits only), or -1.</summary>
        public static int Shown(Label label)
        {
            if (label == null) return -1;
            int v = 0; bool any = false;
            foreach (char c in label.text) if (c >= '0' && c <= '9') { v = v * 10 + (c - '0'); any = true; }
            return any ? v : -1;
        }
    }
}
