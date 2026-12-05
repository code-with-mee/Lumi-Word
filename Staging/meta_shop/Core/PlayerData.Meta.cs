using System;
using System.Collections.Generic;

namespace Lumi.Core
{
    /// <summary>Save fields for the Daily gift [12] (F-F1) and the Rewards shop [11] (F-B9).</summary>
    public sealed partial class PlayerData
    {
        public GiftState gift = new();
        public ShopState shop = new();
    }

    /// <summary>Daily gift ladder progress. Dates are local dates "yyyy-MM-dd".</summary>
    [Serializable]
    public sealed class GiftState
    {
        public string lastClaimDate = "";   // local date of the last claim, "" = never claimed
        public int ladderDay;               // gifts claimed in the current ladder run (0..7)
        public int totalClaims;             // lifetime claims (stats / achievements)
    }

    /// <summary>Rewards shop purchases (no real money anywhere, D4).</summary>
    [Serializable]
    public sealed class ShopState
    {
        public List<string> ownedScenes = new();   // background scene ids bought with sparks ("aurora", ...)
        public int hintsBought;                     // lifetime extra hints bought in the shop (stats)
    }
}
