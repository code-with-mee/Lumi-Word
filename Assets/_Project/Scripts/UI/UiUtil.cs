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

        /// <summary>Animated show: display on, then add "open" next frames so USS transitions run.</summary>
        public static void Open(this VisualElement e)
        {
            e.style.display = DisplayStyle.Flex;
            e.RemoveFromClassList("open");
            e.schedule.Execute(() => { if (e.style.display == DisplayStyle.Flex) e.AddToClassList("open"); }).StartingIn(20);
        }

        /// <summary>Animated hide: remove "open", hide after the transition.</summary>
        public static void Close(this VisualElement e, int ms = 200)
        {
            if (!e.ClassListContains("open")) { e.style.display = DisplayStyle.None; return; }
            e.RemoveFromClassList("open");
            e.schedule.Execute(() => { if (!e.ClassListContains("open")) e.style.display = DisplayStyle.None; }).StartingIn(ms);
        }

        public static bool IsOpen(this VisualElement e) => e.ClassListContains("open");

        /// <summary>Adds a class to each child one after another (staggered entrance).</summary>
        public static void Stagger(VisualElement parent, string startClass, int stepMs, int delayMs = 0)
        {
            int i = 0;
            foreach (var c in parent.Children())
            {
                c.AddToClassList(startClass);
                var child = c;
                c.schedule.Execute(() => child.RemoveFromClassList(startClass)).StartingIn(delayMs + 30 + stepMs * i++);
            }
        }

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
            e.AddToClassList("pop");
            e.schedule.Execute(() => e.RemoveFromClassList("pop")).StartingIn(110);
        }
    }
}
