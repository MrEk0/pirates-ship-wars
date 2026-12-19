#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using PSW.AI;
using PSW.Application;
using PSW.Domain;
using PSW.Unity;
using UnityEditor;

namespace PSW.Tests.EditMode
{
    public sealed class PairedMatchTests
    {
        private const string Root = "Assets/PiratesShipWars/Configs/";
        private const string Output = PlaytestSeries.DirectoryPath;
        private const int MapCount = 100;

        private enum BluePolicy
        {
            Standard,
            Hold,
            Retreat,
            SkipDefense
        }

        private sealed class Clock : IMatchClock
        {
            public double Seconds { get; set; }
        }

        [TestCase(0u, "BotVsBot.csv")]
        [TestCase(100u, "Validation.csv")]
        [Category("M4")]
        public void RunMirroredSeries(uint startSeed, string filename)
        {
            BattleRulesAsset rules = AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(Root + "Rules/BattleRules.asset");
            BotWeightsAsset weights = AssetDatabase.LoadAssetAtPath<BotWeightsAsset>(Root + "AI/BotWeights.asset");
            BattleConfig template = rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder);
            List<string> rows = new List<string> { MatchMetrics.Header };
            List<double> timings = new List<double>();
            for (uint seed = startSeed; seed < startSeed + MapCount; seed++)
            {
                BattleConfig config = MapGenerator.Generate(seed, template).Config;
                foreach (Team first in new[] { Team.A, Team.B })
                {
                    MatchMetrics match = Duel(seed, first, config, weights);
                    rows.Add(match.Csv(false));
                    timings.AddRange(match.Decisions);
                }
            }

            timings.Sort();
            Directory.CreateDirectory(Output);
            File.WriteAllLines(Path.Combine(Output, filename), rows);
            TestContext.WriteLine($"maps={MapCount} games={rows.Count - 1} decisions={timings.Count} "
                + $"medianMs={timings[timings.Count / 2]:F4} p95Ms={timings[(timings.Count * 95 - 1) / 100]:F4} "
                + $"maxMs={timings[timings.Count - 1]:F4} over100ms={timings.FindAll(t => t > 100).Count}");
        }

        [Test, Category("M4")]
        public void CompareBluePoliciesAgainstUnchangedBot()
        {
            var rules = AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(Root + "Rules/BattleRules.asset");
            var weights = AssetDatabase.LoadAssetAtPath<BotWeightsAsset>(Root + "AI/BotWeights.asset");
            BattleConfig template = rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder);
            List<string> rows = new List<string> { "bluePolicy," + MatchMetrics.Header };
            for (uint seed = 0; seed < 20; seed++)
            {
                BattleConfig config = MapGenerator.Generate(seed, template).Config;
                foreach (Team first in new[] { Team.A, Team.B })
                {
                    foreach (BluePolicy policy in Enum.GetValues(typeof(BluePolicy)))
                    {
                        MatchMetrics match = Duel(seed, first, config, weights, policy);
                        rows.Add(policy + "," + match.Csv(false));
                    }
                }
            }

