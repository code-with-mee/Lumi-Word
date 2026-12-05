using System.Linq;
using Lumi.Core;
using Lumi.Data;
using UnityEngine;
using UnityEngine.UIElements;

// Drives the live Game scene like a player: taps the right tiles via Button clicks.
public static class PlayTest
{
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    static void Click(Button b) { using var e = NavigationSubmitEvent.GetPooled(); e.target = b; b.SendEvent(e); }

    public static string State()
    {
        var r = Root;
        var slots = string.Join("", r.Q("slots").Children().Select(c => string.IsNullOrEmpty(((Button)c).text) ? "_" : ((Button)c).text));
        var dock = string.Join(" ", r.Q("dock").Children().Select(c => ((Button)c).text + (c.enabledSelf ? "" : "*")));
        var save = Services.Get<SaveService>().Data;
        return $"clue='{r.Q<Label>("clue").text}' slots={slots} dock=[{dock}] solvedOverlay={r.Q("solved").resolvedStyle.display} sparks={save.sparks} streak={save.streak} solved={save.GetProgress(save.language).solved}";
    }

    static async System.Threading.Tasks.Task Tap(Button b) { Click(b); await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync(); }
    static Button Free(string t) => Root.Q("dock").Children().Cast<Button>().First(b => b.text == t && b.enabledSelf);

    public static async System.Threading.Tasks.Task<string> SolveCurrent(bool wrongFirst)
    {
        var r = Root;
        var save = Services.Get<SaveService>().Data;
        var word = Services.Get<WordDatabase>().GetPack(save.language).words[save.GetProgress(save.language).solved];
        for (int i = 0; i < word.tiles.Count; i++) await Tap(r.Q<Button>("erase"));
        var log = "start: " + State() + "\n";
        int hinted = save.GetProgress(save.language).current.hinted.Count;
        if (wrongFirst && hinted == 0)
        {
            foreach (var t in word.tiles.AsEnumerable().Reverse()) await Tap(Free(t));
            log += "wrong: " + State() + " toast='" + r.Q<Label>("toast").text + "' visible=" + r.Q("toast").resolvedStyle.display + "\n";
            for (int i = 0; i < word.tiles.Count; i++) await Tap(r.Q<Button>("erase"));
        }
        var slots = r.Q("slots").Children().Cast<Button>().ToList();
        for (int i = 0; i < word.tiles.Count; i++) if (string.IsNullOrEmpty(slots[i].text)) await Tap(Free(word.tiles[i]));
        await Awaitable.NextFrameAsync();
        return log + "right: " + State() + " reward='" + r.Q<Label>("solved-reward").text + "'";
    }

    public static async System.Threading.Tasks.Task<string> Next() { await Tap(Root.Q<Button>("next")); return State(); }
    public static string Hint() { Click(Root.Q<Button>("hints")); return State(); }
}
public static class PlayAll
{
    public static async System.Threading.Tasks.Task<string> Run(int maxWords)
    {
        var lines = new System.Collections.Generic.List<string>();
        int fails = 0;
        for (int n = 0; n < maxWords; n++)
        {
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            if (root.Q("done").resolvedStyle.display == DisplayStyle.Flex) { lines.Add($"DONE screen after {n} words"); break; }
            var r = await PlayTest.SolveCurrent(n % 7 == 3);
            bool ok = r.Contains("solvedOverlay=Flex");
            if (!ok) { fails++; lines.Add("FAIL: " + r); }
            await PlayTest.Next();
        }
        return $"fails={fails}\n" + string.Join("\n", lines) + "\n" + PlayTest.State();
    }
}
