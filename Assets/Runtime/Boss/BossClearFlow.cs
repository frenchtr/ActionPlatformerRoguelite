using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// After the boss room clears: optional death beat, optional victory fanfare, then a boss offering, then Victory.
    /// </summary>
    public sealed class BossClearFlow : IDisposable
    {
        public const string DefaultRoomId = "Boss";

        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Func<bool> pushBossOffering;
        private readonly string roomId;
        private readonly bool waitForDeathCelebration;
        private readonly bool waitForVictoryFanfare;
        private bool wasDisposed;
        private bool waitingForOffering;
        private bool waitingForCelebration;
        private bool waitingForFanfare;
        private bool celebrationFinished;
        private bool publishingFanfareRequest;
        private bool deferredFanfareOpen;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public bool IsWaitingForCelebration => this.waitingForCelebration;

        public bool IsWaitingForFanfare => this.waitingForFanfare;

        public BossClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            Func<bool> pushBossOffering,
            string roomId = DefaultRoomId,
            bool waitForDeathCelebration = false,
            bool waitForVictoryFanfare = false)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushBossOffering = pushBossOffering;
            this.roomId = string.IsNullOrEmpty(roomId) ? DefaultRoomId : roomId;
            this.waitForDeathCelebration = waitForDeathCelebration;
            this.waitForVictoryFanfare = waitForVictoryFanfare;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus.Subscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Subscribe<BossVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        public void ResetForNewRun()
        {
            this.waitingForOffering = false;
            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.celebrationFinished = false;
            this.deferredFanfareOpen = false;
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Unsubscribe<OfferingTakenSignal>(this.OnOfferingTaken);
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
            if (this.tracker.HasEnded
                || this.waitingForOffering
                || this.waitingForCelebration
                || this.waitingForFanfare)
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

            this.BeginFanfareOrOpen();
        }

        private void OnCelebrationFinished(BossDeathCelebratedSignal signal)
        {
            this.celebrationFinished = true;
            if (!this.waitForDeathCelebration || !this.waitingForCelebration || this.tracker.HasEnded)
            {
                return;
            }

            this.BeginFanfareOrOpen();
        }

        private void OnFanfareFinished(BossVictoryFanfareFinishedSignal signal)
        {
            if (!this.waitingForFanfare || this.tracker.HasEnded)
            {
                return;
            }

            // A banner that cannot play finishes inside the request publish. Opening the
            // offering there can end the run before the fanfare sting listener runs.
            if (this.publishingFanfareRequest)
            {
                this.deferredFanfareOpen = true;
                return;
            }

            this.OpenOfferingOrEnd();
        }

        private void BeginFanfareOrOpen()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (!this.waitForVictoryFanfare)
            {
                this.OpenOfferingOrEnd();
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

            if (this.deferredFanfareOpen)
            {
                this.deferredFanfareOpen = false;
                this.OpenOfferingOrEnd();
                return;
            }

            if (!request.Accepted && this.waitingForFanfare && !this.tracker.HasEnded)
            {
                this.OpenOfferingOrEnd();
            }
        }

        private void OpenOfferingOrEnd()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.waitingForOffering = true;
            if (this.pushBossOffering == null || !this.pushBossOffering.Invoke())
            {
                this.CompleteVictory();
            }
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            if (!this.waitingForOffering || this.tracker.HasEnded || signal.Source != RunChoiceSource.Offering)
            {
                return;
            }

            this.CompleteVictory();
        }

        private void CompleteVictory()
        {
            this.waitingForOffering = false;
            this.tracker.CompleteBossVictory();
        }
    }
}
