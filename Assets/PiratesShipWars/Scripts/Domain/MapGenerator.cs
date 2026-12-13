using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public static class MapGenerator
    {
        public const int Version = 1;
        public const int AttemptLimit = 30;

        // R = rock, I = island. Empty cells inside a template stay navigable.
        private static readonly string[][] _templates =
        {
            new[] { "R" },
            new[] { "RR" },
            new[] { "RI", ".R" },
            new[] { "R.R", "III" },
            new[] { "I" },
            new[] { "I.R", "...", ".I." }
        };

        public static GeneratedMap Generate(uint seed, BattleConfig fallback, int attempts = AttemptLimit)
        {
            if (attempts < 0 || attempts > AttemptLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(attempts));
            }

            List<MapIssue> failures = new List<MapIssue>();
            for (uint attempt = 0; attempt < attempts; attempt++)
            {
                BattleRandom random = BattleRandom.Map(seed, attempt);
                Board board = Candidate(ref random);
                if (board == null)
                {
                    failures.Add(MapIssue.Placement);
                    continue;
                }

                BattleConfig config = fallback.WithBoard(board);
                MapIssue issue = MapValidator.Validate(config);
                if (issue == MapIssue.None)
                {
                    return new GeneratedMap(seed, config, failures, false);
                }

                failures.Add(issue);
            }

            MapIssue error = MapValidator.Validate(fallback);
            if (error != MapIssue.None)
            {
                throw new InvalidOperationException($"Invalid fallback map for seed {seed}: {error}.");
            }

            return new GeneratedMap(seed, fallback, failures, true);
        }

        public static GeneratedMap Rematch(uint seed, BattleConfig fallback, GeneratedMap previous)
        {
            // Only reroll a successful duplicate. Each seed must still reproduce its own result.
            const int maxRerolls = 3;
            for (int retry = 0; ; retry++)
            {
                if (seed == previous.Seed)
                {
                    seed = unchecked(seed + 1);
                }

                GeneratedMap map = Generate(seed, fallback);
                if (map.UsedFallback || retry == maxRerolls || !map.Config.Board.SameLayout(previous.Config.Board))
                {
                    return map;
                }

                seed = unchecked(seed + 1);
            }
        }

        private static Board Candidate(ref BattleRandom random)
        {
            Terrain[] cells = new Terrain[Board.Size];
            int count = 2 + random.NextInt(2);
            int[] positions = new int[Board.Size];
            for (int i = 0; i < count; i++)
            {
                string[] pattern = _templates[random.NextInt(_templates.Length)];
                int rotation = random.NextInt(4);
                for (int turn = 0; turn < rotation; turn++)
                {
                    pattern = Rotate(pattern);
                }

                int valid = 0;
                for (int y = 0; y + pattern.Length <= Board.Height; y++)
                {
                    for (int x = 2; x + pattern[0].Length <= Board.Width / 2; x++)
                    {
                        int origin = Board.Cell(x, y);
                        if (TryPlace(cells, pattern, origin, false))
                        {
                            positions[valid++] = origin;
                        }
                    }
                }

                if (valid == 0)
                {
                    return null;
                }

                TryPlace(cells, pattern, positions[random.NextInt(valid)], true);
            }

            return new Board(cells);
        }

        private static string[] Rotate(string[] pattern)
        {
            string[] rotated = new string[pattern[0].Length];
            for (int y = 0; y < rotated.Length; y++)
            {
                char[] row = new char[pattern.Length];
                for (int x = 0; x < row.Length; x++)
                {
                    row[x] = pattern[row.Length - 1 - x][y];
                }

                rotated[y] = new string(row);
            }

            return rotated;
        }

        private static bool TryPlace(Terrain[] cells, string[] pattern, int origin, bool write)
        {
            for (int y = 0; y < pattern.Length; y++)
            {
                for (int x = 0; x < pattern[y].Length; x++)
                {
                    char tile = pattern[y][x];
                    if (tile == '.')
                    {
                        continue;
                    }

                    int cell = origin + y * Board.Width + x;
                    if (cells[cell] != Terrain.Water)
                    {
                        return false;
                    }

                    if (write)
                    {
                        cells[cell] = tile == 'R' ? Terrain.Rock : Terrain.Island;
                        cells[Board.Size - 1 - cell] = cells[cell];
                    }
                }
            }

            return true;
        }
    }
}
