using Lumi.Core;
using UnityEngine;
using UnityEngine.UIElements;
public static class Ui
{
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    public static async System.Threading.Tasks.Task<string> Click(string name, float wait)
    {
        var b = Root.Q<Button>(name);
        if (b == null) return "no button " + name + " in " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
        await Awaitable.WaitForSecondsAsync(wait);
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " theme=" + Services.Get<SaveService>().Data.theme;
    }
    public static string FreshSave()
    {
        var s = Services.Get<SaveService>(); s.ResetAll(); s.Save(); return "fresh";
    }
}
