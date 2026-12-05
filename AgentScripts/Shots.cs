using System.Linq;
using Lumi.UI;
using UnityEngine;
using UnityEngine.UIElements;
public static class Shots
{
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    public static async System.Threading.Tasks.Task<string> Tiles(int n)
    {
        var tiles = Root.Query<Button>(className: "tile").ToList();
        for (int i = 0; i < n && i < tiles.Count; i++)
        {
            using (var e = NavigationSubmitEvent.GetPooled()) { e.target = tiles[i]; tiles[i].SendEvent(e); }
            await Awaitable.WaitForSecondsAsync(0.15f);
        }
        await Awaitable.WaitForSecondsAsync(0.5f);
        return "tapped " + n;
    }
    public static async System.Threading.Tasks.Task<string> Theme(string id)
    {
        ThemeService.Set(id);
        await Awaitable.WaitForSecondsAsync(1.0f);
        return ThemeService.Current;
    }
    // hold the first element with this class in :active (reflection: pseudoStates is internal)
    public static string Press(string cls, bool on)
    {
        var b = Root.Query<VisualElement>(className: cls).First();
        var pi = typeof(VisualElement).GetProperty("pseudoStates", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        int v = System.Convert.ToInt32(pi.GetValue(b));
        v = on ? (v | 1) : (v & ~1);
        pi.SetValue(b, System.Enum.ToObject(pi.PropertyType, v));
        return b.name + " " + pi.GetValue(b);
    }
}
