using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public readonly struct BattleEvent
    {
        internal BattleEvent(MatchState state, BattleEventKind kind, int ship, int value = 0,
            IReadOnlyList<int> path = null, int target = -1, bool hit = false, int chance = 0, int healthAfter = 0)
        {
            Kind = kind;
            Ship = ship;
            Value = value;
            Path = path ?? Array.Empty<int>();
            Target = target;
            Hit = hit;
            Chance = chance;
            HealthAfter = healthAfter;
            Turn = state.Turn;
            Version = state.Version;
        }

        public BattleEventKind Kind { get; }
        public int Ship { get; }
        public int Value { get; }
        public IReadOnlyList<int> Path { get; }
        public int Target { get; }
        public bool Hit { get; }
        public int Chance { get; }
        public int Damage => Kind == BattleEventKind.AttackResolved ? Value : 0;
        public int HealthAfter { get; }
        public int Turn { get; }
        public int Version { get; }
    }
}
