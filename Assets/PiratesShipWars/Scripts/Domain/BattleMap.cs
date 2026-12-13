using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public static class BattleMap
    {
        public static IReadOnlyList<Direction> NeighborOrder { get; } = Array.AsReadOnly(new[]
        {
            Direction.North, Direction.East, Direction.South, Direction.West
        });

        public static Board Create()
        {
            Terrain[] cells = new Terrain[Board.Size];
            PlacePair(cells, Board.Cell(4, 1), Terrain.Rock);
            PlacePair(cells, Board.Cell(4, 4), Terrain.Rock);
            PlacePair(cells, Board.Cell(5, 3), Terrain.Island);
            return new Board(cells);
        }

        private static void PlacePair(Terrain[] cells, int cell, Terrain type)
        {
            cells[cell] = type;
            cells[Board.Size - 1 - cell] = type;
        }
    }
}
