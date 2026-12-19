using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class ShipSnapshot
    {
        internal ShipSnapshot(ShipState ship)
        {
            Id = ship.Id;
            Stats = ship.Stats;
            Cell = ship.Cell;
            Health = ship.Health;
            ArmorUntil = ship.ArmorUntil;
            EndCells = Array.AsReadOnly(ship.EndCells.ToArray());
        }

        public int Id { get; }
        public Team Team => (Team)(Id / Board.FleetSize);
        public ShipStats Stats { get; }
        public int Cell { get; }
        public int Health { get; }
        public bool IsAlive => Health > 0;
        public int ArmorUntil { get; }
        public bool IsArmored => ArmorUntil != 0;
        public IReadOnlyList<int> EndCells { get; }
    }
}
