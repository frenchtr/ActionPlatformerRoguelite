using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Horde
{
    /// <summary>
    /// After a Horde Room clears: open a Horde Hand. Gold and XP stay with the fight.
    /// The clear outcome module decides the offering beat; this flow only opens that Hand
    /// and waits until the player takes a card.
    /// </summary>
    public sealed class HordeClearFlow : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Action pushHordeOffering;
        private readonly RoomClearOutcome outcome = RoomClearOutcomes.For(RoomClearKind.CombatRoom);
        private BeatPhase phase;
        private bool wasDisposed;

        public bool IsWaitingForOffering => this.phase == BeatPhase.WaitingForOffering;

        public bool RewardGranted => this.phase != BeatPhase.Idle;

        public HordeClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            Action pushHordeOffering)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushHordeOffering = pushHordeOffering;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        /// <summary>
        /// Clears reward state so another Hub → Horde loop can grant again.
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
            this.signalBus.Unsubscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            _ = signal;
            this.ResetForNewRun();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (signal.Outcome.OfferingBeat != RoomClearOfferingBeat.HordeHand)
            {
                return;
            }

            if (this.phase == BeatPhase.WaitingForOffering)
            {
                return;
            }

            if (!this.outcome.HasOfferingBeat)
            {
                this.phase = BeatPhase.Completed;
                return;
            }

            this.phase = BeatPhase.WaitingForOffering;
            if (this.pushHordeOffering == null)
            {
                this.phase = BeatPhase.Completed;
                return;
            }

            this.pushHordeOffering.Invoke();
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
            WaitingForOffering,
            Completed,
        }
    }
}
