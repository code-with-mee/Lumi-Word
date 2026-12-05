namespace Lumi.Gameplay
{
    /// <summary>Progression (F-C1): 8 ranks × wordsPerRank words, in pack order. Ranks are 1-based.</summary>
    public static class Ranks
    {
        public const int Count = 8;

        static readonly string[] Names =
        {
            "Stargazer", "Moonwatcher", "Comet Chaser", "Star Weaver",
            "Nebula Keeper", "Constellation Maker", "Galaxy Guide", "Lumi Legend",
        };

        public static string Name(int rank) => Names[System.Math.Clamp(rank, 1, Count) - 1];
        public static int RankOfIndex(int wordIndex, int wordsPerRank) => System.Math.Clamp(wordIndex / wordsPerRank + 1, 1, Count);
        public static int IndexInRank(int wordIndex, int wordsPerRank) => wordIndex % wordsPerRank;
        public static int FirstIndexOfRank(int rank, int wordsPerRank) => (rank - 1) * wordsPerRank;

        /// <summary>True when solving this word finishes its rank (last word of the rank, or of the pack).</summary>
        public static bool CompletesRank(int wordIndex, int wordsPerRank, int totalWords) =>
            (wordIndex + 1) % wordsPerRank == 0 || wordIndex + 1 == totalWords;
    }
}
