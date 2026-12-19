using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public sealed class CommandProcessor
    {
        private readonly bool _allowDebug;
        private readonly Team? _human;
        private readonly Func<double> _nextRoll;
        private MatchState _state;

        public CommandProcessor(BattleConfig config, uint seed, bool allowDebug = false, Team? human = null,
            Team? initiative = null)
            : this(config, initiative ?? BattleRandom.Initiative(seed), allowDebug)
        {
            _state.CombatRandom = BattleRandom.Combat(seed);
            _human = human;
        }

        public CommandProcessor(BattleConfig config, Team initiative, Func<double> nextRoll, bool allowDebug = false)
            : this(config, initiative, allowDebug)
        {
            _nextRoll = nextRoll ?? throw new ArgumentNullException(nameof(nextRoll));
        }

        private CommandProcessor(BattleConfig config, Team initiative, bool allowDebug)
        {
            _allowDebug = allowDebug;
            _state = new MatchState(config, initiative);
            List<BattleEvent> events = new List<BattleEvent>();
            TurnRules.Start(_state, events);
            Snapshot = new BattleSnapshot(_state);
            InitialEvents = events.AsReadOnly();
        }

        private CommandProcessor(BattleSnapshot snapshot, bool hit)
        {
            Snapshot = snapshot;
            _state = new MatchState(snapshot);
            _nextRoll = hit ? (Func<double>)(() => 0) : () => 0.999999;
            InitialEvents = Array.Empty<BattleEvent>();
        }

        public static BattleSnapshot Forecast(BattleSnapshot snapshot, BattleCommand command, bool hit = true)
        {
            CommandProcessor simulation = new CommandProcessor(snapshot, hit);
            CommandResult result = simulation.TryExecute(command);
            if (!result.Accepted)
            {
                throw new InvalidOperationException($"Illegal forecast: {command.Kind} ({result.Reason}).");
            }

            return result.Snapshot;
        }

        public BattleSnapshot Snapshot { get; private set; }
        public IReadOnlyList<BattleEvent> InitialEvents { get; }

        public CommandResult TryExecute(BattleCommand command)
        {
            RejectReason reason = Validate(command, out AttackPreview attack);
            if (reason != RejectReason.None)
            {
                return CommandResult.Rejected(Snapshot, reason);
            }

            // Build and validate the whole transition before replacing the live state.
            MatchState next = _state.Copy();
            List<BattleEvent> events = new List<BattleEvent>();
            Apply(next, command, events, attack);
            BattleSnapshot snapshot = new BattleSnapshot(next);
            if (next.Turn == _state.Turn && !snapshot.Finished && !TurnRules.HasAction(snapshot))
            {
                TurnRules.End(next, events);
                snapshot = new BattleSnapshot(next);
            }

            CommandResult result = CommandResult.Applied(snapshot, events);
            _state = next;
            Snapshot = snapshot;
            return result;
        }

        private RejectReason Validate(BattleCommand command, out AttackPreview attack)
        {
            attack = default;
            if (Snapshot.Finished)
            {
                return RejectReason.Finished;
            }

            if (command.Turn != Snapshot.Turn)
            {
                return RejectReason.WrongTurn;
            }

            if (command.Version != Snapshot.Version)
            {
                return RejectReason.StaleVersion;
            }

            if (command.Team != Snapshot.Team || command.Actor != Snapshot.ActiveId)
            {
                return RejectReason.WrongActor;
            }

            switch (command.Kind)
            {
                case CommandKind.Move:
                    return Snapshot.Moves.Validate(command.Target);
                case CommandKind.Attack:
                    attack = CombatRules.Preview(Snapshot, command.Target);
                    return attack.Reason;
                case CommandKind.SetShotOverride:
                    if (!_allowDebug)
                    {
                        return RejectReason.DebugDisabled;
                    }

                    return (uint)command.Value <= (uint)ShotOverride.Miss
                        ? RejectReason.None : RejectReason.InvalidTarget;
                case CommandKind.Swap:
                    return TurnRules.CanSwap(Snapshot) && command.Target == Snapshot.Fleet.Remaining[1]
                        ? RejectReason.None : RejectReason.SwapUnavailable;
                case CommandKind.Defend:
                    return TurnRules.CanDefend(Snapshot) ? RejectReason.None : RejectReason.NotEnoughPoints;
                case CommandKind.EndTurn:
                case CommandKind.Timeout:
                case CommandKind.Surrender:
                    return RejectReason.None;
                case CommandKind.SetHealth:
                    return ValidateHealth(command);
                default:
                    return RejectReason.Unsupported;
            }
        }

        private RejectReason ValidateHealth(BattleCommand command)
        {
            if (!_allowDebug)
            {
                return RejectReason.DebugDisabled;
            }

            if ((uint)command.Target >= Board.ShipCount || !Snapshot.Ships[command.Target].IsAlive)
            {
                return RejectReason.InvalidTarget;
            }

            ShipStats stats = Snapshot.Config.Stats(Snapshot.Ships[command.Target].Class);
            return (uint)command.Value <= stats.MaxHealth ? RejectReason.None : RejectReason.InvalidTarget;
        }

        private void Apply(MatchState state, BattleCommand command, List<BattleEvent> events, AttackPreview attack)
        {
            if (command.Kind == CommandKind.EndTurn)
            {
                TurnRules.End(state, events);
                return;
            }

            state.Version++;
            switch (command.Kind)
            {
                case CommandKind.Move:
                    state.Active.Cell = command.Target;
                    state.Points = Snapshot.Moves.PointsAfter(command.Target);
                    state.Moved = true;
                    state.Committed = true;
                    events.Add(new BattleEvent(state, BattleEventKind.ShipMoved, state.ActiveId,
                        state.Points, Snapshot.Moves.Path(command.Target)));
                    break;
                case CommandKind.Attack:
                    ResolveAttack(state, command.Target, attack, events);
                    break;
                case CommandKind.SetShotOverride:
                    state.ShotOverride = (ShotOverride)command.Value;
                    events.Add(new BattleEvent(state, BattleEventKind.ShotOverrideChanged,
                        state.ActiveId, command.Value));
                    break;
                case CommandKind.Swap:
                    TurnRules.Swap(state, events);
                    break;
                case CommandKind.Defend:
                    state.Points -= state.Config.DefendCost;
                    state.Active.ArmorUntil = state.Turn + 1;
                    events.Add(new BattleEvent(state, BattleEventKind.ArmorChanged,
                        state.ActiveId, state.Active.ArmorUntil));
                    TurnRules.End(state, events);
                    break;
                case CommandKind.Timeout:
                    events.Add(new BattleEvent(state, BattleEventKind.TimedOut, state.ActiveId));
                    TurnRules.End(state, events);
                    break;
                case CommandKind.Surrender:
                    events.Add(new BattleEvent(state, BattleEventKind.Surrendered, state.ActiveId));
                    MatchResult result = (_human ?? state.Team) == Team.A ? MatchResult.VictoryB : MatchResult.VictoryA;
                    TurnRules.Finish(state, result, events);
                    break;
                case CommandKind.SetHealth:
                    state.Ships[command.Target].Health = command.Value;
                    events.Add(new BattleEvent(state, BattleEventKind.HealthChanged, command.Target, command.Value));
                    if (command.Value == 0)
                    {
                        Sink(state, command.Target, events);
                        if (state.ActiveId == command.Target && state.Result == MatchResult.Ongoing)
                        {
                            TurnRules.End(state, events);
                        }
                    }
                    break;
                default:
                    throw new InvalidOperationException("Unhandled battle command.");
            }
        }

        private void ResolveAttack(MatchState state, int target, AttackPreview attack, List<BattleEvent> events)
        {
            BattleRandom random = state.CombatRandom;
            double roll = _nextRoll == null ? random.NextInt(100) / 100.0 : _nextRoll();
            state.CombatRandom = random;
            if (!(roll >= 0 && roll < 1))
            {
                throw new InvalidOperationException("The combat roll must be in [0, 1).");
            }

            bool hit = state.ShotOverride == ShotOverride.Hit
                || (state.ShotOverride == ShotOverride.Normal && roll < attack.Chance / 100.0);
            state.Points -= state.Config.AttackCost;
            state.Fired = true;
            state.Committed = true;
            ShipState enemy = state.Ships[target];
            int damage = hit ? Math.Min(enemy.Health, attack.Damage) : 0;
            enemy.Health -= damage;
            state.PairDamage |= damage > 0;
            events.Add(new BattleEvent(state, BattleEventKind.AttackResolved, state.ActiveId, damage,
                target: target, hit: hit, chance: attack.Chance, healthAfter: enemy.Health));
            if (hit && enemy.ArmorUntil != 0)
            {
                enemy.ArmorUntil = 0;
                events.Add(new BattleEvent(state, BattleEventKind.ArmorChanged, target));
            }

            if (enemy.Health == 0)
            {
                Sink(state, target, events);
            }
        }

        private static void Sink(MatchState state, int id, List<BattleEvent> events)
        {
            int team = id / Board.FleetSize;
            state.Fleets[team].Remaining.Remove(id);
            state.Ships[id].ArmorUntil = 0;
            events.Add(new BattleEvent(state, BattleEventKind.ShipSunk, id));
            int start = team * Board.FleetSize;
            for (int i = start; i < start + Board.FleetSize; i++)
            {
                if (state.Ships[i].Health > 0)
                {
                    return;
                }
            }

            TurnRules.Finish(state, team == 0 ? MatchResult.VictoryB : MatchResult.VictoryA, events);
        }
    }
}
