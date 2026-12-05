using Lumi.Core;
public static class Fresh
{
    public static string Reset(string lang)
    {
        var s = Services.Get<SaveService>(); s.ResetAll(); s.Data.language = lang; s.Save();
        UnityEngine.SceneManagement.SceneManager.LoadScene("Game");
        return "fresh save, language=" + lang;
    }
}
