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

        [SetUp]
        public void Setup()
        {
            BotWeightsAsset asset = AssetDatabase.LoadAssetAtPath<BotWeightsAsset>(
                "Assets/PiratesShipWars/Configs/AI/BotWeights.asset");
            _bot = new BotPlanner(asset.Copy());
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
            Assert.That(CombatRules.LineOfFire(game.Snapshot.Config, ShipClass.Galleon,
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
