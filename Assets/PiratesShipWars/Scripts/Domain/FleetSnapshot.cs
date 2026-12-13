using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class FleetSnapshot
    {
        internal FleetSnapshot(FleetState fleet)
        {
            Remaining = Array.AsReadOnly(fleet.Remaining.ToArray());
            LastActivated = fleet.LastActivated;
            SwapUsed = fleet.SwapUsed;
            Cycle = fleet.Cycle;
        }

        public IReadOnlyList<int> Remaining { get; }
        public int LastActivated { get; }
        public bool SwapUsed { get; }
        public int Cycle { get; }
    }
}