            Directory.CreateDirectory(Output);
            File.WriteAllLines(Path.Combine(Output, "Policies.csv"), rows);
        }

        [Test]
        public void Series_WritesOnlyCompletePairsInOrderAndRejectsDuplicateSlots()
        {
            string path = Path.Combine(Output, $"Series-check-{Guid.NewGuid():N}.csv");
            try
            {
                Assert.That(PlaytestSeries.Count(path), Is.Zero);
                for (int slot = 0; slot < PlaytestSeries.Matches; slot++)
                {
                    uint seed = PlaytestSeries.Seed(slot);
                    Team first = PlaytestSeries.Initiative(slot);
                    Assert.That(seed, Is.EqualTo(slot / 2));
                    if (slot % 2 == 1)
                    {
                        Assert.That(first, Is.Not.EqualTo(PlaytestSeries.Initiative(slot - 1)));
                    }

                    var game = new CommandProcessor(BattleFixture.Rules(), seed, human: Team.A, initiative: first);
                    var metrics = new MatchMetrics(seed, game.Snapshot);
                    Assert.Throws<InvalidOperationException>(() => PlaytestSeries.Save(path, slot, metrics));
                    metrics.Record(game.Apply(CommandKind.Surrender));
                    PlaytestSeries.Save(path, slot, metrics);
                    Assert.Throws<IOException>(() => PlaytestSeries.Save(path, slot, metrics));
                    Assert.That(PlaytestSeries.Count(path), Is.EqualTo(slot + 1));
                }

                string[] lines = File.ReadAllLines(path);
                Assert.That(lines.Length, Is.EqualTo(PlaytestSeries.Matches + 1));
                Assert.That(lines[0], Is.EqualTo(MatchMetrics.Header));
                Assert.That(lines[1], Does.StartWith("HumanVsBot,0,1,A,VictoryB,Surrender,"));
                Assert.That(lines[2], Does.StartWith("HumanVsBot,0,1,B,VictoryB,Surrender,"));
                File.AppendAllText(path, "incomplete");
                Assert.Throws<IOException>(() => PlaytestSeries.Count(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestCase(7u, Team.A)]
        [TestCase(7u, Team.B)]
        public void FixedDuel_ReproducesOutcomeAndMetrics(uint seed, Team first)
        {
            var rules = AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(Root + "Rules/BattleRules.asset");
            var weights = AssetDatabase.LoadAssetAtPath<BotWeightsAsset>(Root + "AI/BotWeights.asset");
            BattleConfig config = MapGenerator.Generate(seed,
                rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder)).Config;
            string[] a = Duel(seed, first, config, weights).Csv(false).Split(',');
            string[] b = Duel(seed, first, config, weights).Csv(false).Split(',');
            string[] header = MatchMetrics.Header.Split(',');
            Assert.That(a.Length, Is.EqualTo(header.Length));
            Assert.That(a[3], Is.EqualTo(first.ToString()));
            for (int i = 0; i < header.Length; i++)
            {
                if (!header[i].EndsWith("Ms", StringComparison.Ordinal))
                {
                    Assert.That(a[i], Is.EqualTo(b[i]), header[i]);
                }
            }
        }

        private static MatchMetrics Duel(uint seed, Team first, BattleConfig config, BotWeightsAsset weights,
            BluePolicy policy = BluePolicy.Standard)
        {
            Clock clock = new Clock();
            BotPlanner[] bots = { new BotPlanner(weights.Copy()), new BotPlanner(weights.Copy()) };
            CommandProcessor game = new CommandProcessor(config, seed, initiative: first);
            using BattleSession session = new BattleSession(game, clock);
            MatchMetrics metrics = new MatchMetrics(seed, session.Snapshot);
            session.Changed += metrics.Record;
            Stopwatch watch = new Stopwatch();
            int commands = 0;
            while (!session.Snapshot.Finished)
            {
                BattleSnapshot before = session.Snapshot;
                if (++commands > 2 * config.PairLimit * (config.ActionPoints + 1))
                {
                    Assert.Fail($"Command guard exceeded on seed {seed}, first {first}, turn {before.Turn}.");
                }

                clock.Seconds += 0.125;
                session.Tick();
                BattleCommand? choice;
                if (before.Team == Team.A && (policy == BluePolicy.Hold || policy == BluePolicy.Retreat))
                {
                    choice = ScriptedOrder(before, policy);
                }
                else
                {
                    watch.Restart();
                    choice = bots[(int)before.Team].Choose(before);
                    watch.Stop();
                    metrics.Decision(watch.Elapsed.TotalMilliseconds);
                    if (before.Team == Team.A && policy == BluePolicy.SkipDefense && choice?.Kind == CommandKind.Defend)
                    {
                        choice = BattleCommand.Create(before, CommandKind.EndTurn);
                    }
                }

                if (!choice.HasValue || !ReferenceEquals(before, session.Snapshot))
                {
                    Assert.Fail($"Invalid planning on seed {seed}, first {first}, turn {before.Turn}.");
                }

                CommandResult result = session.Submit(choice.Value);
                if (!result.Accepted || result.Snapshot.Version <= before.Version || metrics.Commands != commands)
                {
                    Assert.Fail($"Seed {seed}, first {first}, turn {before.Turn}, {choice.Value.Kind}: {result.Reason}.");
                }

                CheckSnapshot(session.Snapshot, seed, first);
            }

            return metrics;
        }

        // Probe policies choose legal commands only. Neither the rules nor the opponent are modified.
        private static BattleCommand ScriptedOrder(BattleSnapshot state, BluePolicy policy)
        {
            int best = 0;
            int target = -1;
            for (int id = Board.FleetSize; id < Board.ShipCount; id++)
            {
                AttackPreview shot = CombatRules.Preview(state, id);
                int value = shot.Chance * Math.Min(state.Ships[id].Health, shot.Damage);
                if (shot.CanAttack && value > best)
                {
                    target = id;
                    best = value;
                }
            }

            if (target >= 0)
            {
                return BattleCommand.Create(state, CommandKind.Attack, target);
            }

            if (policy == BluePolicy.Retreat && state.Moves.Count > 0)
            {
                int distance = NearestOpponent(state, state.Active.Cell);
                int destination = -1;
                for (int cell = 0; cell < Board.Size; cell++)
                {
                    if (state.Moves.Cost(cell) > 0)
                    {
                        int gap = NearestOpponent(state, cell);
                        if (gap > distance)
                        {
                            destination = cell;
                            distance = gap;
                        }
                    }
                }

                if (destination >= 0)
                {
                    return BattleCommand.Create(state, CommandKind.Move, destination);
                }
            }

            return BattleCommand.Create(state, TurnRules.CanDefend(state) ? CommandKind.Defend : CommandKind.EndTurn);
        }

        private static int NearestOpponent(BattleSnapshot state, int cell)
        {
            int distance = Board.Size;
            for (int id = Board.FleetSize; id < Board.ShipCount; id++)
            {
                ShipSnapshot opponent = state.Ships[id];
                if (opponent.IsAlive)
                {
                    distance = Math.Min(distance, Board.Distance(cell, opponent.Cell));
                }
            }

            return distance;
        }

        private static void CheckSnapshot(BattleSnapshot state, uint seed, Team first)
        {
            void Fail(string reason)
            {
                Assert.Fail($"Seed {seed}, first {first}, turn {state.Turn}, version {state.Version}: {reason}.");
            }

            if (state.Turn > 2 * state.Config.PairLimit || state.Pairs > state.Config.PairLimit
                || state.QuietPairs > state.Config.QuietLimit || state.Points < 0
                || state.Points > state.Config.ActionPoints || (state.Finished && state.Points != 0))
            {
                Fail("Time or action bound");
            }

            for (int id = 0; id < Board.ShipCount; id++)
            {
                ShipSnapshot ship = state.Ships[id];
                if (ship.Health < 0 || ship.Health > state.Config.Stats(ship.Class).MaxHealth
                    || (ship.IsAlive && (!Board.Contains(ship.Cell) || state.Config.Board[ship.Cell] != Terrain.Water
                    || state.Occupant(ship.Cell) != id)))
                {
                    Fail("Health or occupancy");
                }
            }

            int queued = 0;
            for (int side = 0; side < state.Fleets.Count; side++)
            {
                var queue = state.Fleets[side].Remaining;
                for (int i = 0; i < queue.Count; i++)
                {
                    int id = queue[i];
                    if (id / Board.FleetSize != side || !state.Ships[id].IsAlive || (queued & (1 << id)) != 0)
                    {
                        Fail("Queue");
                    }

                    queued |= 1 << id;
                }
            }

            if (!state.Finished && (state.Fleet.Remaining.Count == 0 || state.Fleet.Remaining[0] != state.ActiveId
                || state.Active.Team != state.Team || state.Pairs >= state.Config.PairLimit
                || state.QuietPairs >= state.Config.QuietLimit))
            {
                Fail("Active ship or match limit");
            }
        }
    }
}
#endif
