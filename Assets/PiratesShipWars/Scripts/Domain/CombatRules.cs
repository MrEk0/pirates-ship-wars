namespace PSW.Domain
{
    public static class CombatRules
    {
        public static AttackPreview Preview(BattleSnapshot state, int target)
        {
            return Evaluate(state, state.Active.Cell, state.Points, target);
        }

        public static bool CanAttackAfterMove(BattleSnapshot state, int destination)
        {
            int points = state.Moves.PointsAfter(destination);
            return points >= state.Config.AttackCost && HasTarget(state, destination, points);
        }

        internal static bool HasTarget(BattleSnapshot state, int from, int points)
        {
            for (int id = 0; id < Board.ShipCount; id++)
            {
                if (Evaluate(state, from, points, id).CanAttack)
                {
                    return true;
                }
            }

            return false;
        }

        private static AttackPreview Evaluate(BattleSnapshot state, int from, int points, int target)
        {
            if (state.Finished)
            {
                return new AttackPreview(RejectReason.Finished);
            }

            if (state.Fired)
            {
                return new AttackPreview(RejectReason.AlreadyFired);
            }

            if (points < state.Config.AttackCost)
            {
                return new AttackPreview(RejectReason.NotEnoughPoints);
            }

            if ((uint)target >= Board.ShipCount || !state.Ships[target].IsAlive
                || state.Ships[target].Team == state.Team)
            {
                return new AttackPreview(RejectReason.InvalidTarget);
            }

            ShipSnapshot enemy = state.Ships[target];
            int distance = Board.Distance(from, enemy.Cell);
            if (distance == 0 || distance > state.Config.Stats(state.Active.Class).Range)
            {
                return new AttackPreview(RejectReason.OutOfRange, distance);
            }

            Board board = state.Config.Board;
            bool cover = false;
            for (int cell = 0; cell < Board.Size; cell++)
            {
                Terrain tile = board[cell];
                if (tile == Terrain.Water || (tile == Terrain.Rock && Board.Distance(cell, enemy.Cell) != 1))
                {
                    continue;
                }

                if (!CellIntersection.Touches(from, enemy.Cell, cell))
                {
                    continue;
                }

                if (tile == Terrain.Island)
                {
                    return new AttackPreview(RejectReason.Blocked, distance);
                }

                cover = true;
            }

            AttackValues values = new AttackValues(state.Config, state.Active.Class, distance, cover, enemy.IsArmored);
            return new AttackPreview(distance, cover, enemy.IsArmored, values);
        }
    }
}
