namespace PSW.Domain
{
    public enum CommandKind
    {
        Move,
        Attack,
        SetShotOverride,
        Swap,
        Defend,
        EndTurn,
        Surrender,
        Timeout,
        SetHealth
    }
}
