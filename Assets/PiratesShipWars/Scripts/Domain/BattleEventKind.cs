namespace PSW.Domain
{
    public enum BattleEventKind
    {
        TurnStarted,
        ShipMoved,
        AttackResolved,
        ShotOverrideChanged,
        QueueSwapped,
        ArmorChanged,
        TurnEnded,
        TimedOut,
        Surrendered,
        HealthChanged,
        ShipSunk,
        MatchEnded
    }
}
