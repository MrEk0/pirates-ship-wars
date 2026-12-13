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

        public static AttackPreview PreviewAfterMove(BattleSnapshot state, int destination, int target)
        {
            int points = state.Moves.PointsAfter(destination);
            return points < 0 ? new AttackPreview(RejectReason.Unreachable)
                : Evaluate(state, destination, points, target);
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
            return LineOfFire(state.Config, state.Active.Class, from, enemy.Cell, enemy.IsArmored);
        }

        public static AttackPreview LineOfFire(BattleConfig config, ShipClass attacker, int from, int to, bool armored)
        {
            Board board = config.Board;
            if (!Board.Contains(from) || !Board.Contains(to) || board[from] != Terrain.Water
                || board[to] != Terrain.Water)
            {
                return new AttackPreview(RejectReason.InvalidTarget);
            }

            int distance = Board.Distance(from, to);
            if (distance == 0 || distance > config.Stats(attacker).Range)
            {
                return new AttackPreview(RejectReason.OutOfRange, distance);
            }

            bool cover = false;
            for (int i = 0; i < board.Obstacles.Count; i++)
            {
                int cell = board.Obstacles[i];
                Terrain tile = board[cell];
                if (tile == Terrain.Rock && Board.Distance(cell, to) != 1)
                {
                    continue;
                }

                if (!CellIntersection.Touches(from, to, cell))
                {
                    continue;
                }

                if (tile == Terrain.Island)
                {
                    return new AttackPreview(RejectReason.Blocked, distance);
                }

                cover = true;
            }

            AttackValues values = new AttackValues(config, attacker, distance, cover, armored);
            return new AttackPreview(distance, cover, armored, values);
        }
    }
}
