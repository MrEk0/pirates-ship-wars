using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class Board
    {
        public const int Width = 12;
        public const int Height = 7;
        public const int Size = Width * Height;
        public const int FleetSize = 3;
        public const int ShipCount = FleetSize * 2;

        private readonly Terrain[] _tiles;

        public Board(IReadOnlyList<Terrain> tiles)
        {
            if (tiles == null || tiles.Count != Size)
            {
                throw new ArgumentException("Expected 84 cells.", nameof(tiles));
            }

            List<int> obstacles = new List<int>();
            _tiles = new Terrain[Size];
            for (int i = 0; i < Size; i++)
            {
                if ((uint)tiles[i] > (uint)Terrain.Rock)
                {
                    throw new ArgumentException("Unknown terrain.", nameof(tiles));
                }

                _tiles[i] = tiles[i];
                if (tiles[i] != Terrain.Water)
                {
                    obstacles.Add(i);
                }
            }

            Obstacles = obstacles.AsReadOnly();

            for (int id = 0; id < ShipCount; id++)
            {
                if (_tiles[StartCell(id)] != Terrain.Water)
                {
                    throw new ArgumentException("A ship must start on water.", nameof(tiles));
                }
            }
        }

        public static int Neighbor(int cell, Direction direction)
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

        public IReadOnlyList<int> Obstacles { get; }
        public Terrain this[int cell] => _tiles[cell];

        public bool SameLayout(Board other)
        {
            if (other == null || Obstacles.Count != other.Obstacles.Count)
            {
                return false;
            }

            for (int i = 0; i < Obstacles.Count; i++)
            {
                int cell = Obstacles[i];
                if (_tiles[cell] != other[cell])
                {
                    return false;
                }
            }

            return true;
        }

        public static bool Contains(int cell)
        {
            return (uint)cell < Size;
        }

        public static int Cell(int x, int y)
        {
            if ((uint)x >= Width || (uint)y >= Height)
            {
                return -1;
            }

            return y * Width + x;
        }

        public static int Distance(int a, int b)
        {
            return Math.Abs(a % Width - b % Width) + Math.Abs(a / Width - b / Width);
        }

        public static int FleetSlot(int id)
        {
            if ((uint)id >= ShipCount)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }

            return id % FleetSize;
        }

        public static int StartCell(int id)
        {
            int cell = Cell(1, 1 + 2 * FleetSlot(id));
            return id < FleetSize ? cell : Size - 1 - cell;
        }
    }
}
