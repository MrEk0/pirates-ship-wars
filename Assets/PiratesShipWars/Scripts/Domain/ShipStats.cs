using System;

namespace PSW.Domain
{
    public readonly struct ShipStats
    {
        public ShipStats(int health, int damage, int range, int cost, int maxRoute)
        {
            if (health <= 0 || damage <= 0 || range < 1 || range > 6 || cost <= 0 || maxRoute < 1)
            {
                throw new ArgumentException("Invalid ship parameters.");
            }

            MaxHealth = health;
            Damage = damage;
            Range = range;
            MoveCost = cost;
            MaxRoute = maxRoute;
        }

        public int MaxHealth { get; }
        public int Damage { get; }
        public int Range { get; }
        public int MoveCost { get; }
        public int MaxRoute { get; }
    }
}
