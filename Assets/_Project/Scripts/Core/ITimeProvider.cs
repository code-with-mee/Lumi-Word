using System;

namespace Lumi.Core
{
    /// <summary>Clock abstraction so time-based rules (daily hints, gifts) can be tested.</summary>
    public interface ITimeProvider
    {
        DateTime UtcNow { get; }
        DateTime LocalNow { get; }
    }

    public sealed class SystemTimeProvider : ITimeProvider
    {
        public DateTime UtcNow => DateTime.UtcNow;
        public DateTime LocalNow => DateTime.Now;
    }
}
