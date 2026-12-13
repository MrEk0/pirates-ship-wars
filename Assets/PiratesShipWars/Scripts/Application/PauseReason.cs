using System;

namespace PSW.Application
{
    [Flags]
    public enum PauseReason
    {
        None = 0,
        User = 1,
        Background = 2,
        Presentation = 4
    }
}
