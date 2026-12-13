using System;
using System.Diagnostics;
using PSW.Domain;

namespace PSW.AI
{
    public sealed class BotPlanner
    {
        private readonly BotWeights _weights;

        public BotPlanner(BotWeights weights)
        {
            _weights = weights;
        }

        /// <summary>Evaluates entire activations. Only the next command survives a snapshot change.</summary>
        public BattleCommand? Choose(BattleSnapshot snapshot, double budgetMilliseconds = 90)
        {
            if (snapshot.Finished)
            {
                return null;
            }

            return new Search(snapshot, _weights, budgetMilliseconds).Choose();
        }

        private readonly struct Score
        {
            internal Score(double utility, double damage, double risk)
            {
                Utility = utility;
                Damage = damage;
                Risk = risk;
            }

            internal double Utility { get; }
            internal double Damage { get; }
            internal double Risk { get; }

            internal static Score Expected(Score hit, Score miss, double chance)
            {
                return new Score(hit.Utility * chance + miss.Utility * (1 - chance),
                    hit.Damage * chance + miss.Damage * (1 - chance),
                    hit.Risk * chance + miss.Risk * (1 - chance));
            }

            internal bool Beats(Score best)
            {
                if (Math.Abs(Utility - best.Utility) > 1e-9)
                {
                    return Utility > best.Utility;
                }

                return Damage > best.Damage || (Damage == best.Damage && Risk < best.Risk);
            }
        }

        private sealed class Search
        {
            private const double MaxDamage = 120.0;
            private readonly BattleSnapshot _root;
            private readonly BotWeights _weights;
            private readonly FiringDistances _distances;
            private readonly long _deadline;

            internal Search(BattleSnapshot root, BotWeights weights, double milliseconds)
            {
                _root = root;
                _weights = weights;
                _distances = new FiringDistances(root);
                _deadline = Stopwatch.GetTimestamp() + (long)(Stopwatch.Frequency * (milliseconds / 1000));
            }

            private bool Expired => Stopwatch.GetTimestamp() >= _deadline;

            internal BattleCommand Choose()
            {
                FindBest(_root, out BattleCommand command);
                return command;
            }

            private Score FindBest(BattleSnapshot state, out BattleCommand choice)
            {
                // Stable ties prefer passing, then actions without swap, then lower target/cell IDs.
                choice = BattleCommand.Create(state, CommandKind.EndTurn);
                if (Expired)
                {
                    return default;
                }

                Score best = Continue(state, choice);
                if (TurnRules.CanDefend(state))
                {
                    Consider(state, CommandKind.Defend, -1, ref choice, ref best);
                }

                for (int id = 0; id < Board.ShipCount && !Expired; id++)
                {
                    AttackPreview attack = CombatRules.Preview(state, id);
                    if (attack.CanAttack)
                    {
                        Consider(state, CommandKind.Attack, id, ref choice, ref best, attack.Chance);
                    }
                }

                if (state.Moves.Count > 0)
                {
                    for (int cell = 0; cell < Board.Size && !Expired; cell++)
                    {
                        if (state.Moves.Cost(cell) > 0)
                        {
                            Consider(state, CommandKind.Move, cell, ref choice, ref best);
                        }
                    }
                }

                if (TurnRules.CanSwap(state) && !Expired)
                {
                    Consider(state, CommandKind.Swap, state.Fleet.Remaining[1], ref choice, ref best);
                }

                return best;
            }

            private void Consider(BattleSnapshot state, CommandKind kind, int target,
                ref BattleCommand choice, ref Score best, int chance = 100)
            {
                BattleCommand command = BattleCommand.Create(state, kind, target);
                Score candidate = Continue(state, command);
                if (kind == CommandKind.Attack && chance < 100 && !Expired)
                {
                    candidate = Score.Expected(candidate, Continue(state, command, false), chance / 100.0);
                }

                if (!Expired && candidate.Beats(best))
                {
                    best = candidate;
                    choice = command;
                }
            }

            private Score Continue(BattleSnapshot state, BattleCommand command, bool hit = true)
            {
                BattleSnapshot after = CommandProcessor.Forecast(state, command, hit);
                if (!after.Finished && after.Turn == state.Turn)
                {
                    return FindBest(after, out _);
                }

                int actor = command.Kind == CommandKind.Swap ? command.Target : state.ActiveId;
                bool fired = state.Fired || command.Kind == CommandKind.Attack;
                return Evaluate(after, actor, fired);
            }

            private Score Evaluate(BattleSnapshot after, int actorId, bool fired)
            {
                ShipSnapshot actor = after.Ships[actorId];
                ShipSnapshot before = _root.Ships[actorId];
                double damage = 0;
                double sunk = 0;
                int blocked = 0;
                for (int i = 0; i < Board.ShipCount; i++)
                {
                    ShipSnapshot ship = _root.Ships[i];
                    if (!ship.IsAlive)
                    {
                        continue;
                    }

                    if (ship.Team != actor.Team)
                    {
                        damage += ship.Health - after.Ships[i].Health;
                        if (!after.Ships[i].IsAlive)
                        {
                            sunk++;
                        }
                    }
                    else if (ship.Id != actorId)
                    {
                        blocked += Board.Distance(ship.Cell, actor.Cell) == 1 ? 1 : 0;
                        blocked -= Board.Distance(ship.Cell, before.Cell) == 1 ? 1 : 0;
                    }
                }

                double reply = 0;
                if (!after.Finished)
                {
                    reply = Threat(after, actor);
                    if (TurnRules.CanSwap(after))
                    {
                        BattleCommand swap = BattleCommand.Create(after, CommandKind.Swap, after.Fleet.Remaining[1]);
                        reply = Math.Max(reply, Threat(CommandProcessor.Forecast(after, swap), actor));
                    }
                }

                double utility = damage / MaxDamage * _weights.Damage + sunk * _weights.Sink - reply;
                utility -= Math.Max(0, blocked) / 4.0 * _weights.Blocking;
                if (actorId != _root.ActiveId)
                {
                    utility -= _weights.Swap;
                }

                if (before.Cell != actor.Cell)
                {
                    if (!fired)
                    {
                        utility += _distances.Progress(actor) * _weights.Approach;
                    }

                    foreach (int previous in before.EndCells)
                    {
                        if (actor.Cell == previous)
                        {
                            utility -= _weights.Repeat;
                            break;
                        }
                    }
                }

                return new Score(utility, damage, reply);
            }

            private double Threat(BattleSnapshot enemy, ShipSnapshot target)
            {
                double worst = Cost(CombatRules.Preview(enemy, target.Id), target.Health);
                for (int cell = 0; cell < Board.Size; cell++)
                {
                    if (enemy.Moves.PointsAfter(cell) >= enemy.Config.AttackCost)
                    {
                        AttackPreview shot = CombatRules.PreviewAfterMove(enemy, cell, target.Id);
                        worst = Math.Max(worst, Cost(shot, target.Health));
                    }
                }

                return worst;
            }

            private double Cost(AttackPreview shot, int hp)
            {
                if (!shot.CanAttack)
                {
                    return 0;
                }

                double loss = shot.Damage >= hp ? _weights.Loss : 0;
                return shot.Chance / 100.0 * (_weights.Risk * Math.Min(hp, shot.Damage) / MaxDamage + loss);
            }
        }
    }
}
