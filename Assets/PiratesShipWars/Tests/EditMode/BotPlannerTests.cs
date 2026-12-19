using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using PSW.AI;
using PSW.Domain;
using PSW.Unity;
using UnityEditor;

namespace PSW.Tests.EditMode
{
    public sealed class BotPlannerTests
    {
        private BotPlanner _bot;
        private BotWeights _weights;

        [SetUp]
        public void Setup()
        {
            BotWeightsAsset asset = AssetDatabase.LoadAssetAtPath<BotWeightsAsset>(
                "Assets/PiratesShipWars/Configs/AI/BotWeights.asset");
            _weights = asset.Copy();
            _bot = new BotPlanner(_weights);
        }

        [Test]
        public void Simulations_BothInitiatives_AlwaysFinishWithLegalCommands()
        {
            BattleRulesAsset asset = AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(
                "Assets/PiratesShipWars/Configs/Rules/BattleRules.asset");
            BattleConfig fallback = asset.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder);
            int decisions = 0;
            int attacks = 0;
            int draws = 0;
            int turns = 0;
            double max = 0;
            double total = 0;
            Stopwatch timer = new Stopwatch();
            for (uint seed = 0; seed < 8; seed++)
            {
                BattleConfig config = MapGenerator.Generate(seed, fallback).Config;
                foreach (Team team in new[] { Team.A, Team.B })
                {
                    BattleRandom combat = BattleRandom.Combat(seed);
                    CommandProcessor game = new CommandProcessor(config, team, () => combat.NextInt(100) / 100.0);
                    int count = 0;
                    while (!game.Snapshot.Finished && count++ < 500)
                    {
                        BattleSnapshot before = game.Snapshot;
                        timer.Restart();
                        BattleCommand command = _bot.Choose(before).Value;
                        timer.Stop();
                        double elapsed = timer.Elapsed.TotalMilliseconds;
                        max = Math.Max(max, elapsed);
                        total += elapsed;
                        decisions++;
                        Assert.That(game.Snapshot, Is.SameAs(before));
                        CommandResult result = game.TryExecute(command);
                        Assert.That(result.Accepted, Is.True, $"seed {seed}, turn {before.Turn}, {result.Reason}");
                        Assert.That(result.Snapshot.Version, Is.GreaterThan(before.Version));
                        if (command.Kind == CommandKind.Attack)
                        {
                            attacks++;
                        }
                    }

                    Assert.That(game.Snapshot.Finished, Is.True);
                    Assert.That(_bot.Choose(game.Snapshot), Is.Null);
                    turns += game.Snapshot.Turn;
                    if (game.Snapshot.Result == MatchResult.Draw)
                    {
                        draws++;
                    }
                }
            }

            Assert.That(attacks, Is.GreaterThan(0));
            TestContext.WriteLine($"duels=16, turns={turns}, decisions={decisions}, attacks={attacks}, draws={draws}");
            TestContext.WriteLine($"elapsedMs=mean {total / decisions:F3}, max {max:F3}");
        }

        [Test]
        public void NoTime_ReturnsLegalPass()
        {
            CommandProcessor game = Duel();
            BattleCommand command = _bot.Choose(game.Snapshot, 0).Value;
            Assert.That(command.Kind, Is.EqualTo(CommandKind.EndTurn));
            Assert.That(game.TryExecute(command).Accepted, Is.True);
        }

        [Test]
        public void NoTarget_NavigatesAroundIsland()
        {
            Terrain[] cells = new Terrain[Board.Size];
            cells[Board.Cell(3, 1)] = Terrain.Island;
            CommandProcessor game = Duel(cells);
            BattleCommand command = Decide(game);
            Assert.That(command.Kind, Is.EqualTo(CommandKind.Move));
            Assert.That(game.Snapshot.Moves.Path(command.Target).Any(cell => cell / Board.Width != 1), Is.True);
            Assert.That(command.Target % Board.Width, Is.GreaterThan(1));
        }

