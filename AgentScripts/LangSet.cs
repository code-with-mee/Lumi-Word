using Lumi.Core;
public static class LangSet
{
    public static string Go(string lang, string scene)
    {
        var s = Services.Get<SaveService>(); s.Data.language = lang; s.Data.flags.tutorialDone = true; s.Save();
        Lumi.UI.GameLaunch.Next();
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
        return lang + " " + scene;
    }
}
