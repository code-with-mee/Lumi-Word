using Lumi.Core;

namespace Lumi.Gameplay
{
    /// <summary>Sparks: earned only, never negative, no real money anywhere (F-B1, D4).</summary>
    public sealed class Economy
    {
        readonly PlayerData _data;
        public Economy(PlayerData data) => _data = data;

        public int Balance => _data.sparks;

        public void Add(int amount)
        {
            if (amount <= 0) return;
            _data.sparks += amount;
            EventBus.Publish(new SparksChangedEvent(_data.sparks));
        }

        public bool CanAfford(int cost) => cost >= 0 && _data.sparks >= cost;

        public bool TrySpend(int cost)
        {
            if (!CanAfford(cost)) return false;
            _data.sparks -= cost;
            EventBus.Publish(new SparksChangedEvent(_data.sparks));
            return true;
        }
    }
}
