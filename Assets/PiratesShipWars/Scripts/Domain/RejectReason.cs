namespace PSW.Domain
{
    public enum RejectReason
    {
        None,
        Finished,
        WrongTurn,
        StaleVersion,
        WrongActor,
        NotEnoughPoints,
        SwapUnavailable,
        AlreadyMoved,
        AlreadyFired,
        OutOfRange,
        Blocked,
        Unreachable,
        InvalidTarget,
        Paused,
        Busy,
        Unsupported,
        DebugDisabled
    }
}
