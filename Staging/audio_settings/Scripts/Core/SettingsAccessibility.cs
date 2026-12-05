using System;

namespace Lumi.Core
{
    /// <summary>Settings fields added with the full Settings screen [13] (F-G1). Older saves load with the defaults below.</summary>
    public sealed partial class Settings
    {
        /// <summary>Reduced motion: USS transitions are zeroed (".reduce-motion") and code animations should be skipped.</summary>
        public bool reducedMotion;
    }
}
