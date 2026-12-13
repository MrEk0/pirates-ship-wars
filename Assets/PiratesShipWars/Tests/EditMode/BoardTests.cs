using System;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class BoardTests
    {
        [Test]
        public void StartCells_HaveMatchingClasses_RotatedByHalfTurn()
        {
            for (int id = 0; id < Board.FleetSize; id++)
            {
                Assert.That(Board.StartCell(id), Is.EqualTo(Board.Cell(1, 1 + 2 * id)));
                Assert.That(Board.StartCell(id + Board.FleetSize), Is.EqualTo(Board.Cell(10, 5 - 2 * id)));
            }
        }

        [Test]
        public void Board_WhenSetupArrayIsEdited_DoesNotChange()
        {
            Terrain[] tiles = new Terrain[84];
            Board board = new Board(tiles);
            tiles[4] = Terrain.Rock;
            Assert.That(board[4], Is.EqualTo(Terrain.Water));
        }

        [Test]
        public void Board_WhenSpawnIsBlocked_RejectsConfiguration()
        {
            Terrain[] tiles = new Terrain[Board.Size];
            tiles[Board.Cell(10, 3)] = Terrain.Island;
            Assert.Throws<ArgumentException>(() => new Board(tiles));
        }

        [Test]
        public void Coordinates_WhenOutsideBoard_DoNotWrapRows()
        {
            Assert.That(Board.Cell(12, 0), Is.EqualTo(-1));
            Assert.That(Board.Cell(-1, 3), Is.EqualTo(-1));
            Assert.That(Board.Cell(11, 6), Is.EqualTo(83));
            Assert.That(Board.Cell(1, 7), Is.EqualTo(-1));
            Assert.That(Board.Distance(Board.Cell(1, 1), Board.Cell(4, 3)), Is.EqualTo(5));
        }
    }
}
