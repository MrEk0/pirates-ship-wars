using System;
using System.Collections.Generic;
using PSW.Domain;

namespace PSW.AI
{
    internal sealed class FiringDistances
    {
        private readonly BattleSnapshot _initial;
        private readonly int[][] _fields = new int[Board.ShipCount][];

        internal FiringDistances(BattleSnapshot initial)
        {
            _initial = initial;
        }

        internal double Progress(ShipSnapshot actor, bool lethalApproach = false)
        {
            int[] distances = _fields[actor.Id] ??= Build(actor);
            int start = _initial.Ships[actor.Id].Cell;
            // A longer approach without a shot is worth at most one step under lethal fire.
            int steps = Math.Clamp(distances[start] - distances[actor.Cell], -Board.Width, lethalApproach ? 1 : Board.Width);
            return steps / (double)Board.Width;
        }

        // One reverse BFS per possible actor. Every unobstructed firing position is a source.
        private int[] Build(ShipSnapshot actor)
        {
            int[] distances = new int[Board.Size];
            Array.Fill(distances, Board.Size);
            Queue<int> queue = new Queue<int>();
            for (int cell = 0; cell < Board.Size; cell++)
            {
                if (!Free(cell, actor.Id))
                {
                    continue;
                }

                foreach (ShipSnapshot enemy in _initial.Ships)
                {
                    if (enemy.IsAlive && enemy.Team != actor.Team
                        && CombatRules.LineOfFire(_initial.Config, actor.Stats, cell,
                            enemy.Cell, enemy.IsArmored).CanAttack)
                    {
                        distances[cell] = 0;
                        queue.Enqueue(cell);
                        break;
                    }
                }
            }

            while (queue.Count > 0)
            {
                int from = queue.Dequeue();
                foreach (Direction direction in _initial.Config.NeighborOrder)
                {
                    int next = Board.Neighbor(from, direction);
                    if (Board.Contains(next) && distances[next] == Board.Size && Free(next, actor.Id))
                    {
                        distances[next] = distances[from] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return distances;
        }

        private bool Free(int cell, int actor)
        {
            int occupant = _initial.Occupant(cell);
            return (occupant < 0 || occupant == actor) && _initial.Config.Board[cell] == Terrain.Water;
        }
    }
}
