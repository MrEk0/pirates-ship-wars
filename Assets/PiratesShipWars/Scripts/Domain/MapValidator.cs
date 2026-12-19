using System.Collections.Generic;

namespace PSW.Domain
{
    public static class MapValidator
    {
        public static MapIssue Validate(BattleConfig config)
        {
            Board board = config.Board;
            if (board.Obstacles.Count < 6 || board.Obstacles.Count > 12)
            {
                return MapIssue.ObstacleCount;
            }

            foreach (int cell in board.Obstacles)
            {
                int x = cell % Board.Width;
                if (x < 2 || x >= Board.Width - 2)
                {
                    return MapIssue.StartZone;
                }

                if (board[cell] != board[Board.Size - 1 - cell])
                {
                    return MapIssue.Asymmetry;
                }

                for (int id = 0; id < Board.ShipCount; id++)
                {
                    if (board[cell] == Terrain.Rock && Board.Distance(cell, Board.StartCell(id)) == 1)
                    {
                        return MapIssue.StartingCover;
                    }
                }
            }

            if (!Connected(board))
            {
                return MapIssue.Disconnected;
            }

            if (!HasIndependentRoutes(board))
            {
                return MapIssue.Bottleneck;
            }

            if (!HasCover(config))
            {
                return MapIssue.NoCover;
            }

            return CanAttackOnFirstTurn(config, Team.A) || CanAttackOnFirstTurn(config, Team.B)
                ? MapIssue.OpeningAttack : MapIssue.None;
        }

        private static bool Connected(Board board)
        {
            bool[] visited = new bool[Board.Size];
            Queue<int> frontier = new Queue<int>();
            frontier.Enqueue(0);
            visited[0] = true;
            int reached = 0;
            while (frontier.Count > 0)
            {
                int current = frontier.Dequeue();
                reached++;
                foreach (Direction direction in BattleMap.NeighborOrder)
                {
                    int next = Board.Neighbor(current, direction);
                    if (Board.Contains(next) && !visited[next] && board[next] == Terrain.Water)
                    {
                        visited[next] = true;
                        frontier.Enqueue(next);
                    }
                }
            }

            return reached == Board.Size - board.Obstacles.Count;
        }

        // Split each water cell into two vertices joined by a unit capacity edge.
        // Two augmenting paths in the residual graph guarantee disjoint cells, even after rerouting.
        public static bool HasIndependentRoutes(Board board)
        {
            const int source = Board.Size * 2;
            const int sink = source + 1;
            const int size = sink + 1;
            byte[,] capacity = new byte[size, size];
            for (int cell = 0; cell < Board.Size; cell++)
            {
                if (board[cell] != Terrain.Water)
                {
                    continue;
                }

                int entry = cell * 2;
                capacity[entry, entry + 1] = 1;
                int x = cell % Board.Width;
                if (x < 2)
                {
                    capacity[source, entry] = 1;
                }
                else if (x >= Board.Width - 2)
                {
                    capacity[entry + 1, sink] = 1;
                }

                foreach (Direction direction in BattleMap.NeighborOrder)
                {
                    int to = Board.Neighbor(cell, direction);
                    if (Board.Contains(to) && board[to] == Terrain.Water)
                    {
                        capacity[entry + 1, to * 2] = 2;
                    }
                }
            }

            int[] queue = new int[size];
            int[] parent = new int[size];
            for (int path = 0; path < 2; path++)
            {
                System.Array.Fill(parent, -1);
                queue[0] = source;
                parent[source] = source;
                int tail = 1;
                for (int head = 0; head < tail && parent[sink] < 0; head++)
                {
                    int node = queue[head];
                    for (int to = 0; to < size; to++)
                    {
                        if (parent[to] < 0 && capacity[node, to] > 0)
                        {
                            parent[to] = node;
                            queue[tail++] = to;
                        }
                    }
                }

                if (parent[sink] < 0)
                {
                    return false;
                }

                for (int to = sink; to != source; to = parent[to])
                {
                    capacity[parent[to], to]--;
                    capacity[to, parent[to]]++;
                }
            }

            return true;
        }

        private static bool HasCover(BattleConfig config)
        {
            ShipStats longestRange = config.Stats(0);
            for (int slot = 1; slot < Board.FleetSize; slot++)
            {
                if (config.Stats(slot).Range > longestRange.Range)
                {
                    longestRange = config.Stats(slot);
                }
            }

            Board board = config.Board;
            foreach (int rock in board.Obstacles)
            {
                if (board[rock] != Terrain.Rock)
                {
                    continue;
                }

                foreach (Direction direction in BattleMap.NeighborOrder)
                {
                    int target = Board.Neighbor(rock, direction);
                    if (!Board.Contains(target) || board[target] != Terrain.Water)
                    {
                        continue;
                    }

                    for (int from = 0; from < Board.Size; from++)
                    {
                        if (CombatRules.LineOfFire(config, longestRange, from, target, false).Cover)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool CanAttackOnFirstTurn(BattleConfig config, Team team)
        {
            CommandProcessor game = new CommandProcessor(config, team, () => 0);
            if (OpeningAttack(game.Snapshot))
            {
                return true;
            }

            if (!TurnRules.CanSwap(game.Snapshot))
            {
                return false;
            }

            game.TryExecute(BattleCommand.Create(game.Snapshot, CommandKind.Swap, game.Snapshot.Fleet.Remaining[1]));
            return OpeningAttack(game.Snapshot);
        }

        private static bool OpeningAttack(BattleSnapshot state)
        {
            if (CombatRules.HasTarget(state, state.Active.Cell, state.Points))
            {
                return true;
            }

            for (int cell = 0; cell < Board.Size; cell++)
            {
                if (CombatRules.CanAttackAfterMove(state, cell))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
