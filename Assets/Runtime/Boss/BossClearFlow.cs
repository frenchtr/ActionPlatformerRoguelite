using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// After the boss room clears: optional death-celebration beat, then a boss offering.
    /// The scripted run boss then asks whether to continue into endless mode. Decline ends
    /// the run as Victory. Continue, and every later endless boss, keeps the same run.
    /// </summary>
    public sealed class BossClearFlow : IDisposable
    {
        public const string DefaultRoomId = "Boss";

        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Func<bool> pushBossOffering;
        private readonly Func<bool> pushEndlessPrompt;
        private readonly Action onEndlessContinued;
        private readonly string roomId;
        private readonly bool waitForDeathCelebration;
        private bool wasDisposed;
        private bool waitingForOffering;
        private bool waitingForCelebration;
        private bool waitingForEndlessChoice;
        private bool celebrationFinished;
        private bool endless;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public bool IsWaitingForCelebration => this.waitingForCelebration;

        public bool IsWaitingForEndlessChoice => this.waitingForEndlessChoice;

        public bool IsEndless => this.endless;

        public BossClearFlow(
            ISignalBus signalBus,
            RunEndTracker tracker,
            Func<bool> pushBossOffering,
            string roomId = DefaultRoomId,
            bool waitForDeathCelebration = false,
            Func<bool> pushEndlessPrompt = null,
            Action onEndlessContinued = null)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushBossOffering = pushBossOffering;
            this.pushEndlessPrompt = pushEndlessPrompt;
            this.onEndlessContinued = onEndlessContinued;
            this.roomId = string.IsNullOrEmpty(roomId) ? DefaultRoomId : roomId;
            this.waitForDeathCelebration = waitForDeathCelebration;

            this.signalBus.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.signalBus.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus.Subscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.signalBus.Subscribe<EndlessContinueChoiceSignal>(this.OnEndlessChoice);
            this.signalBus.Subscribe<RunCycleResetSignal>(this.OnRunCycleReset);
        }

        public void ResetForNewRun()
        {
            this.waitingForOffering = false;
            this.waitingForCelebration = false;
            this.waitingForEndlessChoice = false;
            this.celebrationFinished = false;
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
            this.signalBus.Unsubscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus.Unsubscribe<BossDeathCelebratedSignal>(this.OnCelebrationFinished);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
            this.signalBus.Unsubscribe<EndlessContinueChoiceSignal>(this.OnEndlessChoice);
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
                || this.waitingForOffering
                || this.waitingForCelebration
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

            this.OpenOfferingOrEnd();
        }

        private void OnCelebrationFinished(BossDeathCelebratedSignal signal)
        {
            this.celebrationFinished = true;
            if (!this.waitForDeathCelebration || !this.waitingForCelebration || this.tracker.HasEnded)
            {
                return;
            }

            this.OpenOfferingOrEnd();
        }

        private void OpenOfferingOrEnd()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            this.waitingForCelebration = false;
            this.waitingForOffering = true;
            if (this.pushBossOffering == null || !this.pushBossOffering.Invoke())
            {
                this.waitingForOffering = false;
                if (this.endless)
                {
                    this.StayInRun();
                    return;
                }

                this.CompleteVictory();
            }
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            if (!this.waitingForOffering || this.tracker.HasEnded || signal.Source != RunChoiceSource.Offering)
            {
                return;
            }

            this.waitingForOffering = false;
            this.ResolveAfterReward();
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

        private void ResolveAfterReward()
        {
            if (this.tracker.HasEnded)
            {
                return;
            }

            if (this.endless)
            {
                this.StayInRun();
                return;
            }

            if (this.pushEndlessPrompt != null && this.pushEndlessPrompt.Invoke())
            {
                this.waitingForEndlessChoice = true;
                return;
            }

            this.CompleteVictory();
        }

        private void StayInRun()
        {
            this.waitingForOffering = false;
            this.waitingForCelebration = false;
            this.waitingForEndlessChoice = false;
            this.celebrationFinished = false;
            this.tracker.CancelPendingBossVictory();
            this.onEndlessContinued?.Invoke();
        }

        private void CompleteVictory()
        {
            this.waitingForOffering = false;
            this.waitingForEndlessChoice = false;
            this.tracker.CompleteBossVictory();
        }
    }
}
