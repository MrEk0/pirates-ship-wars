using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    internal sealed class ShipState
    {
        internal ShipState(int id, ShipStats stats)
        {
            Id = id;
            Cell = Board.StartCell(id);
            Stats = stats;
            Health = stats.MaxHealth;
        }

        internal int Id { get; }
        internal ShipStats Stats { get; }
        internal int Cell { get; set; }
        internal int Health { get; set; }
        internal int ArmorUntil { get; set; }
        internal List<int> EndCells { get; private set; } = new List<int>(2);

        internal ShipState Copy()
        {
            ShipState copy = (ShipState)MemberwiseClone();
            copy.EndCells = new List<int>(EndCells);
            return copy;
        }
    }

    internal sealed class FleetState
    {
        internal List<int> Remaining { get; private set; } = new List<int>(Board.FleetSize);
        internal int LastActivated { get; set; } = -1;
        internal bool SwapUsed { get; set; }
        internal int Cycle { get; set; }

        internal FleetState Copy()
        {
            FleetState copy = (FleetState)MemberwiseClone();
            copy.Remaining = new List<int>(Remaining);
            return copy;
        }
    }

    internal sealed class MatchState
    {
        internal MatchState(BattleConfig config, Team initiative)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            if (initiative != Team.A && initiative != Team.B)
            {
                throw new ArgumentOutOfRangeException(nameof(initiative));
            }

            Team = initiative;
            for (int i = 0; i < Ships.Length; i++)
            {
                Ships[i] = new ShipState(i, config.Stats(i));
                Fleets[i / Board.FleetSize].Remaining.Add(i);
            }
        }

        // A forecast starts only from public information. It never inherits the live combat stream.
        internal MatchState(BattleSnapshot snapshot)
        {
            Config = snapshot.Config;
            Version = snapshot.Version;
            Turn = snapshot.Turn;
            Team = snapshot.Team;
            ActiveId = snapshot.ActiveId;
            Points = snapshot.Points;
            Moved = snapshot.Moved;
            Fired = snapshot.Fired;
            Committed = snapshot.Committed;
            Pairs = snapshot.Pairs;
            QuietPairs = snapshot.QuietPairs;
            PairDamage = snapshot.PairDamage;
            Result = snapshot.Result;
            foreach (ShipSnapshot ship in snapshot.Ships)
            {
                Ships[ship.Id] = new ShipState(ship.Id, ship.Stats)
                {
                    Health = ship.Health,
                    Cell = ship.Cell,
                    ArmorUntil = ship.ArmorUntil
                };
                Ships[ship.Id].EndCells.AddRange(ship.EndCells);
            }

            for (int i = 0; i < Fleets.Length; i++)
            {
                FleetSnapshot fleet = snapshot.Fleets[i];
                Fleets[i].Remaining.AddRange(fleet.Remaining);
                Fleets[i].SwapUsed = fleet.SwapUsed;
                Fleets[i].LastActivated = fleet.LastActivated;
                Fleets[i].Cycle = fleet.Cycle;
            }
        }

        internal BattleConfig Config { get; }
        internal BattleRandom CombatRandom { get; set; }
        internal ShipState[] Ships { get; private set; } = new ShipState[Board.ShipCount];
        internal FleetState[] Fleets { get; private set; } = new[] { new FleetState(), new FleetState() };
        internal int Version { get; set; }
        internal int Turn { get; set; }
        internal Team Team { get; set; }
        internal int ActiveId { get; set; } = -1;
        internal int Points { get; set; }
        internal bool Moved { get; set; }
        internal bool Fired { get; set; }
        internal ShotOverride ShotOverride { get; set; }
        internal bool Committed { get; set; }
        internal int Pairs { get; set; }
        internal int QuietPairs { get; set; }
        internal bool PairDamage { get; set; }
        internal MatchResult Result { get; set; }
        internal FleetState Fleet => Fleets[(int)Team];
        internal ShipState Active => Ships[ActiveId];

        internal MatchState Copy()
        {
            MatchState copy = (MatchState)MemberwiseClone();
            copy.Ships = Array.ConvertAll(Ships, ship => ship.Copy());
            copy.Fleets = Array.ConvertAll(Fleets, fleet => fleet.Copy());
            return copy;
        }
    }
}
