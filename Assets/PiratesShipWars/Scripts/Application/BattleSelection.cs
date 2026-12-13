using System;
using System.Collections.Generic;
using PSW.Domain;

namespace PSW.Application
{
    public sealed class BattleSelection
    {
        private BattleSelection(int cell, int ship, RejectReason reason)
        {
            Cell = cell;
            Ship = ship;
            Reason = reason;
        }

        public int Cell { get; }
        public int Ship { get; }
        public RejectReason Reason { get; }
        public BattleCommand? Command { get; private set; }
        public int Cost { get; private set; }
        public int PointsAfter { get; private set; }
        public AttackPreview? Attack { get; private set; }
        public IReadOnlyList<int> Path { get; private set; } = Array.Empty<int>();

        internal static BattleSelection ForCell(BattleSnapshot state, int cell)
        {
            int id = state.Occupant(cell);
            if (id < 0)
            {
                RejectReason reason = state.Moves.Validate(cell);
                BattleSelection move = new BattleSelection(cell, -1, reason);
                if (reason == RejectReason.None)
                {
                    move.Command = BattleCommand.Create(state, CommandKind.Move, cell);
                    move.Cost = state.Moves.Cost(cell);
                    move.PointsAfter = state.Moves.PointsAfter(cell);
                    move.Path = state.Moves.Path(cell);
                }

                return move;
            }

            if (state.Ships[id].Team == state.Team)
            {
                return new BattleSelection(cell, id, RejectReason.None);
            }

            AttackPreview preview = CombatRules.Preview(state, id);
            BattleSelection shot = new BattleSelection(cell, id, preview.Reason) { Attack = preview };
            if (preview.CanAttack)
            {
                shot.Command = BattleCommand.Create(state, CommandKind.Attack, id);
                shot.Cost = state.Config.AttackCost;
                shot.PointsAfter = state.Points - shot.Cost;
            }

            return shot;
        }

        internal static BattleSelection ForQueue(BattleSnapshot state, int id)
        {
            bool canSwap = TurnRules.CanSwap(state) && state.Fleet.Remaining[1] == id;
            BattleSelection selection = new BattleSelection(state.Ships[id].Cell, id,
                canSwap ? RejectReason.None : RejectReason.SwapUnavailable);
            if (canSwap)
            {
                selection.Command = BattleCommand.Create(state, CommandKind.Swap, id);
                selection.Cost = state.Config.SwapCost;
                selection.PointsAfter = state.Points - selection.Cost;
            }

            return selection;
        }
    }
}
