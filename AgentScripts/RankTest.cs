using Lumi.Core;
public static class RankTest
{
    public static string Setup(int solved, string scene)
    {
        var s = Services.Get<SaveService>(); s.ResetAll(); s.Data.language = "en"; s.Data.sparks = 100;
        s.Data.GetProgress("en").solved = solved; s.Save();
        Lumi.UI.GameLaunch.Next();
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        return $"solved={solved} scene={scene}";
    }
    public static string Data() { var d = Services.Get<SaveService>().Data; return $"sparks={d.sparks} extra={d.hints.extra} solved={d.GetProgress("en").solved}"; }
}
