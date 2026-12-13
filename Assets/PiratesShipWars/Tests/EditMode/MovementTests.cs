using System;
using System.Linq;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class MovementTests
    {
        [Test]
        public void ObstaclesAndOccupiedCells_RejectMovesWithoutChangingState()
        {
            Terrain[] map = new Terrain[Board.Size];
            map[Board.Cell(2, 1)] = Terrain.Island;
            map[Board.Cell(1, 2)] = Terrain.Rock;
            CommandProcessor game = BattleFixture.Start(BattleFixture.Rules(tiles: map), Team.A);
            BattleSnapshot before = game.Snapshot;
            foreach (int target in new[] { -1, Board.Size, Board.Cell(2, 1), Board.Cell(1, 2), Board.Cell(2, 2),
                         Board.StartCell(0), Board.StartCell(1), Board.Cell(11, 0) })
            {
                Assert.That(before.Moves.Path(target), Is.Empty);
                Assert.That(game.TryExecute(BattleCommand.Create(before, CommandKind.Move, target)).Reason,
                    Is.EqualTo(RejectReason.Unreachable));
                Assert.That(game.Snapshot, Is.SameAs(before));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShortestPath_UsesConfiguredTieBreakAndCannotBeSplit(bool horizontalFirst)
        {
            Direction[] order = BattleFixture.Order;
            if (!horizontalFirst)
            {
                Array.Reverse(order);
            }

            BattleConfig config = BattleFixture.Rules(order: order);
            Array.Reverse(order);
            CommandProcessor game = BattleFixture.Start(config, Team.A);
            BattleSnapshot before = game.Snapshot;
            int target = Board.Cell(2, 2);
            int[] path = { horizontalFirst ? Board.Cell(2, 1) : Board.Cell(1, 2), target };
            Assert.That(before.Moves.Path(target), Is.EqualTo(path));
            Assert.That(before.Moves.PointsAfter(target), Is.EqualTo(2));
            CommandResult moved = game.Apply(CommandKind.Move, target, 99);
            Assert.That(moved.Events.Single().Path, Is.EqualTo(path));
            Assert.That(moved.Snapshot.Points, Is.EqualTo(2));
            Assert.That(moved.Snapshot.Occupant(Board.StartCell(0)), Is.EqualTo(-1));
            Assert.That(moved.Snapshot.Occupant(target), Is.Zero);
            Assert.That(before.Occupant(Board.StartCell(0)), Is.Zero);
            Assert.That(moved.Snapshot.Moves.Count, Is.Zero);
            Assert.That(TurnRules.CanSwap(moved.Snapshot), Is.False);
            BattleCommand second = BattleCommand.Create(moved.Snapshot, CommandKind.Move, Board.Cell(3, 2));
            Assert.That(game.TryExecute(second).Reason, Is.EqualTo(RejectReason.AlreadyMoved));
        }

        [TestCase(0, 4, 1)]
        [TestCase(1, 3, 1)]
        [TestCase(2, 2, 2)]
        public void RouteLimit_RespectsShipBudgetAndEndsOnlyWhenSpent(int id, int limit, int cost)
        {
            CommandProcessor game = BattleFixture.Start(BattleFixture.Rules(), Team.A);
            for (int i = 0; i < id * 2; i++)
            {
                game.Apply(CommandKind.EndTurn);
            }

            MoveMap moves = game.Snapshot.Moves;
            int target = Board.StartCell(id) + limit;
            Assert.That(moves.Cost(target + 1), Is.EqualTo(-1));
            Assert.That(moves.Cost(target), Is.EqualTo(cost * limit));
            CommandResult result = game.Apply(CommandKind.Move, target);
            Assert.That(result.Snapshot.Ships[id].Cell, Is.EqualTo(target));
            if (limit * cost == 4)
            {
                Assert.That(result.Events.Select(e => e.Kind), Is.EqualTo(new[]
                {
                    BattleEventKind.ShipMoved, BattleEventKind.TurnEnded, BattleEventKind.TurnStarted
                }));
                Assert.That(result.Snapshot.Team, Is.EqualTo(Team.B));
            }
            else
            {
                Assert.That(result.Snapshot.Team, Is.EqualTo(Team.A));
                Assert.That(TurnRules.CanDefend(result.Snapshot), Is.True);
            }
        }

        [Test]
        public void DuplicateNeighborOrder_IsRejected()
        {
            Direction[] order = BattleFixture.Order;
            order[0] = order[1];
            Assert.Throws<ArgumentException>(() => BattleFixture.Rules(order: order));
        }
    }
}
