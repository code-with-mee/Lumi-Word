using UnityEngine;
using UnityEngine.UIElements;
public static class Scroll
{
    public static string To(float y)
    {
        var sv = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<ScrollView>();
        if (sv == null) return "no scrollview";
        sv.scrollOffset = new Vector2(0, y);
        return "scrolled";
    }
    public static string Music()
    {
        foreach (var a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.clip != null) return $"{a.clip.name} playing={a.isPlaying} loop={a.loop} vol={a.volume:0.00}";
        return "no clip on any source";
    }
}
