using System;

namespace PSW.Domain
{
    public sealed class ShipStats
    {
        public ShipStats(string typeId, string displayName, int health, int damage, int range, int cost, int maxRoute)
        {
            if (string.IsNullOrWhiteSpace(typeId) || string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Expected a ship type identifier and display name.");
            }

            if (health <= 0 || damage <= 0 || range < 1 || range > 6 || cost <= 0 || maxRoute < 1)
            {
                throw new ArgumentException("Invalid ship parameters.");
            }

            TypeId = typeId;
            DisplayName = displayName;
            MaxHealth = health;
            Damage = damage;
            Range = range;
            MoveCost = cost;
            MaxRoute = maxRoute;
        }

        public string TypeId { get; }
        public string DisplayName { get; }
        public int MaxHealth { get; }
        public int Damage { get; }
        public int Range { get; }
        public int MoveCost { get; }
        public int MaxRoute { get; }
    }
}