        [Test]
        public void IncomingFire_UsesLastPointForDefense()
        {
            CommandProcessor game = Approach();
            game.Apply(CommandKind.Move, Board.Cell(5, 4));
            Assert.That(game.Snapshot.Points, Is.EqualTo(1));
            Assert.That(Decide(game).Kind, Is.EqualTo(CommandKind.Defend));
        }

        [Test]
        public void LethalThreat_CanRetreatBeyondReplyRange()
        {
            CommandProcessor game = Approach();
            game.Apply(CommandKind.SetHealth, 0, 1);
            BattleCommand command = Decide(game);
            Assert.That(command.Kind, Is.EqualTo(CommandKind.Move));
            Assert.That(Board.Distance(command.Target, game.Snapshot.Ships[5].Cell), Is.GreaterThan(6));
        }

        [Test]
        public void RockCover_CanAttackWithoutLeavingCover()
        {
            Terrain[] cells = new Terrain[Board.Size];
            cells[Board.Cell(6, 1)] = Terrain.Rock;
            CommandProcessor game = Approach(cells);
            Assert.That(CombatRules.LineOfFire(game.Snapshot.Config, game.Snapshot.Ships[5].Stats,
                game.Snapshot.Ships[5].Cell, game.Snapshot.Active.Cell, false).Cover, Is.True);
            BattleCommand command = Decide(game);
            Assert.That(command.Kind, Is.EqualTo(CommandKind.Attack));
            Assert.That(command.Target, Is.EqualTo(5));
        }

        [Test]
        public void SinkingTarget_ReplansForRemainingPoints()
        {
            CommandProcessor game = new CommandProcessor(BattleFixture.Rules(), Team.A, () => 0, true);
            game.Apply(CommandKind.SetHealth, 1, 0);
            game.Apply(CommandKind.SetHealth, 2, 0);
            game.Apply(CommandKind.Move, Board.Cell(5, 1));
            game.Apply(CommandKind.Move, Board.Cell(6, 5));
            game.Apply(CommandKind.Move, Board.Cell(7, 1));
            game.Apply(CommandKind.EndTurn);
            game.Apply(CommandKind.Move, Board.Cell(8, 3));
            game.Apply(CommandKind.EndTurn);
            game.Apply(CommandKind.SetHealth, 4, 1);
            BattleCommand shot = Decide(game);
            if (shot.Kind == CommandKind.Move)
            {
                game.Apply(shot.Kind, shot.Target);
                shot = Decide(game);
            }

            Assert.That(shot.Kind, Is.EqualTo(CommandKind.Attack));
            Assert.That(shot.Target, Is.EqualTo(4));
            game.Apply(shot.Kind, shot.Target);
            Assert.That(game.Snapshot.Ships[4].IsAlive, Is.False);
            Assert.That(game.Snapshot.Team, Is.EqualTo(Team.A));
            Assert.That(game.Snapshot.Points, Is.GreaterThan(0));
            BattleCommand next = Decide(game);
            Assert.That(next.Kind, Is.Not.EqualTo(CommandKind.Attack));
            Assert.That(game.TryExecute(next).Accepted, Is.True);
        }

