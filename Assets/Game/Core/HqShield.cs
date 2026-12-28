using System;
using System.Collections.Generic;

namespace MonkeyHammer.Core
{
    /// <summary>The HQ can't be hurt until every generator linked to it is smashed.</summary>
    public sealed class HqShield
    {
        readonly int generators;
        readonly HashSet<int> smashed = new HashSet<int>();

        public HqShield(int generators) => this.generators = Math.Max(0, generators);

        public int GeneratorsLeft => generators - smashed.Count;
        public bool IsUp => GeneratorsLeft > 0;

        /// <summary>Returns true if this brought the shield down.</summary>
        public bool Smash(int generator)
        {
            bool wasUp = IsUp;
            if (generator < 0 || generator >= generators) throw new ArgumentOutOfRangeException(nameof(generator));
            smashed.Add(generator);
            return wasUp && !IsUp;
        }
    }
}
