using System.Linq;
using Lumi.Core;
using Lumi.Data;
using UnityEngine;
using UnityEngine.UIElements;
public static class ReplayTest
{
    public static string Start(int idx) { Lumi.UI.GameLaunch.Replay(idx); UnityEngine.SceneManagement.SceneManager.LoadScene("Game"); return "replay " + idx; }
    public static async System.Threading.Tasks.Task<string> Solve()
    {
        var r = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        var clue = r.Q<Label>("clue").text;
        var word = Services.Get<WordDatabase>().GetPack("en").words.First(w => w.clue == clue);
        foreach (var t in word.tiles)
        {
            var b = r.Q("dock").Children().Cast<Button>().First(x => x.text == t && x.enabledSelf);
            using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
            await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
        }
        await Awaitable.WaitForSecondsAsync(0.8f);
        var d = Services.Get<SaveService>().Data;
        return $"wordNo='{r.Q<Label>("word-no").text}' answer={word.answer} reward='{r.Q<Label>("solved-reward").text}' next='{r.Q<Button>("next").text}' sparks={d.sparks} solved={d.GetProgress("en").solved}";
    }
}
