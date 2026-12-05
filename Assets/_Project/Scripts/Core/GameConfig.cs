using UnityEngine;

namespace Lumi.Core
{
    /// <summary>All tunable numbers in one asset (Docs/TECH_SPEC.md §6).</summary>
    [CreateAssetMenu(menuName = "Lumi/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Board")]
        [Tooltip("Total tiles in the dock for letter languages (EN/FR/ES).")]
        public int letterDockSize = 12;
        [Tooltip("Minimum distractor tiles even for long words.")]
        public int minDistractors = 2;
        [Tooltip("Extra cluster tiles added to Khmer answers.")]
        public int khmerDistractors = 4;
        [Tooltip("Maximum tiles in a Khmer dock.")]
        public int khmerDockMax = 10;

        [Header("Hints (D5)")]
        public int freeHintsPerDay = 5;
        public int revealCostSparks = 30;
        public int clearWrongCostSparks = 45;
        public int solveCostSparks = 100;
        [Tooltip("Free hints a Solve uses (F-B5)")] public int solveFreeHintCost = 2;
        [Tooltip("Price of one extra hint in the Out of hints popup [10]")] public int buyHintCostSparks = 30;

        [Header("Editor demo")]
        [Tooltip("When playing in the Unity Editor, hints are free and never run out. Builds always use the daily limit.")]
        public bool unlimitedHintsInEditor = true;

        [Header("Rewards")]
        public int solveReward = 25;
        public int maxStreakMultiplier = 3;
        public int rankUpReward = 300;
        public int wordsPerRank = 60;

        public static GameConfig LoadDefault()
        {
            var cfg = Resources.Load<GameConfig>("GameConfig");
            return cfg != null ? cfg : CreateInstance<GameConfig>();
        }
    }
}
