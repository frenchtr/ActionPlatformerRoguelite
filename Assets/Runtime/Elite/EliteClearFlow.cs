using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// After the elite room clears: show an elite offering draft. Does not end the run.
    /// </summary>
    public sealed class EliteClearFlow : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Action pushEliteOffering;
        private readonly string roomId;
        private bool wasDisposed;
        private bool waitingForOffering;
        private bool rewardGranted;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public bool RewardGranted => this.rewardGranted;

        public EliteClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            Action pushEliteOffering,
            string roomId = EliteEncounterDirector.DefaultRoomId)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushEliteOffering = pushEliteOffering;
            this.roomId = string.IsNullOrEmpty(roomId) ? EliteEncounterDirector.DefaultRoomId : roomId;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        /// <summary>
        /// Clears reward state so another Hub → Elite loop can grant again.
        /// </summary>
        public void ResetForNewRun()
        {
            this.rewardGranted = false;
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
            if (this.tracker.HasEnded || this.rewardGranted)
            {
                return;
            }

            if (!string.Equals(signal.RoomId, this.roomId, StringComparison.Ordinal))
            {
                return;
            }

            this.rewardGranted = true;
            this.waitingForOffering = true;

            if (this.pushEliteOffering == null)
            {
                this.waitingForOffering = false;
                return;
            }

            this.pushEliteOffering.Invoke();
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            if (!this.waitingForOffering)
            {
                return;
            }

            this.waitingForOffering = false;
        }
    }
}
