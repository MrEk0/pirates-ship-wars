using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class BattleConfig
    {
        private readonly ShipStats[] _ships;
        private readonly RangeBand[] _bands;

        public BattleConfig(Board board, ShipStats sloop, ShipStats frigate, ShipStats galleon,
            IReadOnlyList<Direction> neighborOrder, int actionPoints, int attackCost, int swapCost, int defendCost,
            int turnSeconds, int pairLimit, int quietLimit, int coverPenalty, int armorPercent,
            RangeBand close, RangeBand medium, RangeBand far)
        {
            if (actionPoints < 1 || attackCost < 1 || defendCost < 1 || swapCost < 1 || swapCost >= actionPoints
                || turnSeconds < 1 || pairLimit < 1 || quietLimit < 1 || (uint)coverPenalty > 100
                || armorPercent < 1 || armorPercent > 100)
            {
                throw new ArgumentException("Invalid battle rules.");
            }

            Board = board ?? throw new ArgumentNullException(nameof(board));
            if (neighborOrder == null || neighborOrder.Count != 4)
            {
                throw new ArgumentException("Expected four directions.", nameof(neighborOrder));
            }

            List<Direction> directions = new List<Direction>(4);
            foreach (Direction direction in neighborOrder)
            {
                if ((uint)direction >= 4 || directions.Contains(direction))
                {
                    throw new ArgumentException("Invalid or duplicate direction.", nameof(neighborOrder));
                }

                directions.Add(direction);
            }

            NeighborOrder = directions.AsReadOnly();
            _ships = new[] { sloop, frigate, galleon };
            foreach (ShipStats stats in _ships)
            {
                if (stats.MaxHealth == 0)
                {
                    throw new ArgumentException("Missing ship configuration.");
                }
            }

            _bands = new[] { close, medium, far };
            foreach (RangeBand band in _bands)
            {
                if (band.DamagePercent == 0)
                {
                    throw new ArgumentException("Missing range band.");
                }
            }

            ActionPoints = actionPoints;
            AttackCost = attackCost;
            SwapCost = swapCost;
            DefendCost = defendCost;
            TurnSeconds = turnSeconds;
            PairLimit = pairLimit;
            QuietLimit = quietLimit;
            CoverPenalty = coverPenalty;
            ArmorPercent = armorPercent;
        }

        public Board Board { get; }
        public IReadOnlyList<Direction> NeighborOrder { get; }
        public int ActionPoints { get; }
        public int AttackCost { get; }
        public int SwapCost { get; }
        public int DefendCost { get; }
        public int TurnSeconds { get; }
        public int PairLimit { get; }
        public int QuietLimit { get; }
        public int CoverPenalty { get; }
        public int ArmorPercent { get; }

        public BattleConfig WithBoard(Board board)
        {
            return new BattleConfig(board, _ships[0], _ships[1], _ships[2], NeighborOrder, ActionPoints,
                AttackCost, SwapCost, DefendCost, TurnSeconds, PairLimit, QuietLimit, CoverPenalty, ArmorPercent,
                _bands[0], _bands[1], _bands[2]);
        }

        public ShipStats Stats(ShipClass type)
        {
            return _ships[(int)type];
        }

        public RangeBand Band(int distance)
        {
            if (distance < 1 || distance > 6)
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            return _bands[(distance - 1) / 2];
        }
    }
}
