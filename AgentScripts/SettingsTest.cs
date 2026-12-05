using Lumi.Core;
using UnityEngine;
using UnityEngine.UIElements;
public static class SettingsTest
{
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    static async System.Threading.Tasks.Task Click(string n)
    {
        var b = Root.Q<Button>(n); using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
        await Awaitable.WaitForSecondsAsync(0.8f);
    }
    static string S() => $"{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} lang={Services.Get<SaveService>().Data.language} progressLabel='{Root.Q<Label>("progress")?.text}'";
    public static string State() => S();
    public static async System.Threading.Tasks.Task<string> Go(string button) { await Click(button); return S(); }
}
