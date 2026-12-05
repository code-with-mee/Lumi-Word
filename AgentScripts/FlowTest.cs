using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
public static class FlowTest
{
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    static void Click(string n) { var b = Root.Q<Button>(n); using var e = NavigationSubmitEvent.GetPooled(); e.target = b; b.SendEvent(e); }
    public static string Scene() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " safeOpacity=" + Root.Q("safe").resolvedStyle.opacity.ToString("0.00");
    public static async System.Threading.Tasks.Task<string> PressAndSample(string button)
    {
        Click(button);
        var log = "";
        for (int i = 0; i < 12; i++) { await Awaitable.WaitForSecondsAsync(0.06f); log += Scene() + " | "; }
        return log;
    }
}
