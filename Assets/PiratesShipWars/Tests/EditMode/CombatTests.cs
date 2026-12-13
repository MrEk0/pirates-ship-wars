using System.Linq;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class CombatTests
    {
        private int _rolls;
        private double _roll;
        private CommandProcessor _game;

        private double Roll()
        {
            _rolls++;
            return _roll;
        }

        [SetUp]
        public void SetUp()
        {
            _rolls = 0;
            _roll = 0;
            _game = new CommandProcessor(BattleFixture.Rules(), Team.A, Roll, true);
        }

        private void Approach(bool defend)
        {
            // Leave the two frigates, then approach from both sides of the same row.
            foreach (int id in new[] { 2, 5, 3, 0 })
            {
                _game.Apply(CommandKind.SetHealth, id, 0);
            }

            _game.Apply(CommandKind.Move, Board.Cell(7, 3));
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.Move, Board.Cell(4, 3));
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.Move, Board.Cell(6, 3));
            _game.Apply(defend ? CommandKind.Defend : CommandKind.EndTurn);
            Assert.That(_game.Snapshot.ActiveId, Is.EqualTo(1));
            Assert.That(_game.Snapshot.QuietPairs, Is.EqualTo(2));
        }

        [TestCase(true, 0.94, true, 28)]
        [TestCase(true, 0.95, false, 0)]
        [TestCase(false, 0.94, true, 38)]
        public void Attack_UsesOneRollAndOnlyAHitRemovesArmor(bool armored, double roll, bool hit, int damage)
        {
            Approach(armored);
            _roll = roll;
            BattleSnapshot before = _game.Snapshot;
            for (int i = 0; i < 10; i++)
            {
                AttackPreview preview = CombatRules.Preview(before, 4);
                Assert.That(preview.Chance, Is.EqualTo(95));
                Assert.That(preview.Distance, Is.EqualTo(2));
                Assert.That(preview.Damage, Is.EqualTo(armored ? 28 : 38));
            }

            foreach (int id in new[] { 0, 1, 3, -1, 6 })
            {
                Assert.That(_game.TryExecute(BattleCommand.Create(before, CommandKind.Attack, id)).Accepted, Is.False);
            }

            Assert.That(_game.Snapshot, Is.SameAs(before));
            Assert.That(_rolls, Is.Zero);
            CommandResult command = _game.Apply(CommandKind.Attack, 4, 500);
            BattleEvent shot = command.Events.First();
            Assert.That(shot.Kind, Is.EqualTo(BattleEventKind.AttackResolved));
            Assert.That(shot.Target, Is.EqualTo(4));
            Assert.That(shot.Hit, Is.EqualTo(hit));
            Assert.That(shot.Damage, Is.EqualTo(damage));
            Assert.That(shot.HealthAfter, Is.EqualTo(90 - damage));
            Assert.That(command.Snapshot.Ships[4].IsArmored, Is.EqualTo(armored && !hit));
            Assert.That(command.Snapshot.Ships[4].Health, Is.EqualTo(90 - damage));
            Assert.That(command.Snapshot.Points, Is.EqualTo(2));
            Assert.That(command.Snapshot.PairDamage, Is.EqualTo(hit));
            Assert.That(_game.TryExecute(BattleCommand.Create(command.Snapshot, CommandKind.Attack, 4)).Reason,
                Is.EqualTo(RejectReason.AlreadyFired));
            Assert.That(_rolls, Is.EqualTo(1));

            _game.Apply(CommandKind.Move, Board.Cell(4, 5));
            Assert.That(_game.Snapshot.Ships[4].IsArmored, Is.False);
            Assert.That(_game.Snapshot.ActiveId, Is.EqualTo(4));
            _game.Apply(CommandKind.EndTurn);
            Assert.That(_game.Snapshot.QuietPairs, Is.EqualTo(hit ? 0 : 3));
        }

        [Test]
        public void Seed42_PreviewsAndRejectsPreserveFirstRoll_AndNextShotUsesSecondRoll()
        {
            _game = new CommandProcessor(BattleFixture.Rules(), 42u, true);
            Approach(false);
            _game.Apply(CommandKind.Move, Board.Cell(4, 5));
            BattleSnapshot before = _game.Snapshot;
            Assert.That(CombatRules.Preview(before, 4).Chance, Is.EqualTo(80));
            Assert.That(_game.TryExecute(BattleCommand.Create(before, CommandKind.Attack, 1)).Accepted, Is.False);
            Assert.That(_game.Snapshot, Is.SameAs(before));
            Assert.That(_game.Apply(CommandKind.Attack, 4).Events[0].Hit, Is.False);
            Assert.That(_game.Apply(CommandKind.Attack, 1).Events[0].Hit, Is.True);
        }

        [Test]
        public void LethalHit_ReportsActualDamageAndEndsBeforeAutomaticTurnEnd()
        {
            Approach(false);
            _game.Apply(CommandKind.SetHealth, 4, 3);
            _game.Apply(CommandKind.Move, Board.Cell(4, 5));
            CommandResult result = _game.Apply(CommandKind.Attack, 4);
            Assert.That(result.Events.Select(e => e.Kind), Is.EqualTo(new[]
            {
                BattleEventKind.AttackResolved, BattleEventKind.ShipSunk, BattleEventKind.MatchEnded
            }));
            Assert.That(result.Events[0].Damage, Is.EqualTo(3));
            Assert.That(result.Snapshot.Result, Is.EqualTo(MatchResult.VictoryA));
            Assert.That(result.Snapshot.Occupant(Board.Cell(6, 3)), Is.EqualTo(-1));
            Assert.That(result.Snapshot.Fleets[1].Remaining, Is.Empty);
            Assert.That(result.Snapshot.Pairs, Is.EqualTo(2));
        }

        [Test]
        public void MovePreview_AccountsForRangeAndCostAndDoesNotSpendRolls()
        {
            _game.Apply(CommandKind.Move, Board.Cell(5, 1));
            _game.Apply(CommandKind.Move, Board.Cell(6, 5));
            BattleSnapshot before = _game.Snapshot;
            Assert.That(CombatRules.Preview(before, 3).Reason, Is.EqualTo(RejectReason.OutOfRange));
            Assert.That(CombatRules.CanAttackAfterMove(before, Board.Cell(3, 3)), Is.True);
            Assert.That(CombatRules.CanAttackAfterMove(before, Board.Cell(4, 3)), Is.False);
            _game.Apply(CommandKind.Move, Board.Cell(3, 3));
            Assert.That(CombatRules.Preview(_game.Snapshot, 3).Chance, Is.EqualTo(60));
            Assert.That(_rolls, Is.Zero);
            _game.Apply(CommandKind.Attack, 3);
            Assert.That(_game.Snapshot.ActiveId, Is.EqualTo(4));
            Assert.That(_rolls, Is.EqualTo(1));
        }

        [Test]
        public void Cover_UsesOnlyIntersectedRocksNextToTargetAndDoesNotStack()
        {
            Terrain[] map = new Terrain[Board.Size];
            map[Board.Cell(5, 3)] = Terrain.Rock;
            map[Board.Cell(6, 4)] = Terrain.Rock;
            map[Board.Cell(3, 5)] = Terrain.Rock;
            BattleConfig config = BattleFixture.Rules(tiles: map);
            _game = new CommandProcessor(config, Team.A, Roll, true);
            Approach(false);
            _game.Apply(CommandKind.Move, Board.Cell(4, 5));
            AttackPreview forward = CombatRules.Preview(_game.Snapshot, 4);
            Assert.That(forward.Cover, Is.True);
            Assert.That(forward.Chance, Is.EqualTo(60));
            Assert.That(forward.Damage, Is.EqualTo(30));
            _game.Apply(CommandKind.EndTurn);
            AttackPreview reverse = CombatRules.Preview(_game.Snapshot, 1);
            Assert.That(reverse.Cover, Is.False);
            Assert.That(reverse.Chance, Is.EqualTo(80));
            Assert.That(_rolls, Is.Zero);
        }

        [Test]
        public void IntersectedIsland_RejectsAttackBeforeRolling()
        {
            Terrain[] map = new Terrain[Board.Size];
            map[Board.Cell(5, 3)] = Terrain.Island;
            BattleConfig config = BattleFixture.Rules(tiles: map);
            _game = new CommandProcessor(config, Team.A, Roll, true);
            Approach(false);
            BattleSnapshot before = _game.Snapshot;
            Assert.That(CombatRules.Preview(before, 4).Reason, Is.EqualTo(RejectReason.Blocked));
            CommandResult result = _game.TryExecute(BattleCommand.Create(before, CommandKind.Attack, 4));
            Assert.That(result.Reason, Is.EqualTo(RejectReason.Blocked));
            Assert.That(_game.Snapshot, Is.SameAs(before));
            Assert.That(_rolls, Is.Zero);
        }

        [Test]
        public void Attack_ThroughFriendlyShip_DoesNotDamageIt()
        {
            _game.Apply(CommandKind.Move, Board.Cell(5, 1));
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.Move, Board.Cell(4, 3));
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.Move, Board.Cell(8, 3));
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.Move, Board.Cell(5, 3));
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.EndTurn);
            _game.Apply(CommandKind.Attack, 4);
            Assert.That(_game.Snapshot.Ships[0].Health, Is.EqualTo(65));
            Assert.That(_game.Snapshot.Ships[4].Health, Is.EqualTo(60));
        }

        [TestCase(ShotOverride.Miss, 0.0, false)]
        [TestCase(ShotOverride.Hit, 0.99, true)]
        public void DebugOverride_OnlyReplacesOutcome(ShotOverride mode, double roll, bool expectedHit)
        {
            Approach(false);
            _roll = roll;
            _game.Apply(CommandKind.SetShotOverride, value: (int)mode);
            CommandResult command = _game.Apply(CommandKind.Attack, 4);
            Assert.That(command.Events[0].Hit, Is.EqualTo(expectedHit));
            Assert.That(_rolls, Is.EqualTo(1));
        }
    }
}
