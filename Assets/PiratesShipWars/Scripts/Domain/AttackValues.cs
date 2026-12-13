using System;

namespace PSW.Domain
{
    public readonly struct AttackValues
    {
        public AttackValues(BattleConfig config, ShipClass attacker, int distance, bool cover, bool armor)
        {
            ShipStats ship = config.Stats(attacker);
            if (distance < 1 || distance > ship.Range)
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            RangeBand band = config.Band(distance);
            Chance = Math.Max(0, band.Accuracy - (cover ? config.CoverPenalty : 0));
            long scaled = (long)ship.Damage * band.DamagePercent * (armor ? config.ArmorPercent : 100);
            Damage = checked((int)((scaled + 5000) / 10000));
        }

        public int Chance { get; }
        public int Damage { get; }
    }
}
