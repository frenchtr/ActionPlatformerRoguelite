using System;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite
{
    /// <summary>
    /// After the elite room clears: optional victory fanfare, then an elite offering draft.
    /// Does not end the run.
    /// </summary>
    public sealed class EliteClearFlow : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Action pushEliteOffering;
        private readonly string roomId;
        private readonly bool waitForVictoryFanfare;
        private bool wasDisposed;
        private bool waitingForFanfare;
        private bool waitingForOffering;
        private bool rewardGranted;
        private bool openOfferingOnFinish;
        private bool publishingFanfareRequest;
        private bool deferredOffering;

        public bool IsWaitingForFanfare => this.waitingForFanfare;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public bool RewardGranted => this.rewardGranted;

        public EliteClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            Action pushEliteOffering,
            string roomId = EliteEncounterDirector.DefaultRoomId,
            bool waitForVictoryFanfare = false)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushEliteOffering = pushEliteOffering;
            this.roomId = string.IsNullOrEmpty(roomId) ? EliteEncounterDirector.DefaultRoomId : roomId;
            this.waitForVictoryFanfare = waitForVictoryFanfare;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<EliteVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Subscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        /// <summary>
        /// Clears reward state so another Hub → Elite loop can grant again.
        /// </summary>
        public void ResetForNewRun()
        {
            this.rewardGranted = false;
            this.openOfferingOnFinish = false;
            this.waitingForFanfare = false;
            this.waitingForOffering = false;
            this.deferredOffering = false;
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Unsubscribe<EliteVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Unsubscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            _ = signal;
            this.ReleaseHeldExit();
            this.ResetForNewRun();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.tracker.HasEnded)
            {
                this.ReleaseHeldExit();
                return;
            }

            if (!string.Equals(signal.RoomId, this.roomId, StringComparison.Ordinal))
            {
                return;
            }

            if (this.waitingForFanfare)
            {
                return;
            }

            if (this.waitingForOffering)
            {
                this.ReleaseHeldExit();
                return;
            }

            // Each elite clear opens a draft after the beat. A clear that arrives while
            // that beat or draft is still open only releases the exit.
            this.openOfferingOnFinish = true;
            this.rewardGranted = true;

            if (this.waitForVictoryFanfare)
            {
                this.BeginFanfare();
                return;
            }

            this.FinishBeat();
        }

        private void OnFanfareFinished(EliteVictoryFanfareFinishedSignal signal)
        {
            if (!this.waitingForFanfare || this.tracker.HasEnded)
            {
                return;
            }

            // A banner that cannot play finishes inside the request publish. Opening the
            // offering there can pause and play the screen-open cue before the sting listener runs.
            if (this.publishingFanfareRequest)
            {
                this.deferredOffering = true;
                return;
            }

            this.FinishBeat();
        }

        private void BeginFanfare()
        {
            if (this.tracker.HasEnded)
            {
                this.ReleaseHeldExit();
                return;
            }

            this.waitingForFanfare = true;
            var request = new EliteVictoryFanfareRequest();
            this.publishingFanfareRequest = true;
            try
            {
                this.signalBus.Publish(new EliteVictoryFanfareRequestedSignal { Request = request });
            }
            finally
            {
                this.publishingFanfareRequest = false;
            }

            if (this.tracker.HasEnded)
            {
                this.waitingForFanfare = false;
                this.openOfferingOnFinish = false;
                this.ReleaseHeldExit();
                return;
            }

            if (this.deferredOffering)
            {
                this.deferredOffering = false;
                this.FinishBeat();
                return;
            }

            if (!request.Accepted && this.waitingForFanfare)
            {
                this.FinishBeat();
            }
        }

        private void FinishBeat()
        {
            this.waitingForFanfare = false;
            this.ReleaseHeldExit();
            if (!this.openOfferingOnFinish || this.tracker.HasEnded)
            {
                return;
            }

            this.openOfferingOnFinish = false;
            this.waitingForOffering = true;
            if (this.pushEliteOffering == null)
            {
                this.waitingForOffering = false;
                return;
            }

            this.pushEliteOffering.Invoke();
        }

        private void ReleaseHeldExit()
        {
            this.signalBus.Publish(new ExitHoldReleasedSignal());
        }

        private void OnOfferingResolved(OfferingResolvedSignal signal)
        {
            if (!this.waitingForOffering)
            {
                return;
            }

            this.waitingForOffering = false;
        }
    }
}
