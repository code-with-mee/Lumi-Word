using System.IO;
using System.Linq;
using System.Reflection;
using Lumi.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
public static class AllShots
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
    static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static string Backup() { File.Copy(SavePath, SavePath + ".shots-backup", true); return "backed up"; }
    public static string Restore()
    {
        File.Copy(SavePath + ".shots-backup", SavePath, true); File.Delete(SavePath + ".shots-backup");
        Lumi.Core.Services.Get<Lumi.Core.SaveService>().Load(); return "restored";
    }

    public static async System.Threading.Tasks.Task<string> Load(string scene, float wait)
    {
        SceneManager.LoadScene(scene);
        await Awaitable.WaitForSecondsAsync(wait);
        return SceneManager.GetActiveScene().name;
    }

    static MonoBehaviour Screen(string type) =>
        Object.FindObjectsByType<MonoBehaviour>().First(m => m.GetType().Name == type);

    public static async System.Threading.Tasks.Task<string> Call(string type, string method, float wait)
    {
        var s = Screen(type);
        s.GetType().GetMethod(method, F).Invoke(s, null);
        await Awaitable.WaitForSecondsAsync(wait);
        return type + "." + method;
    }

    public static string SetInt(string type, string field, int v)
    {
        var s = Screen(type); s.GetType().GetField(field, F).SetValue(s, v); return field + "=" + v;
    }

    public static async System.Threading.Tasks.Task<string> Close(string name, float wait)
    {
        Root.Q(name).Close(); await Awaitable.WaitForSecondsAsync(wait); return "closed " + name;
    }

    public static async System.Threading.Tasks.Task<string> Scroll(float frac, float wait)
    {
        var sv = Root.Query<ScrollView>().ToList().OrderByDescending(v => v.contentContainer.layout.height).First();
        float max = Mathf.Max(0, sv.contentContainer.layout.height - sv.contentViewport.layout.height);
        sv.scrollOffset = new Vector2(0, max * frac);
        await Awaitable.WaitForSecondsAsync(wait);
        return "scrolled " + sv.scrollOffset.y;
    }
}
