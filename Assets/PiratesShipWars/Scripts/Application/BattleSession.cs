using System;
using PSW.Domain;

namespace PSW.Application
{
    public sealed class BattleSession : IDisposable
    {
        private readonly CommandProcessor _processor;
        private readonly IMatchClock _clock;
        private double _lastTick;
        private bool _publishing;
        private bool _disposed;

        public BattleSession(CommandProcessor processor, IMatchClock clock)
        {
            _processor = processor ?? throw new ArgumentNullException(nameof(processor));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            RemainingSeconds = Snapshot.Config.TurnSeconds;
            _lastTick = clock.Seconds;
        }

        public event Action<CommandResult> Changed;
        public BattleSnapshot Snapshot => _processor.Snapshot;
        public BattleSelection Selection { get; private set; }
        public PauseReason Pauses { get; private set; }
        public double RemainingSeconds { get; private set; }
        public bool CanAct => !_disposed && !Snapshot.Finished && Pauses == PauseReason.None && !_publishing;

        public void SelectCell(int cell)
        {
            if (CanSelect())
            {
                Select(Board.Contains(cell) ? BattleSelection.ForCell(Snapshot, cell) : null);
            }
        }

        public void SelectQueue(int id)
        {
            if (CanSelect())
            {
                Select((uint)id < Board.ShipCount && Snapshot.Ships[id].IsAlive
                    ? BattleSelection.ForQueue(Snapshot, id) : null);
            }
        }

        public CommandResult Confirm()
        {
            return Selection?.Command is BattleCommand command
                ? Submit(command)
                : CommandResult.Rejected(Snapshot, RejectReason.InvalidTarget);
        }

        private bool CanSelect()
        {
            int turn = Snapshot.Turn;
            Tick();
            return CanAct && turn == Snapshot.Turn;
        }

        private void Select(BattleSelection next)
        {
            if (next?.Command is BattleCommand command && Selection?.Command is BattleCommand pending
                && command.Kind == pending.Kind && command.Target == pending.Target
                && command.Version == pending.Version)
            {
                Confirm();
                return;
            }

            Selection = next;
        }

        public CommandResult Submit(BattleCommand command)
        {
            if (_disposed || Snapshot.Finished)
            {
                return CommandResult.Rejected(Snapshot, RejectReason.Finished);
            }

            if (_publishing || command.Kind == CommandKind.Timeout)
            {
                return CommandResult.Rejected(Snapshot, RejectReason.Busy);
            }

            if (Pauses != PauseReason.None && command.Kind != CommandKind.Surrender)
            {
                return CommandResult.Rejected(Snapshot, RejectReason.Paused);
            }

            // Expiry wins even when the last input arrives before the next Update.
            int turn = Snapshot.Turn;
            Tick();
            if (turn != Snapshot.Turn || Snapshot.Finished)
            {
                return CommandResult.Rejected(Snapshot, RejectReason.WrongTurn);
            }

            return Execute(command);
        }

        public void Tick()
        {
            if (!CanAct)
            {
                return;
            }

            double now = _clock.Seconds;
            if (now < _lastTick)
            {
                throw new InvalidOperationException("The match clock must be monotonic.");
            }

            RemainingSeconds = Math.Max(0, RemainingSeconds - (now - _lastTick));
            _lastTick = now;
            if (RemainingSeconds == 0)
            {
                Execute(BattleCommand.Create(Snapshot, CommandKind.Timeout));
            }
        }

        public void SetPaused(PauseReason reason, bool paused)
        {
            if (_disposed || Snapshot.Finished || reason == PauseReason.None)
            {
                return;
            }

            Tick();
            Pauses = paused ? Pauses | reason : Pauses & ~reason;
            _lastTick = _clock.Seconds;
        }

        public void Dispose()
        {
            _disposed = true;
            Selection = null;
            Changed = null;
        }

        private CommandResult Execute(BattleCommand command)
        {
            CommandResult result = _processor.TryExecute(command);
            if (!result.Accepted)
            {
                return result;
            }

            Selection = null;
            if (Snapshot.Finished)
            {
                RemainingSeconds = 0;
            }
            else if (command.Turn != Snapshot.Turn)
            {
                RemainingSeconds = Snapshot.Config.TurnSeconds;
                _lastTick = _clock.Seconds;
            }

            _publishing = true;
            try
            {
                Changed?.Invoke(result);
            }
            finally
            {
                _publishing = false;
            }

            return result;
        }
    }
}
