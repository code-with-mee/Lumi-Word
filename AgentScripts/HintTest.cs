using System.Linq;
using Lumi.Core;
using UnityEngine;
using UnityEngine.UIElements;

public static class HintTest
{
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    static async System.Threading.Tasks.Task Tap(string name)
    {
        var b = Root.Q<Button>(name);
        using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
        await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
    }
    static string S()
    {
        var r = Root; var d = Services.Get<SaveService>().Data;
        var slots = string.Join("", r.Q("slots").Children().Select(c => string.IsNullOrEmpty(((Button)c).text) ? "_" : ((Button)c).text));
        int removed = r.Q("dock").Children().Count(c => c.ClassListContains("removed"));
        return $"slots={slots} removed={removed} free={d.hints.freeLeft} extra={d.hints.extra} sparks={d.sparks} badge={r.Q<Label>("hints-badge").text} sheet={r.Q("hint-sheet").resolvedStyle.display} nohints={r.Q("nohints").resolvedStyle.display} solved={r.Q("solved").resolvedStyle.display}";
    }
    public static async System.Threading.Tasks.Task<string> OpenSheet() { await Tap("hints"); await Awaitable.WaitForSecondsAsync(0.5f); return S() + " freeText='" + Root.Q<Label>("hint-free").text + "'"; }
    public static async System.Threading.Tasks.Task<string> Use(string id) { await Tap("hints"); await Tap("hint-" + id); return S(); }
    public static async System.Threading.Tasks.Task<string> Buy() { await Tap("nohints-buy"); return S(); }
    public static async System.Threading.Tasks.Task<string> Next() { await Tap("next"); return S(); }
    public static string Fresh(int sparks)
    {
        var s = Services.Get<SaveService>(); s.ResetAll(); s.Data.sparks = sparks; s.Save();
        UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
        return "fresh";
    }
}
