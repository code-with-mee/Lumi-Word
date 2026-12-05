using Lumi.Core;

namespace Lumi.Gameplay
{
    /// <summary>Rank-up reward (F-C4, D20): sparks plus extra hints. Granted once, at solve time, before any animation.</summary>
    public static class RewardRules
    {
        public const int RankUpExtraHints = 3;

        public static void GrantRankUp(PlayerData data, GameConfig cfg, Economy eco)
        {
            eco.Add(cfg.rankUpReward);
            data.hints.extra += RankUpExtraHints;
        }
    }
}