        [Test]
        public void Inspector_DuelSettingsApplyOnlyToNewMatches()
        {
            var source = AssetDatabase.LoadAssetAtPath<BotWeightsAsset>(
                "Assets/PiratesShipWars/Configs/AI/BotWeights.asset");
            BotWeightsAsset copy = UnityEngine.Object.Instantiate(source);
            try
            {
                CommandProcessor game = Duel();
                WaitPairs(game, 6);
                BotWeights first = copy.Copy();
                using var inspector = new SerializedObject(copy);
                inspector.FindProperty("_startPairs").intValue = 7;
                inspector.FindProperty("_fullPairs").intValue = 9;
                inspector.FindProperty("_riskReduction").floatValue = 0.5f;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                BotWeights next = copy.Copy();
                Assert.That(first.Duel.Pressure(game.Snapshot), Is.EqualTo(1));
                Assert.That(next.Duel.Pressure(game.Snapshot), Is.Zero);
                Assert.That(first.Duel.RiskReduction, Is.EqualTo(0.95).Within(1e-6));
                Assert.That(next.Duel.RiskReduction, Is.EqualTo(0.5));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [TestCase(1, 0.0)]
        [TestCase(2, 0.2)]
        [TestCase(4, 0.6)]
        [TestCase(6, 1.0)]
        [TestCase(14, 1.0)]
        public void DuelPressure_RampsOnlyForTrailingOrTiedShip(int pairs, double pressure)
        {
            CommandProcessor game = Duel();
            WaitPairs(game, pairs);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.EqualTo(pressure).Within(1e-6));
            game.Apply(CommandKind.SetHealth, 5, 65);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.EqualTo(pressure / 2).Within(1e-6));
            game.Apply(CommandKind.SetHealth, 5, 64);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.Zero);
        }

        [Test]
        public void DuelPressure_RequiresOneSurvivorOnEachSideRegardlessOfQueue()
        {
            var game = new CommandProcessor(BattleFixture.Rules(), Team.A, () => 0, true);
            WaitPairs(game, 6);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.Zero);
            game.Apply(CommandKind.SetHealth, 1, 0);
            game.Apply(CommandKind.SetHealth, 2, 0);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.Zero);
            game.Apply(CommandKind.EndTurn);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DuelPressure_ResetsImmediatelyOnDamageButNotOnMiss(bool hit)
        {
            CommandProcessor game = Approach();
            WaitPairs(game, 5);
            BattleSnapshot before = game.Snapshot;
            Assert.That(_weights.Duel.Pressure(before), Is.EqualTo(1));
            BattleSnapshot after = CommandProcessor.Forecast(before,
                BattleCommand.Create(before, CommandKind.Attack, 5), hit);
            Assert.That(after.QuietPairs, Is.EqualTo(6));
            Assert.That(_weights.Duel.Pressure(after), Is.EqualTo(hit ? 0 : 1));
            Assert.That(game.Snapshot, Is.SameAs(before));
        }

        [TestCase(120, false)]
        [TestCase(50, true)]
        public void LastQuietTurn_ProtectsWinButTakesChanceToAvoidDefeat(int health, bool mustFire)
        {
            CommandProcessor game = Approach();
            WaitPairs(game, 13);
            game.Apply(CommandKind.SetHealth, 5, health);
            game.Apply(CommandKind.EndTurn);
            Assert.That(game.Snapshot.Team, Is.EqualTo(Team.B));
            Assert.That(CombatRules.Preview(game.Snapshot, 0).CanAttack, Is.True);
            Assert.That(PlayTurn(game), Is.EqualTo(mustFire));
            Assert.That(game.Snapshot.Result, Is.EqualTo(mustFire ? MatchResult.Ongoing : MatchResult.VictoryB));
        }

        [TestCase(0.0)]
        [TestCase(0.99)]
        public void DuelPressure_LowHealthShipUsesSafeFiringPositionWhenAvailable(double roll)
        {
            CommandProcessor game = WoundedFrigate(roll);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.EqualTo(1));
            Assert.That(Decide(game).Kind, Is.EqualTo(CommandKind.Attack));
            Assert.That(PlayTurn(game), Is.True);
            Assert.That(CombatRules.Preview(game.Snapshot, 4).CanAttack, Is.False);
            Assert.That(Enumerable.Range(0, Board.Size).Any(cell =>
                CombatRules.CanAttackAfterMove(game.Snapshot, cell)), Is.False);
        }

        [Test]
        public void DuelPressure_TakesRiskForWinningShot()
        {
            CommandProcessor game = WoundedFrigate(0);
            game.Apply(CommandKind.SetHealth, 0, 25);
            Assert.That(CombatRules.Preview(game.Snapshot, 0).Damage, Is.LessThan(25));
            Assert.That(Decide(game).Kind, Is.EqualTo(CommandKind.Move));
            Assert.That(PlayTurn(game), Is.True);
            Assert.That(game.Snapshot.Result, Is.EqualTo(MatchResult.VictoryB));
        }

        [Test]
        public void Seed16_TrailingFrigateBreaksStalemate()
        {
            BattleConfig rules = BattleFixture.Rules(order: BattleMap.NeighborOrder.ToArray());
            BattleConfig config = MapGenerator.Generate(16, rules).Config;
            var game = new CommandProcessor(config, 16u, initiative: Team.B);
            while (!game.Snapshot.Finished && game.Snapshot.Turn < 53)
            {
                PlayTurn(game);
            }

            Assert.That(game.Snapshot.QuietPairs, Is.EqualTo(2));
            Assert.That(game.Snapshot.Active.Stats.TypeId, Is.EqualTo("Frigate"));
            Assert.That(game.Snapshot.Active.Health, Is.EqualTo(50));
            Assert.That(PlayTurn(game), Is.True);
        }

        [Test]
        public void DuelPressure_ApproachesWithoutEnteringLethalRangeWhenUnableToShoot()
        {
            CommandProcessor game = FrigateAgainstSloop(0);
            game.Apply(CommandKind.Move, Board.Cell(3, 1));
            game.Apply(CommandKind.EndTurn);
            WaitPairs(game, 6);
            int before = Board.Distance(game.Snapshot.Active.Cell, game.Snapshot.Ships[0].Cell);
            Assert.That(_weights.Duel.Pressure(game.Snapshot), Is.EqualTo(1));
            Assert.That(PlayTurn(game), Is.False);
            Assert.That(Board.Distance(game.Snapshot.Ships[4].Cell, game.Snapshot.Active.Cell), Is.LessThan(before));
            Assert.That(CombatRules.Preview(game.Snapshot, 4).CanAttack, Is.False);
            Assert.That(Enumerable.Range(0, Board.Size).Any(cell =>
                CombatRules.CanAttackAfterMove(game.Snapshot, cell)), Is.False);
        }

        private static CommandProcessor FrigateAgainstSloop(double roll)
        {
            var game = new CommandProcessor(BattleFixture.Rules(), Team.A, () => roll, true);
            foreach (int id in new[] { 1, 2, 3, 5 })
            {
                game.Apply(CommandKind.SetHealth, id, 0);
            }

            game.Apply(CommandKind.SetHealth, 4, 1);
            return game;
        }

        private static CommandProcessor WoundedFrigate(double roll)
        {
            CommandProcessor game = FrigateAgainstSloop(roll);
            game.Apply(CommandKind.Move, Board.Cell(5, 1));
            game.Apply(CommandKind.EndTurn);
            game.Apply(CommandKind.Move, Board.Cell(6, 1));
            game.Apply(CommandKind.EndTurn);
            WaitPairs(game, 5);
            return game;
        }

        private bool PlayTurn(CommandProcessor game)
        {
            bool fired = false;
            int turn = game.Snapshot.Turn;
            while (!game.Snapshot.Finished && game.Snapshot.Turn == turn)
            {
                BattleCommand command = Decide(game);
                fired |= command.Kind == CommandKind.Attack;
                game.Apply(command.Kind, command.Target);
            }

            return fired;
        }

        private static void WaitPairs(CommandProcessor game, int pairs)
        {
            for (int i = 0; i < pairs * 2; i++)
            {
                game.Apply(CommandKind.EndTurn);
            }
        }

        private BattleCommand Decide(CommandProcessor game)
        {
            return _bot.Choose(game.Snapshot, 1000).Value;
        }

        private static CommandProcessor Duel(Terrain[] cells = null)
        {
            CommandProcessor game = new CommandProcessor(BattleFixture.Rules(tiles: cells), Team.A, () => 0, true);
            foreach (int id in new[] { 1, 2, 3, 4 })
            {
                game.Apply(CommandKind.SetHealth, id, 0);
            }

            return game;
        }

        private static CommandProcessor Approach(Terrain[] cells = null)
        {
            CommandProcessor game = Duel(cells);
            game.Apply(CommandKind.Move, Board.Cell(5, 1));
            game.Apply(CommandKind.Move, Board.Cell(8, 1));
            return game;
        }
    }
}
