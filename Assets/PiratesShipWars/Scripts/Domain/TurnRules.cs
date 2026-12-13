using System;
using System.Collections.Generic;

namespace PSW.Domain
{
    public static class TurnRules
    {
        public static bool CanSwap(BattleSnapshot state)
        {
            FleetSnapshot fleet = state.Fleet;
            return !state.Finished && !state.Committed && !fleet.SwapUsed && fleet.Remaining.Count >= 2
                && fleet.Remaining[1] != fleet.LastActivated && state.Points >= state.Config.SwapCost;
        }

        public static bool CanDefend(BattleSnapshot state)
        {
            return !state.Finished && state.Points >= state.Config.DefendCost;
        }

        public static bool HasAction(BattleSnapshot state)
        {
            return !state.Finished && (CanDefend(state) || CanSwap(state) || state.Moves.Count > 0
                || CombatRules.HasTarget(state, state.Active.Cell, state.Points));
        }

        internal static void Start(MatchState state, List<BattleEvent> events)
        {
            FleetState fleet = state.Fleet;
            if (fleet.Remaining.Count == 0)
            {
                Rebuild(state, state.Team);
            }

            if (fleet.Remaining.Count == 0 || state.Ships[fleet.Remaining[0]].Health <= 0)
            {
                throw new InvalidOperationException("The fleet has no valid active ship.");
            }

            state.Turn++;
            state.Version++;
            state.ActiveId = fleet.Remaining[0];
            state.Points = state.Config.ActionPoints;
            state.Moved = false;
            state.Fired = false;
            state.Committed = false;
            events.Add(new BattleEvent(state, BattleEventKind.TurnStarted, state.ActiveId, state.Points));
        }

        private static void Rebuild(MatchState state, Team team)
        {
            FleetState fleet = state.Fleets[(int)team];
            int start = (int)team * Board.FleetSize;
            for (int id = start; id < start + Board.FleetSize; id++)
            {
                if (state.Ships[id].Health > 0)
                {
                    fleet.Remaining.Add(id);
                }
            }

            if (fleet.Remaining.Count > 1 && fleet.Remaining[0] == fleet.LastActivated)
            {
                fleet.Remaining.RemoveAt(0);
                fleet.Remaining.Add(fleet.LastActivated);
            }

            fleet.SwapUsed = false;
            fleet.Cycle++;
        }

        internal static void Swap(MatchState state, List<BattleEvent> events)
        {
            List<int> queue = state.Fleet.Remaining;
            (queue[0], queue[1]) = (queue[1], queue[0]);
            state.ActiveId = queue[0];
            state.Points -= state.Config.SwapCost;
            state.Fleet.SwapUsed = true;
            state.Committed = true;
            events.Add(new BattleEvent(state, BattleEventKind.QueueSwapped, state.ActiveId, state.Points));
        }

        internal static void End(MatchState state, List<BattleEvent> events)
        {
            state.Version++;
            state.Fleet.Remaining.Remove(state.ActiveId);
            state.Fleet.LastActivated = state.ActiveId;
            List<int> history = state.Active.EndCells;
            if (history.Count == 2)
            {
                history.RemoveAt(0);
            }

            history.Add(state.Active.Cell);
            state.Points = 0;
            events.Add(new BattleEvent(state, BattleEventKind.TurnEnded, state.ActiveId));
            foreach (ShipState ship in state.Ships)
            {
                if (ship.ArmorUntil == state.Turn)
                {
                    ship.ArmorUntil = 0;
                    events.Add(new BattleEvent(state, BattleEventKind.ArmorChanged, ship.Id));
                }
            }

            if (state.Turn % 2 == 0)
            {
                state.Pairs++;
                state.QuietPairs = state.PairDamage ? 0 : state.QuietPairs + 1;
                state.PairDamage = false;
                if (state.Pairs >= state.Config.PairLimit || state.QuietPairs >= state.Config.QuietLimit)
                {
                    Finish(state, CompareFleets(state), events);
                    return;
                }
            }

            state.Team = state.Team == Team.A ? Team.B : Team.A;
            Start(state, events);
        }

        internal static void Finish(MatchState state, MatchResult result, List<BattleEvent> events)
        {
            state.Result = result;
            state.Points = 0;
            events.Add(new BattleEvent(state, BattleEventKind.MatchEnded, state.ActiveId, (int)result));
        }

        internal static MatchResult CompareFleets(MatchState state)
        {
            int survivors = 0;
            long health = 0;
            foreach (ShipState ship in state.Ships)
            {
                if (ship.Health > 0)
                {
                    int side = ship.Id < Board.FleetSize ? 1 : -1;
                    survivors += side;
                    health += side * (long)ship.Health;
                }
            }

            int comparison = survivors == 0 ? Math.Sign(health) : Math.Sign(survivors);
            return comparison > 0 ? MatchResult.VictoryA
                : comparison < 0 ? MatchResult.VictoryB : MatchResult.Draw;
        }
    }
}
