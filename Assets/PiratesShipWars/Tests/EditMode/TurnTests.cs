using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class TurnTests
    {
        private CommandProcessor _game;

        [SetUp]
        public void SetUp()
        {
            _game = BattleFixture.Start(BattleFixture.Rules(), Team.A, true);
        }

        [Test]
        public void Initiative_WhenTeamBStarts_AlternatesFleetsInClassOrder()
        {
            _game = BattleFixture.Start(BattleFixture.Rules(), Team.B);
            foreach (int id in new[] { 3, 0, 4, 1, 5, 2, 3 })
            {
                Assert.That(_game.Snapshot.ActiveId, Is.EqualTo(id));
                Assert.That(_game.Snapshot.Points, Is.EqualTo(4));
                _game.Apply(CommandKind.EndTurn);
            }
        }

        [Test]
        public void Swap_WhenLegal_ChargesNewActorAndLeavesOldSnapshotsIntact()
        {
            BattleSnapshot before = _game.Snapshot;
            _game.Apply(CommandKind.Swap, 1);
            BattleSnapshot after = _game.Snapshot;
            Assert.That(after.ActiveId, Is.EqualTo(1));
            Assert.That(after.Points, Is.EqualTo(3));
            Assert.That(after.Committed, Is.True);
            Assert.That(after.Moved || after.Fired, Is.False);
            Assert.That(before.Fleet.Remaining, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.Throws<NotSupportedException>(() => ((IList<int>)before.Fleet.Remaining)[0] = 2);
            Assert.That(TurnRules.CanSwap(after), Is.False);
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.EndTurn);
            Assert.That(_game.Snapshot.ActiveId, Is.Zero);
            Assert.That(TurnRules.CanSwap(_game.Snapshot), Is.False);
            Assert.That(_game.Snapshot.Ships[0].EndCells, Is.Empty);
            Assert.That(_game.Snapshot.Ships[1].EndCells, Is.EqualTo(new[] { Board.Cell(1, 3) }));
            Assert.That(after.Ships[1].EndCells, Is.Empty);
        }

        [Test]
        public void Swap_WhenItWouldRepeatTheLastSurvivorInAPair_IsRejected()
        {
            _game.Apply(CommandKind.SetHealth, 2, 0);
            _game.Apply(CommandKind.Swap, 1);
            for (int i = 0; i < 4; i++)
            {
                _game.Apply(CommandKind.EndTurn);
            }

            Assert.That(_game.Snapshot.Fleet.Remaining, Is.EqualTo(new[] { 1, 0 }));
            Assert.That(_game.Snapshot.Fleet.SwapUsed, Is.False);
            Assert.That(TurnRules.CanSwap(_game.Snapshot), Is.False);
        }

        [Test]
        public void LastShip_WhenTwoSink_ActivatesOnEveryPersonalTurn()
        {
            _game.Apply(CommandKind.SetHealth, 1, 0);
            _game.Apply(CommandKind.SetHealth, 2, 0);
            Assert.That(_game.Snapshot.Occupant(Board.StartCell(1)), Is.EqualTo(-1));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(_game.Snapshot.ActiveId, Is.Zero);
                Assert.That(_game.Snapshot.Fleet.Remaining, Is.EqualTo(new[] { 0 }));
                _game.Apply(CommandKind.EndTurn);
                _game.Apply(CommandKind.EndTurn);
            }

            Assert.That(_game.Snapshot.Active.EndCells.Count, Is.EqualTo(2));
        }

        [Test]
        public void Defend_ExpiresAfterOpponentTurn_WithOrderedTransitions()
        {
            CommandResult result = _game.Apply(CommandKind.Defend);
            Assert.That(result.Snapshot.Ships[0].IsArmored, Is.True);
            Assert.That(result.Events.Select(e => e.Kind), Is.EqualTo(new[]
            {
                BattleEventKind.ArmorChanged, BattleEventKind.TurnEnded, BattleEventKind.TurnStarted
            }));
            Assert.That(result.Events.Select(e => e.Version), Is.EqualTo(new[] { 2, 3, 4 }));
            _game.Apply(CommandKind.EndTurn);
            Assert.That(_game.Snapshot.Ships[0].IsArmored, Is.False);
        }

        [Test]
        public void Command_WhenStale_DoesNotMutateOrPublishEvents()
        {
            BattleCommand old = BattleCommand.Create(_game.Snapshot, CommandKind.Defend);
            _game.Apply(CommandKind.Swap, 1);
            BattleSnapshot before = _game.Snapshot;
            CommandResult rejected = _game.TryExecute(old);
            Assert.That(rejected.Reason, Is.EqualTo(RejectReason.StaleVersion));
            Assert.That(rejected.Events, Is.Empty);
            Assert.That(_game.Snapshot, Is.SameAs(before));
        }

        [Test]
        public void Match_AfterFifteenQuietPairs_DrawsAndRejectsNewCommands()
        {
            for (int i = 0; i < 30; i++)
            {
                Assert.That(_game.Snapshot.Finished, Is.False);
                _game.Apply(CommandKind.EndTurn);
            }

            Assert.That(_game.Snapshot.Result, Is.EqualTo(MatchResult.Draw));
            Assert.That(_game.Snapshot.Pairs, Is.EqualTo(15));
            BattleCommand command = BattleCommand.Create(_game.Snapshot, CommandKind.EndTurn);
            Assert.That(_game.TryExecute(command).Reason, Is.EqualTo(RejectReason.Finished));
        }

        [TestCase(0, MatchResult.VictoryB)]
        [TestCase(1, MatchResult.VictoryA)]
        public void PairLimit_ComparesSurvivorsBeforeHealth(int health, MatchResult expected)
        {
            _game = BattleFixture.Start(BattleFixture.Rules(60, 61), Team.A, true);
            _game.Apply(CommandKind.SetHealth, 0, health);
            _game.Apply(CommandKind.SetHealth, 5, 1);
            while (!_game.Snapshot.Finished && _game.Snapshot.Turn < 120)
            {
                _game.Apply(CommandKind.EndTurn);
            }

            Assert.That(_game.Snapshot.Finished, Is.False);
            _game.Apply(CommandKind.EndTurn);
            Assert.That(_game.Snapshot.Pairs, Is.EqualTo(60));
            Assert.That(_game.Snapshot.Result, Is.EqualTo(expected));
        }

        [Test]
        public void Elimination_BeforePairEnd_IsImmediate()
        {
            _game.Apply(CommandKind.SetHealth, 3, 0);
            _game.Apply(CommandKind.SetHealth, 4, 0);
            _game.Apply(CommandKind.SetHealth, 5, 0);
            Assert.That(_game.Snapshot.Result, Is.EqualTo(MatchResult.VictoryA));
            Assert.That(_game.Snapshot.Pairs, Is.Zero);
        }
    }
}
