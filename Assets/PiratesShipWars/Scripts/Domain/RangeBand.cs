using System;

namespace PSW.Domain
{
    public readonly struct RangeBand
    {
        public RangeBand(int accuracy, int damagePercent)
        {
            if ((uint)accuracy > 100 || damagePercent <= 0 || damagePercent > 1000)
            {
                throw new ArgumentException("Invalid range band.");
            }

            Accuracy = accuracy;
            DamagePercent = damagePercent;
        }

        public int Accuracy { get; }
        public int DamagePercent { get; }
    }
}
