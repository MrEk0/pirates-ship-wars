using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class MapGeneratorTests
    {
        [Test]
        public void ThousandSeeds_AreValidAndRepeatable()
        {
            BattleConfig fallback = BattleFixture.Rules().WithBoard(BattleMap.Create());
            int backups = 0;
            int[] counts = new int[Enum.GetValues(typeof(MapIssue)).Length];
            HashSet<string> boards = new HashSet<string>();
            for (uint seed = 0; seed < 1000; seed++)
            {
                GeneratedMap first = MapGenerator.Generate(seed, fallback);
                GeneratedMap second = MapGenerator.Generate(seed, fallback);
                Assert.That(first.Seed, Is.EqualTo(seed));
                Assert.That(first.Version, Is.EqualTo(1));
                Assert.That(MapValidator.Validate(first.Config), Is.EqualTo(MapIssue.None), "Seed " + seed);
                Assert.That(second.Rejections, Is.EqualTo(first.Rejections));
                Assert.That(second.UsedFallback, Is.EqualTo(first.UsedFallback));
                string cells = Encode(first.Config.Board);
                Assert.That(Encode(second.Config.Board), Is.EqualTo(cells));
                boards.Add(cells);
                foreach (MapIssue issue in first.Rejections)
                {
                    counts[(int)issue]++;
                }

                if (first.UsedFallback)
                {
                    backups++;
                }
            }

            Assert.That(boards.Count, Is.GreaterThan(1));
            TestContext.WriteLine($"Unique={boards.Count}, fallback={backups}/1000");
            foreach (MapIssue reason in Enum.GetValues(typeof(MapIssue)))
            {
                TestContext.WriteLine($"{reason}={counts[(int)reason]}");
            }
        }

        [Test]
        public void Rematch_RerollsDuplicateLayoutAndPreservesSeedReproduction()
        {
            BattleConfig fallback = BattleFixture.Rules().WithBoard(BattleMap.Create());
            Dictionary<string, GeneratedMap> seen = new Dictionary<string, GeneratedMap>();
            for (uint seed = 0; seed < 1000; seed++)
            {
                GeneratedMap current = MapGenerator.Generate(seed, fallback);
                string cells = Encode(current.Config.Board);
                if (seen.TryGetValue(cells, out GeneratedMap previous))
                {
                    GeneratedMap next = MapGenerator.Rematch(seed, fallback, previous);
                    Assert.That(next.Seed, Is.Not.EqualTo(seed));
                    Assert.That(next.Seed, Is.Not.EqualTo(previous.Seed));
                    Assert.That(Encode(next.Config.Board), Is.Not.EqualTo(cells));
                    Assert.That(Encode(MapGenerator.Generate(next.Seed, fallback).Config.Board),
                        Is.EqualTo(Encode(next.Config.Board)));
                    return;
                }

                seen.Add(cells, current);
            }

            Assert.Fail("No duplicate layout in the generator v1 sample.");
        }

        [Test]
        public void ExhaustedAttempts_ValidateFallbackAndRejectInvalidOne()
        {
            BattleConfig fallback = BattleFixture.Rules().WithBoard(BattleMap.Create());
            Assert.That(MapGenerator.Generate(4, fallback, 0).UsedFallback, Is.True);
            Assert.Throws<InvalidOperationException>(() => MapGenerator.Generate(0, BattleFixture.Rules(), 0));
        }

        [Test]
        public void NarrowPass_IsNotTwoRoutes()
        {
            Terrain[] cells = new Terrain[Board.Size];
            for (int y = 1; y < Board.Height; y++)
            {
                cells[Board.Cell(4, y)] = Terrain.Island;
            }

            Assert.That(MapValidator.HasIndependentRoutes(new Board(cells)), Is.False);
            cells[Board.Cell(4, 6)] = Terrain.Water;
            Assert.That(MapValidator.HasIndependentRoutes(new Board(cells)), Is.True);
        }

        private static string Encode(Board board)
        {
            return string.Concat(Enumerable.Range(0, Board.Size).Select(cell => ((int)board[cell]).ToString()));
        }
    }
}
