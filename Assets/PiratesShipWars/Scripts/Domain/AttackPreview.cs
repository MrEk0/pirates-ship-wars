namespace PSW.Domain
{
    public readonly struct AttackPreview
    {
        internal AttackPreview(RejectReason reason, int distance = 0)
        {
            Reason = reason;
            Distance = distance;
            Chance = 0;
            Damage = 0;
            Cover = false;
            Armor = false;
        }

        internal AttackPreview(int distance, bool cover, bool armor, AttackValues values)
        {
            Reason = RejectReason.None;
            Distance = distance;
            Chance = values.Chance;
            Damage = values.Damage;
            Cover = cover;
            Armor = armor;
        }

        public RejectReason Reason { get; }
        public bool CanAttack => Reason == RejectReason.None && Distance > 0;
        public int Distance { get; }
        public int Chance { get; }
        public int Damage { get; }
        public bool Cover { get; }
        public bool Armor { get; }
    }
}
