using NUnit.Framework;
using PSW.Application;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    public sealed class SessionTests
    {
        private sealed class Clock : IMatchClock
        {
            public double Seconds { get; set; }
        }

        private Clock _clock;
        private BattleSession _session;

        [SetUp]
        public void SetUp()
        {
            _clock = new Clock();
            _session = new BattleSession(BattleFixture.Start(BattleFixture.Rules(), Team.A), _clock);
        }

        [TearDown]
        public void TearDown()
        {
            _session.Dispose();
        }

        [Test]
        public void Swap_AtSecondTwenty_DoesNotResetClock()
        {
            _clock.Seconds = 20;
            _session.Submit(BattleCommand.Create(_session.Snapshot, CommandKind.Swap, 1));
            Assert.That(_session.RemainingSeconds, Is.EqualTo(40));
            Assert.That(_session.Snapshot.Points, Is.EqualTo(3));
            _clock.Seconds = 60;
            _session.Tick();
            Assert.That(_session.Snapshot.Turn, Is.EqualTo(2));
            Assert.That(_session.RemainingSeconds, Is.EqualTo(60));
        }

        [Test]
        public void Pause_WithOverlappingReasons_ResumesOnlyAfterLastReasonClears()
        {
            _clock.Seconds = 7;
            _session.SetPaused(PauseReason.User, true);
            _session.SetPaused(PauseReason.Background, true);
            _clock.Seconds += 90;
            _session.SetPaused(PauseReason.Background, false);
            _clock.Seconds += 90;
            _session.Tick();
            Assert.That(_session.RemainingSeconds, Is.EqualTo(53));
            Assert.That(_session.CanAct, Is.False);
            _session.SetPaused(PauseReason.User, false);
            _session.SetPaused(PauseReason.Presentation, true);
            _clock.Seconds += 25;
            _session.SetPaused(PauseReason.Presentation, false);
            _clock.Seconds += 3;
            _session.Tick();
            Assert.That(_session.RemainingSeconds, Is.EqualTo(50));
        }

        [Test]
        public void Confirmation_AtDeadline_TimesOutBeforeApplyingAndPublishesOnce()
        {
            BattleCommand defend = BattleCommand.Create(_session.Snapshot, CommandKind.Defend);
            int published = 0;
            _session.Changed += result =>
            {
                published++;
                Assert.That(_session.Snapshot, Is.SameAs(result.Snapshot));
                Assert.That(result.Events[0].Kind, Is.EqualTo(BattleEventKind.TimedOut));
                Assert.That(_session.Submit(defend).Reason, Is.EqualTo(RejectReason.Busy));
            };
            _clock.Seconds = 60;
            Assert.That(_session.Submit(defend).Accepted, Is.False);
            Assert.That(published, Is.EqualTo(1));
            Assert.That(_session.Snapshot.Ships[0].IsArmored, Is.False);
            Assert.That(_session.Snapshot.Turn, Is.EqualTo(2));
        }

        [Test]
        public void Surrender_FromPause_StopsClockAndEndsMatch()
        {
            _session.SetPaused(PauseReason.User, true);
            _session.Submit(BattleCommand.Create(_session.Snapshot, CommandKind.Surrender));
            Assert.That(_session.Snapshot.Result, Is.EqualTo(MatchResult.VictoryB));
            Assert.That(_session.RemainingSeconds, Is.Zero);
            Assert.That(_session.CanAct, Is.False);
        }

        [Test]
        public void Preview_WhenChangingTargets_CommitsOnlyTheLastRepeatedCell()
        {
            BattleSnapshot before = _session.Snapshot;
            _session.SelectQueue(1);
            Assert.That(_session.Selection.Command.Value.Kind, Is.EqualTo(CommandKind.Swap));
            Assert.That(_session.Selection.PointsAfter, Is.EqualTo(3));
            _session.SelectCell(Board.StartCell(1));
            Assert.That(_session.Selection.Command.HasValue, Is.False);
            _session.SelectCell(Board.Cell(2, 1));
            _session.SelectCell(Board.Cell(3, 1));
            Assert.That(_session.Snapshot, Is.SameAs(before));
            Assert.That(_session.Selection.Path, Is.EqualTo(new[] { Board.Cell(2, 1), Board.Cell(3, 1) }));
            Assert.That(_session.Selection.PointsAfter, Is.EqualTo(2));
            _session.SelectCell(Board.Cell(3, 1));
            Assert.That(_session.Selection, Is.Null);
            Assert.That(_session.Snapshot.Active.Cell, Is.EqualTo(Board.Cell(3, 1)));
            Assert.That(_session.Snapshot.Points, Is.EqualTo(2));
            Assert.That(_session.Confirm().Accepted, Is.False);
        }

        [Test]
        public void Timeout_ClearsSelectionBeforeNotifyingAndIgnoresLateTap()
        {
            int target = Board.Cell(2, 1);
            _session.SelectCell(target);
            _session.Changed += result => Assert.That(_session.Selection, Is.Null);
            _clock.Seconds = 60;
            _session.SelectCell(target);
            Assert.That(_session.Selection, Is.Null);
            Assert.That(_session.Snapshot.Turn, Is.EqualTo(2));
            Assert.That(_session.Snapshot.Ships[0].Cell, Is.EqualTo(Board.StartCell(0)));
            Assert.That(_session.Confirm().Accepted, Is.False);
        }

        [Test]
        public void Preview_WhilePaused_IgnoresSelectionAndRejectsConfirmation()
        {
            _session.SelectQueue(1);
            _session.SetPaused(PauseReason.User, true);
            _session.SelectCell(Board.Cell(2, 1));
            Assert.That(_session.Confirm().Reason, Is.EqualTo(RejectReason.Paused));
            Assert.That(_session.Selection.Command.Value.Kind, Is.EqualTo(CommandKind.Swap));
            _session.SetPaused(PauseReason.User, false);
            Assert.That(_session.Confirm().Accepted, Is.True);
            Assert.That(_session.Selection, Is.Null);
            Assert.That(_session.Snapshot.ActiveId, Is.EqualTo(1));
        }

        [Test]
        public void DebugCommand_InOrdinarySession_IsRejected()
        {
            BattleCommand change = BattleCommand.Create(_session.Snapshot, CommandKind.SetHealth, 1, 0);
            Assert.That(_session.Submit(change).Reason, Is.EqualTo(RejectReason.DebugDisabled));
        }
    }
}
