using Lumi.Core;
public static class Lang
{
    public static string Set(string lang)
    {
        var s = Services.Get<SaveService>(); s.Data.language = lang; s.Save();
        UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
        return "language=" + lang;
    }
}
