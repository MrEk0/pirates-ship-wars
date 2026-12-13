using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class CommandResult
    {
        private CommandResult(BattleSnapshot snapshot, RejectReason reason, IReadOnlyList<BattleEvent> events)
        {
            Snapshot = snapshot;
            Reason = reason;
            Events = events;
        }

        public BattleSnapshot Snapshot { get; }
        public RejectReason Reason { get; }
        public bool Accepted => Reason == RejectReason.None;
        public IReadOnlyList<BattleEvent> Events { get; }

        public static CommandResult Rejected(BattleSnapshot snapshot, RejectReason reason)
        {
            return new CommandResult(snapshot, reason, Array.Empty<BattleEvent>());
        }

        internal static CommandResult Applied(BattleSnapshot snapshot, List<BattleEvent> events)
        {
            return new CommandResult(snapshot, RejectReason.None, events.AsReadOnly());
        }
    }
}
