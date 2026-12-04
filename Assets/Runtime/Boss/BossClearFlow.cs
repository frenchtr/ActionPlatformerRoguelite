using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// After the boss dies: show a boss offering draft, then end the run as Victory.
    /// </summary>
    public sealed class BossClearFlow : IDisposable
    {
        private readonly ISignalBus signalBus;
        private readonly RunEndTracker tracker;
        private readonly Func<bool> pushBossOffering;
        private bool wasDisposed;
        private bool waitingForOffering;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public BossClearFlow(ISignalBus signalBus, RunEndTracker tracker, Func<bool> pushBossOffering)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushBossOffering = pushBossOffering;

            this.signalBus.Subscribe<KilledSignal>(this.OnKilled);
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
            this.signalBus.Unsubscribe<KilledSignal>(this.OnKilled);
            this.signalBus.Unsubscribe<OfferingTakenSignal>(this.OnOfferingTaken);
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.ResetForNewRun();
        }

        private void OnKilled(KilledSignal signal)
        {
            if (this.tracker.HasEnded || this.waitingForOffering || signal.Target == null)
            {
                return;
            }

            if (signal.Target is not Component component)
            {
                return;
            }

            if (component.GetComponent<BossMarker>() == null)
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
