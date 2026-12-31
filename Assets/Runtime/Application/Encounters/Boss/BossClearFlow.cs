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
        private bool wasDisposed;
        private bool waitingForCelebration;
        private bool waitingForFanfare;
        private bool waitingForOffering;
        private bool waitingForEndlessChoice;
        private bool celebrationFinished;
        private bool publishingFanfareRequest;
        private bool deferredVictory;
        private bool endless;

        public bool IsWaitingForCelebration => this.waitingForCelebration;

        public bool IsWaitingForFanfare => this.waitingForFanfare;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public bool IsWaitingForEndlessChoice => this.waitingForEndlessChoice;

        public bool IsEndless => this.endless;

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
            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.waitingForOffering = false;
            this.waitingForEndlessChoice = false;
            this.celebrationFinished = false;
            this.deferredVictory = false;
            this.endless = false;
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
            this.ResetForNewRun();
        }

        private void OnRunCycleReset(RunCycleResetSignal signal)
        {
            this.ResetForNewRun();
        }

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (this.tracker.HasEnded
                || this.waitingForCelebration
                || this.waitingForFanfare
                || this.waitingForOffering
                || this.waitingForEndlessChoice)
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

            this.BeginFanfareOrReward();
        }

        private void OnCelebrationFinished(BossDeathCelebratedSignal signal)
        {
            this.celebrationFinished = true;
            if (!this.waitForDeathCelebration || !this.waitingForCelebration || this.tracker.HasEnded)
            {
                return;
            }

            this.BeginFanfareOrReward();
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

            this.FinishBossClear();
        }

        private void BeginFanfareOrReward()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (!this.waitForVictoryFanfare)
            {
                this.FinishBossClear();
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
                this.FinishBossClear();
                return;
            }

            if (!request.Accepted && this.waitingForFanfare && !this.tracker.HasEnded)
            {
                this.FinishBossClear();
            }
        }

        private void FinishBossClear()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            if (this.endless)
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

            this.waitingForEndlessChoice = true;
            if (this.pushScriptedSummary != null && this.pushScriptedSummary.Invoke(summary))
            {
                return;
            }

            this.waitingForEndlessChoice = false;
            this.CompleteVictory();
        }

        private void OpenEndlessOfferingOrStay()
        {
            this.waitingForOffering = true;
            if (this.pushBossOffering != null && this.pushBossOffering.Invoke())
            {
                return;
            }

            this.StayInRun();
        }

        private void OnOfferingResolved(OfferingResolvedSignal signal)
        {
            if (!this.endless
                || !this.waitingForOffering
                || this.tracker.HasEnded)
            {
                return;
            }

            this.StayInRun();
        }

        private void OnEndlessChoice(EndlessContinueChoiceSignal signal)
        {
            if (!this.waitingForEndlessChoice || this.tracker.HasEnded)
            {
                return;
            }

            this.waitingForEndlessChoice = false;
            if (!signal.ContinueRun)
            {
                this.CompleteVictory();
                return;
            }

            this.endless = true;
            this.StayInRun();
        }

        private void StayInRun()
        {
            this.waitingForOffering = false;
            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.waitingForEndlessChoice = false;
            this.celebrationFinished = false;
            this.tracker.CancelPendingBossVictory();
            this.onEndlessContinued?.Invoke();
        }

        private void CompleteVictory()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            this.waitingForCelebration = false;
            this.waitingForFanfare = false;
            this.waitingForOffering = false;
            this.waitingForEndlessChoice = false;
            this.tracker.CompleteBossVictory();
        }
    }
}
