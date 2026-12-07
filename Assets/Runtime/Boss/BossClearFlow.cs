using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// After the boss room clears: optional death beat, optional victory fanfare, then Victory.
    /// Victory banks meta currency through <see cref="RunEndTracker"/> and does not open an offering.
    /// </summary>
    public sealed class BossClearFlow : IDisposable
    {
        public const string DefaultRoomId = "Boss";

        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly string roomId;
        private readonly bool waitForDeathCelebration;
        private readonly bool waitForVictoryFanfare;
        private bool wasDisposed;
        private bool waitingForCelebration;
        private bool waitingForFanfare;
        private bool celebrationFinished;
        private bool publishingFanfareRequest;
        private bool deferredVictory;

        public bool IsWaitingForCelebration => this.waitingForCelebration;

        public bool IsWaitingForFanfare => this.waitingForFanfare;

        public BossClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            string roomId = DefaultRoomId,
            bool waitForDeathCelebration = false,
            bool waitForVictoryFanfare = false)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.roomId = string.IsNullOrEmpty(roomId) ? DefaultRoomId : roomId;
            this.waitForDeathCelebration = waitForDeathCelebration;
            this.waitForVictoryFanfare = waitForVictoryFanfare;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Subscribe<BossVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        public void ResetForNewRun()
        {
            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.celebrationFinished = false;
            this.deferredVictory = false;
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Unsubscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Unsubscribe<BossVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.ResetForNewRun();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.tracker.HasEnded || this.waitingForCelebration || this.waitingForFanfare)
            {
                return;
            }

            if (!string.Equals(signal.RoomId, this.roomId, StringComparison.Ordinal))
            {
                return;
            }

            this.tracker.NotifyBossCleared();
            if (this.waitForDeathCelebration && !this.celebrationFinished)
            {
                this.waitingForCelebration = true;
                return;
            }

            this.BeginFanfareOrEnd();
        }

        private void OnCelebrationFinished(BossDeathCelebratedSignal signal)
        {
            this.celebrationFinished = true;
            if (!this.waitForDeathCelebration || !this.waitingForCelebration || this.tracker.HasEnded)
            {
                return;
            }

            this.BeginFanfareOrEnd();
        }

        private void OnFanfareFinished(BossVictoryFanfareFinishedSignal signal)
        {
            if (!this.waitingForFanfare || this.tracker.HasEnded)
            {
                return;
            }

            // A banner that cannot play finishes inside the request publish. Ending the
            // run there publishes RunEndedSignal before the fanfare sting listener runs.
            if (this.publishingFanfareRequest)
            {
                this.deferredVictory = true;
                return;
            }

            this.CompleteVictory();
        }

        private void BeginFanfareOrEnd()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (!this.waitForVictoryFanfare)
            {
                this.CompleteVictory();
                return;
            }

            this.waitingForCelebration = false;
            this.waitingForFanfare = true;
            var request = new BossVictoryFanfareRequest();
            this.publishingFanfareRequest = true;
            try
            {
                this.signalBus.Publish(new BossVictoryFanfareRequestedSignal { Request = request });
            }
            finally
            {
                this.publishingFanfareRequest = false;
            }

            if (this.deferredVictory)
            {
                this.deferredVictory = false;
                this.CompleteVictory();
                return;
            }

            if (!request.Accepted && this.waitingForFanfare && !this.tracker.HasEnded)
            {
                this.CompleteVictory();
            }
        }

        private void CompleteVictory()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.tracker.CompleteBossVictory();
        }
    }
}
