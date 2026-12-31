using System;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss
{
    /// <summary>
    /// After the boss room clears: optional death beat, optional victory fanfare, then the reward.
    /// The scripted boss banks meta currency and opens the run summary, where the player ends
    /// the run or continues into endless mode. It does not grant an offering.
    /// An endless boss grants an offering and stays in the run. It does not open the summary.
    /// The clear outcome module decides the fanfare, exit hold, and offering beat; this flow
    /// only moves through the beat phases.
    /// </summary>
    public sealed class BossClearFlow : IDisposable
    {
        public const string DefaultRoomId = "Boss";

        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Func<bool> pushBossOffering;
        private readonly Func<RunSummaryData, bool> pushScriptedSummary;
        private readonly Action onEndlessContinued;
        private readonly string roomId;
        private readonly bool waitForDeathCelebration;
        private readonly bool waitForVictoryFanfare;
        private readonly RoomClearOutcome outcome = RoomClearOutcomes.For(RoomClearKind.Boss);
        private BeatPhase phase;
        private bool wasDisposed;

        public bool IsWaitingForCelebration =>
            this.phase == BeatPhase.WaitingForCelebration
            || this.phase == BeatPhase.EndlessWaitingForCelebration;

        public bool IsWaitingForFanfare => IsFanfarePhase(this.phase);

        public bool IsWaitingForOffering => this.phase == BeatPhase.WaitingForOffering;

        public bool IsWaitingForEndlessChoice => this.phase == BeatPhase.WaitingForEndlessChoice;

        public bool IsEndless => IsEndlessPhase(this.phase);

        public BossClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            string roomId = DefaultRoomId,
            bool waitForDeathCelebration = false,
            bool waitForVictoryFanfare = false,
            Func<bool> pushBossOffering = null,
            Func<RunSummaryData, bool> pushScriptedSummary = null,
            Action onEndlessContinued = null)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.roomId = string.IsNullOrEmpty(roomId) ? DefaultRoomId : roomId;
            this.waitForDeathCelebration = waitForDeathCelebration;
            this.waitForVictoryFanfare = waitForVictoryFanfare;
            this.pushBossOffering = pushBossOffering;
            this.pushScriptedSummary = pushScriptedSummary;
            this.onEndlessContinued = onEndlessContinued;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Subscribe<BossVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Subscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.signalBus.Subscribe<EndlessContinueChoiceSignal>(this.OnEndlessChoice);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.signalBus.Subscribe<RunCycleResetSignal>(this.OnRunCycleReset);
        }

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
            this.signalBus.Unsubscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Unsubscribe<BossVictoryFanfareFinishedSignal>(this.OnFanfareFinished);
            this.signalBus.Unsubscribe<OfferingResolvedSignal>(this.OnOfferingResolved);
            this.signalBus.Unsubscribe<EndlessContinueChoiceSignal>(this.OnEndlessChoice);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
            this.signalBus.Unsubscribe<RunCycleResetSignal>(this.OnRunCycleReset);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            _ = signal;
            this.ResetForNewRun();
        }

        private void OnRunCycleReset(RunCycleResetSignal signal)
        {
            _ = signal;
            this.ResetForNewRun();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.tracker.HasEnded || IsBusy(this.phase))
            {
                return;
            }

            if (!string.Equals(signal.RoomId, this.roomId, StringComparison.Ordinal))
            {
                return;
            }

            if (!this.outcome.HasOfferingBeat)
            {
                return;
            }

            var endless = IsEndlessPhase(this.phase);
            this.tracker.NotifyBossCleared();
            if (this.waitForDeathCelebration && !IsCelebratedPhase(this.phase))
            {
                this.phase = endless
                    ? BeatPhase.EndlessWaitingForCelebration
                    : BeatPhase.WaitingForCelebration;
                return;
            }

            this.BeginFanfareOrReward(endless);
        }

        private void OnCelebrationFinished(BossDeathCelebratedSignal signal)
        {
            _ = signal;
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (!IsWaitingForCelebrationPhase(this.phase))
            {
                if (this.waitForDeathCelebration
                    && (this.phase == BeatPhase.Idle || this.phase == BeatPhase.EndlessIdle))
                {
                    this.phase = IsEndlessPhase(this.phase)
                        ? BeatPhase.EndlessCelebrated
                        : BeatPhase.Celebrated;
                }

                return;
            }

            this.BeginFanfareOrReward(IsEndlessPhase(this.phase));
        }

        private void OnFanfareFinished(BossVictoryFanfareFinishedSignal signal)
        {
            _ = signal;
            if (!IsFanfarePhase(this.phase) || this.tracker.HasEnded)
            {
                return;
            }

            // A banner that cannot play finishes inside the request publish. Ending the
            // run there publishes RunEndedSignal before the fanfare sting listener runs.
            if (IsRequestingFanfare(this.phase))
            {
                this.phase = IsEndlessPhase(this.phase)
                    ? BeatPhase.EndlessDeferredVictory
                    : BeatPhase.DeferredVictory;
                return;
            }

            this.FinishBossClear(IsEndlessPhase(this.phase));
        }

        private void BeginFanfareOrReward(bool endless)
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (!this.waitForVictoryFanfare)
            {
                this.FinishBossClear(endless);
                return;
            }

            this.phase = endless
                ? BeatPhase.EndlessRequestingFanfare
                : BeatPhase.RequestingFanfare;
            var request = new BossVictoryFanfareRequest();
            this.signalBus.Publish(new BossVictoryFanfareRequestedSignal { Request = request });

            if (this.phase == BeatPhase.DeferredVictory
                || this.phase == BeatPhase.EndlessDeferredVictory)
            {
                this.FinishBossClear(endless);
                return;
            }

            if (this.tracker.HasEnded)
            {
                return;
            }

            if (!request.Accepted)
            {
                this.FinishBossClear(endless);
                return;
            }

            if (this.phase == BeatPhase.RequestingFanfare)
            {
                this.phase = BeatPhase.WaitingForFanfare;
            }
            else if (this.phase == BeatPhase.EndlessRequestingFanfare)
            {
                this.phase = BeatPhase.EndlessWaitingForFanfare;
            }
        }

        private void FinishBossClear(bool endless)
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (endless)
            {
                this.OpenEndlessOfferingOrStay();
                return;
            }

            this.OpenScriptedSummaryOrEnd();
        }

        private void OpenScriptedSummaryOrEnd()
        {
            if (!this.tracker.TryPresentScriptedBossClear(out var summary))
            {
                this.CompleteVictory();
                return;
            }

            this.phase = BeatPhase.WaitingForEndlessChoice;
            if (this.pushScriptedSummary != null && this.pushScriptedSummary.Invoke(summary))
            {
                return;
            }

            this.CompleteVictory();
        }

        private void OpenEndlessOfferingOrStay()
        {
            this.phase = BeatPhase.WaitingForOffering;
            if (this.pushBossOffering != null && this.pushBossOffering.Invoke())
            {
                return;
            }

            this.StayInRun();
        }

        private void OnOfferingResolved(OfferingResolvedSignal signal)
        {
            _ = signal;
            if (this.phase != BeatPhase.WaitingForOffering || this.tracker.HasEnded)
            {
                return;
            }

            this.StayInRun();
        }

        private void OnEndlessChoice(EndlessContinueChoiceSignal signal)
        {
            if (this.phase != BeatPhase.WaitingForEndlessChoice || this.tracker.HasEnded)
            {
                return;
            }

            if (!signal.ContinueRun)
            {
                this.CompleteVictory();
                return;
            }

            this.StayInRun();
        }

        private void StayInRun()
        {
            this.phase = BeatPhase.EndlessIdle;
            this.tracker.CancelPendingBossVictory();
            this.onEndlessContinued?.Invoke();
        }

        private void CompleteVictory()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            this.phase = BeatPhase.Idle;
            this.tracker.CompleteBossVictory();
        }

        private static bool IsFanfarePhase(BeatPhase phase)
        {
            return phase == BeatPhase.RequestingFanfare
                || phase == BeatPhase.WaitingForFanfare
                || phase == BeatPhase.EndlessRequestingFanfare
                || phase == BeatPhase.EndlessWaitingForFanfare;
        }

        private static bool IsRequestingFanfare(BeatPhase phase)
        {
            return phase == BeatPhase.RequestingFanfare
                || phase == BeatPhase.EndlessRequestingFanfare;
        }

        private static bool IsWaitingForCelebrationPhase(BeatPhase phase)
        {
            return phase == BeatPhase.WaitingForCelebration
                || phase == BeatPhase.EndlessWaitingForCelebration;
        }

        private static bool IsCelebratedPhase(BeatPhase phase)
        {
            return phase == BeatPhase.Celebrated || phase == BeatPhase.EndlessCelebrated;
        }

        private static bool IsEndlessPhase(BeatPhase phase)
        {
            return phase == BeatPhase.EndlessWaitingForCelebration
                || phase == BeatPhase.EndlessCelebrated
                || phase == BeatPhase.EndlessRequestingFanfare
                || phase == BeatPhase.EndlessWaitingForFanfare
                || phase == BeatPhase.EndlessDeferredVictory
                || phase == BeatPhase.WaitingForOffering
                || phase == BeatPhase.EndlessIdle;
        }

        private static bool IsBusy(BeatPhase phase)
        {
            return IsWaitingForCelebrationPhase(phase)
                || IsFanfarePhase(phase)
                || phase == BeatPhase.DeferredVictory
                || phase == BeatPhase.EndlessDeferredVictory
                || phase == BeatPhase.WaitingForOffering
                || phase == BeatPhase.WaitingForEndlessChoice;
        }

        private enum BeatPhase
        {
            Idle,
            Celebrated,
            WaitingForCelebration,
            RequestingFanfare,
            WaitingForFanfare,
            DeferredVictory,
            WaitingForEndlessChoice,
            EndlessIdle,
            EndlessCelebrated,
            EndlessWaitingForCelebration,
            EndlessRequestingFanfare,
            EndlessWaitingForFanfare,
            EndlessDeferredVictory,
            WaitingForOffering,
        }
    }
}
