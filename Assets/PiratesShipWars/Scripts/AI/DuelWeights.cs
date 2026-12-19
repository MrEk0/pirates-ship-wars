using System;
using PSW.Domain;

namespace PSW.AI
{
    public readonly struct DuelWeights
    {
        public DuelWeights(int startPairs, int fullPairs, double tiedFactor, double approachBonus,
            double attackBonus, double riskReduction)
        {
            StartPairs = Math.Max(1, startPairs);
            FullPairs = Math.Max(StartPairs, fullPairs);
            TiedFactor = Math.Clamp(tiedFactor, 0, 1);
            ApproachBonus = approachBonus;
            AttackBonus = attackBonus;
            RiskReduction = Math.Clamp(riskReduction, 0, 1);
        }

        public int StartPairs { get; }
        public int FullPairs { get; }
        public double TiedFactor { get; }
        public double ApproachBonus { get; }
        public double AttackBonus { get; }
        public double RiskReduction { get; }

        public double Pressure(BattleSnapshot state)
        {
            // QuietPairs updates only after both sides act. A hit already breaks the streak.
            if (StartPairs == 0 || state.Finished || state.PairDamage || state.QuietPairs < StartPairs)
            {
                return 0;
            }

            ShipSnapshot opponent = null;
            for (int i = 0; i < state.Ships.Count; i++)
            {
                ShipSnapshot ship = state.Ships[i];
                if (!ship.IsAlive || ship.Id == state.ActiveId)
                {
                    continue;
                }

                if (ship.Team == state.Team || opponent != null)
                {
                    return 0;
                }

                opponent = ship;
            }

            if (opponent == null || state.Active.Health > opponent.Health)
            {
                return 0;
            }

            double factor = state.Active.Health == opponent.Health ? TiedFactor : 1;
            double progress = (state.QuietPairs - StartPairs + 1.0) / (FullPairs - StartPairs + 1.0);
            return factor * Math.Min(1, progress);
        }
    }
}
