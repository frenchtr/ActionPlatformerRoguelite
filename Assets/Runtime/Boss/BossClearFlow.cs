using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// After the boss room clears: show a boss offering draft, then end the run as Victory.
    /// </summary>
    public sealed class BossClearFlow : IDisposable
    {
        public const string DefaultRoomId = "Boss";

        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Func<bool> pushBossOffering;
        private readonly string roomId;
        private bool wasDisposed;
        private bool waitingForOffering;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public BossClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            Func<bool> pushBossOffering,
            string roomId = DefaultRoomId)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushBossOffering = pushBossOffering;
            this.roomId = string.IsNullOrEmpty(roomId) ? DefaultRoomId : roomId;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        public void ResetForNewRun()
        {
            this.waitingForOffering = false;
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
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.ResetForNewRun();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.tracker.HasEnded || this.waitingForOffering)
            {
                return;
            }

            if (!string.Equals(signal.RoomId, this.roomId, StringComparison.Ordinal))
            {
                return;
            }

            this.tracker.NotifyBossCleared();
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
