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
    /// Does not end the run. The clear outcome module decides the fanfare, exit hold,
    /// and offering beat; this flow only moves through the beat phases.
    /// </summary>
    public sealed class EliteClearFlow : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Action pushEliteOffering;
        private readonly string roomId;
        private readonly bool waitForVictoryFanfare;
        private readonly RoomClearOutcome outcome = RoomClearOutcomes.For(RoomClearKind.Elite);
        private BeatPhase phase;
        private bool wasDisposed;

        public bool IsWaitingForFanfare =>
            this.phase == BeatPhase.RequestingFanfare || this.phase == BeatPhase.WaitingForFanfare;

        public bool IsWaitingForOffering => this.phase == BeatPhase.WaitingForOffering;

        public bool RewardGranted => this.phase != BeatPhase.Idle;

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
            this.phase = BeatPhase.Idle;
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

            if (this.phase == BeatPhase.RequestingFanfare
                || this.phase == BeatPhase.WaitingForFanfare
                || this.phase == BeatPhase.DeferredOffering)
            {
                return;
            }

            if (this.phase == BeatPhase.WaitingForOffering)
            {
                this.ReleaseHeldExit();
                return;
            }

            if (!this.outcome.HasOfferingBeat)
            {
                this.ReleaseHeldExit();
                return;
            }

            // Each elite clear opens a draft after the beat. A clear that arrives while
            // that beat or draft is still open only releases the exit.
            if (this.waitForVictoryFanfare)
            {
                this.BeginFanfare();
                return;
            }

            this.FinishBeat();
        }

        private void OnFanfareFinished(EliteVictoryFanfareFinishedSignal signal)
        {
            _ = signal;
            if (this.tracker.HasEnded
                || (this.phase != BeatPhase.RequestingFanfare
                    && this.phase != BeatPhase.WaitingForFanfare))
            {
                return;
            }

            // A banner that cannot play finishes inside the request publish. Opening the
            // offering there can pause and play the screen-open cue before the sting listener runs.
            if (this.phase == BeatPhase.RequestingFanfare)
            {
                this.phase = BeatPhase.DeferredOffering;
                return;
            }

            this.FinishBeat();
        }

        private void BeginFanfare()
        {
            if (this.tracker.HasEnded)
            {
                this.phase = BeatPhase.Idle;
                this.ReleaseHeldExit();
                return;
            }

            this.phase = BeatPhase.RequestingFanfare;
            var request = new EliteVictoryFanfareRequest();
            this.signalBus.Publish(new EliteVictoryFanfareRequestedSignal { Request = request });

            if (this.tracker.HasEnded)
            {
                this.phase = BeatPhase.Idle;
                this.ReleaseHeldExit();
                return;
            }

            if (this.phase == BeatPhase.DeferredOffering)
            {
                this.FinishBeat();
                return;
            }

            if (!request.Accepted)
            {
                this.FinishBeat();
                return;
            }

            if (this.phase == BeatPhase.RequestingFanfare)
            {
                this.phase = BeatPhase.WaitingForFanfare;
            }
        }

        private void FinishBeat()
        {
            this.ReleaseHeldExit();
            if (this.tracker.HasEnded)
            {
                this.phase = BeatPhase.Idle;
                return;
            }

            if (!this.outcome.HasOfferingBeat)
            {
                this.phase = BeatPhase.Completed;
                return;
            }

            this.phase = BeatPhase.WaitingForOffering;
            if (this.pushEliteOffering == null)
            {
                this.phase = BeatPhase.Completed;
                return;
            }

            this.pushEliteOffering.Invoke();
        }

        private void ReleaseHeldExit()
        {
            if (!this.outcome.HoldExit)
            {
                return;
            }

            this.signalBus.Publish(new ExitHoldReleasedSignal());
        }

        private void OnOfferingResolved(OfferingResolvedSignal signal)
        {
            _ = signal;
            if (this.phase != BeatPhase.WaitingForOffering)
            {
                return;
            }

            this.phase = BeatPhase.Completed;
        }

        private enum BeatPhase
        {
            Idle,
            RequestingFanfare,
            WaitingForFanfare,
            DeferredOffering,
            WaitingForOffering,
            Completed,
        }
    }
}
