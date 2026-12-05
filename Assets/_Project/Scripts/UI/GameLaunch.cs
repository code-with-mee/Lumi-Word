namespace Lumi.UI
{
    /// <summary>What the Game scene should open: the next word, or a solved word to replay (F-C3, no rewards).</summary>
    public static class GameLaunch
    {
        public static int ReplayIndex = -1;
        public static void Next() => ReplayIndex = -1;
        public static void Replay(int index) => ReplayIndex = index;
    }
}
