using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class BattleSnapshot
    {
        internal BattleSnapshot(MatchState state)
        {
            Config = state.Config;
            Version = state.Version;
            Turn = state.Turn;
            Team = state.Team;
            ActiveId = state.ActiveId;
            Points = state.Points;
            Moved = state.Moved;
            Fired = state.Fired;
            ShotOverride = state.ShotOverride;
            Committed = state.Committed;
            Pairs = state.Pairs;
            QuietPairs = state.QuietPairs;
            PairDamage = state.PairDamage;
            Result = state.Result;
            Ships = Array.AsReadOnly(Array.ConvertAll(state.Ships, ship => new ShipSnapshot(ship)));
            Fleets = Array.AsReadOnly(Array.ConvertAll(state.Fleets, fleet => new FleetSnapshot(fleet)));
            Moves = new MoveMap(this);
        }

        public BattleConfig Config { get; }
        public MoveMap Moves { get; }
        public int Version { get; }
        public int Turn { get; }
        public Team Team { get; }
        public int ActiveId { get; }
        public int Points { get; }
        public bool Moved { get; }
        public bool Fired { get; }
        public ShotOverride ShotOverride { get; }
        public bool Committed { get; }
        public int Pairs { get; }
        public int QuietPairs { get; }
        public bool PairDamage { get; }
        public MatchResult Result { get; }
        public bool Finished => Result != MatchResult.Ongoing;
        public IReadOnlyList<ShipSnapshot> Ships { get; }
        public IReadOnlyList<FleetSnapshot> Fleets { get; }
        public ShipSnapshot Active => Ships[ActiveId];
        public FleetSnapshot Fleet => Fleets[(int)Team];

        public int Occupant(int cell)
        {
            for (int i = 0; i < Ships.Count; i++)
            {
                if (Ships[i].IsAlive && Ships[i].Cell == cell)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
