using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumi.UI
{
    public static class UiUtil
    {
        public static T Need<T>(this VisualElement root, string name) where T : VisualElement =>
            root.Q<T>(name) ?? throw new InvalidOperationException($"UXML element '{name}' ({typeof(T).Name}) not found");

        public static void Show(this VisualElement e, bool show) => e.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Small horizontal shake for wrong answers (0.35 s).</summary>
        public static void Shake(VisualElement e)
        {
            float[] xs = { -18, 16, -12, 10, -6, 4, 0 };
            int i = 0;
            e.schedule.Execute(() => { e.style.translate = new Translate(xs[Math.Min(i, xs.Length - 1)], 0); i++; })
                .Every(50).Until(() => i >= xs.Length);
        }

        /// <summary>Pop a small scale bounce on an element.</summary>
        public static void Pop(VisualElement e)
        {
            e.style.scale = new Scale(new Vector3(1.12f, 1.12f, 1));
            e.schedule.Execute(() => e.style.scale = new Scale(Vector3.one)).StartingIn(90);
        }
    }
}
