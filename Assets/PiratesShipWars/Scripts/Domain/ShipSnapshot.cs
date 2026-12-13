using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class ShipSnapshot
    {
        internal ShipSnapshot(ShipState ship)
        {
            Id = ship.Id;
            Cell = ship.Cell;
            Health = ship.Health;
            ArmorUntil = ship.ArmorUntil;
            EndCells = Array.AsReadOnly(ship.EndCells.ToArray());
        }

        public int Id { get; }
        public Team Team => (Team)(Id / Board.FleetSize);
        public ShipClass Class => (ShipClass)(Id % Board.FleetSize);
        public int Cell { get; }
        public int Health { get; }
        public bool IsAlive => Health > 0;
        public int ArmorUntil { get; }
        public bool IsArmored => ArmorUntil != 0;
        public IReadOnlyList<int> EndCells { get; }
    }
}
