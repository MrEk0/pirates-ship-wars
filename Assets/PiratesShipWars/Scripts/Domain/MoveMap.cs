using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class MoveMap
    {
        private readonly int[] _distance = new int[Board.Size];
        private readonly int[] _parent = new int[Board.Size];
        private readonly int _stepCost;
        private readonly int _points;
        private readonly RejectReason _unavailable;

        internal MoveMap(BattleSnapshot snapshot)
        {
            ShipStats stats = snapshot.Config.Stats(snapshot.Active.Class);
            _stepCost = stats.MoveCost;
            _points = snapshot.Points;
            int limit = Math.Min(stats.MaxRoute, _points / _stepCost);
            if (snapshot.Finished || snapshot.Moved || limit == 0)
            {
                _unavailable = snapshot.Finished ? RejectReason.Finished
                    : snapshot.Moved ? RejectReason.AlreadyMoved : RejectReason.NotEnoughPoints;
                return;
            }

            int start = snapshot.Active.Cell;
            int[] queue = new int[Board.Size];
            queue[0] = start;
            int tail = 1;
            for (int head = 0; head < tail; head++)
            {
                int from = queue[head];
                if (_distance[from] >= limit)
                {
                    continue;
                }

                for (int i = 0; i < snapshot.Config.NeighborOrder.Count; i++)
                {
                    int cell = Neighbor(from, snapshot.Config.NeighborOrder[i]);
                    if (!Board.Contains(cell) || cell == start || _distance[cell] != 0
                        || snapshot.Config.Board[cell] != Terrain.Water || snapshot.Occupant(cell) >= 0)
                    {
                        continue;
                    }

                    _distance[cell] = _distance[from] + 1;
                    _parent[cell] = from;
                    queue[tail++] = cell;
                }
            }

            Count = tail - 1;
        }

        public int Count { get; }

        public RejectReason Validate(int cell)
        {
            if (_unavailable != RejectReason.None)
            {
                return _unavailable;
            }

            return Board.Contains(cell) && _distance[cell] > 0 ? RejectReason.None : RejectReason.Unreachable;
        }

        public int Cost(int cell)
        {
            return Validate(cell) == RejectReason.None ? _distance[cell] * _stepCost : -1;
        }

        public int PointsAfter(int cell)
        {
            int cost = Cost(cell);
            return cost < 0 ? -1 : _points - cost;
        }

        public IReadOnlyList<int> Path(int cell)
        {
            if (Validate(cell) != RejectReason.None)
            {
                return Array.Empty<int>();
            }

            int[] steps = new int[_distance[cell]];
            for (int index = steps.Length - 1; index >= 0; index--)
            {
                steps[index] = cell;
                cell = _parent[cell];
            }

            return Array.AsReadOnly(steps);
        }

        private static int Neighbor(int cell, Direction direction)
        {
            int x = cell % Board.Width;
            int y = cell / Board.Width;
            switch (direction)
            {
                case Direction.North:
                    return Board.Cell(x, y + 1);
                case Direction.East:
                    return Board.Cell(x + 1, y);
                case Direction.South:
                    return Board.Cell(x, y - 1);
                case Direction.West:
                    return Board.Cell(x - 1, y);
                default:
                    throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }
    }
}
