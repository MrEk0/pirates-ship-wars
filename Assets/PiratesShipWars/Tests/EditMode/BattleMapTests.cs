using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class BattleMapTests
    {
        [Test]
        public void Map_HasSymmetricTerrainConnectedWaterAndTwoIndependentSeaLanes()
        {
            Board map = BattleMap.Create();
            int water = 0;
            for (int cell = 0; cell < Board.Size; cell++)
            {
                Assert.That(map[cell], Is.EqualTo(map[Board.Size - 1 - cell]));
                int x = cell % Board.Width;
                int y = cell / Board.Width;
                if (x < 2 || x >= 10 || y == 0 || y == Board.Height - 1)
                {
                    Assert.That(map[cell], Is.EqualTo(Terrain.Water));
                }

                if (map[cell] == Terrain.Water)
                {
                    water++;
                }
            }

            Assert.That(water, Is.EqualTo(78));
            Assert.That(map[Board.Cell(5, 3)], Is.EqualTo(Terrain.Island));
            Assert.That(map[Board.Cell(4, 1)], Is.EqualTo(Terrain.Rock));
            Assert.That(map[Board.Cell(4, 4)], Is.EqualTo(Terrain.Rock));
            HashSet<int> seen = new HashSet<int> { 0 };
            Queue<int> queue = new Queue<int>();
            queue.Enqueue(0);
            while (queue.Count > 0)
            {
                int from = queue.Dequeue();
                for (int cell = 0; cell < Board.Size; cell++)
                {
                    if (map[cell] == Terrain.Water && Board.Distance(from, cell) == 1 && seen.Add(cell))
                    {
                        queue.Enqueue(cell);
                    }
                }
            }

            Assert.That(seen.Count, Is.EqualTo(water));
            Assert.That(CellIntersection.Touches(Board.Cell(5, 1), Board.Cell(3, 1), Board.Cell(4, 1)), Is.True);
        }

        [TestCase(Team.A)]
        [TestCase(Team.B)]
        public void FirstTurn_WithOrWithoutSwap_HasNoAttack(Team team)
        {
            Board map = BattleMap.Create();
            Terrain[] cells = Enumerable.Range(0, Board.Size).Select(i => map[i]).ToArray();
            BattleConfig config = BattleFixture.Rules(tiles: cells, order: BattleMap.NeighborOrder.ToArray());
            CommandProcessor game = BattleFixture.Start(config, team);
            if (team == Team.A)
            {
                Assert.That(game.Snapshot.Moves.Path(Board.Cell(2, 2)),
                    Is.EqualTo(new[] { Board.Cell(1, 2), Board.Cell(2, 2) }));
            }

            for (int i = 0; i < 2; i++)
            {
                if (i == 1)
                {
                    game.Apply(CommandKind.Swap, game.Snapshot.Fleet.Remaining[1]);
                }

                foreach (ShipSnapshot ship in game.Snapshot.Ships)
                {
                    Assert.That(CombatRules.Preview(game.Snapshot, ship.Id).CanAttack, Is.False);
                    Assert.That(Enumerable.Range(0, Board.Size).Any(cell =>
                        map[cell] == Terrain.Rock && Board.Distance(cell, ship.Cell) == 1), Is.False);
                }

                for (int cell = 0; cell < Board.Size; cell++)
                {
                    Assert.That(CombatRules.CanAttackAfterMove(game.Snapshot, cell), Is.False);
                }
            }
        }

        [Test]
        public void IslandCorner_BlocksInBothDirectionsAndStopsAtEndpoint()
        {
            int start = Board.Cell(4, 3);
            int end = Board.Cell(5, 4);
            int island = Board.Cell(5, 3);
            Assert.That(CellIntersection.Touches(start, end, island), Is.True);
            Assert.That(CellIntersection.Touches(end, start, island), Is.True);
            Assert.That(CellIntersection.Touches(start, end, Board.Cell(6, 5)), Is.False);
            Assert.That(CellIntersection.Touches(start, start, start), Is.True);
            Assert.That(CellIntersection.Touches(start, Board.Cell(7, 5), Board.Cell(4, 4)), Is.False);
        }

        [Test]
        public void Geometry_IsSymmetricForEveryPairAndObstacle()
        {
            Board board = BattleMap.Create();
            for (int i = 0; i < Board.Size; i++)
            {
                for (int j = i; j < Board.Size; j++)
                {
                    for (int k = 0; k < Board.Size; k++)
                    {
                        if (board[k] != Terrain.Water
                            && CellIntersection.Touches(i, j, k) != CellIntersection.Touches(j, i, k))
                        {
                            Assert.Fail($"Asymmetry between {i} and {j} at {k}.");
                        }
                    }
                }
            }
        }
    }
}
