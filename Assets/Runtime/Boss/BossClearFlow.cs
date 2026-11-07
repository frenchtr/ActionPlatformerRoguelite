using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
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
        private readonly Action pushBossOffering;
        private bool wasDisposed;
        private bool waitingForOffering;

        public bool IsWaitingForOffering => this.waitingForOffering;

        public BossClearFlow(ISignalBus signalBus, RunEndTracker tracker, Action pushBossOffering)
        {
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
            this.pushBossOffering = pushBossOffering;

            this.signalBus.Subscribe<KilledSignal>(this.OnKilled);
            this.signalBus.Subscribe<OfferingTakenSignal>(this.OnOfferingTaken);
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
        }

        private void OnKilled(KilledSignal signal)
        {
            if (this.tracker.HasEnded || signal.Target == null)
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

            if (this.pushBossOffering == null)
            {
                this.CompleteVictory();
                return;
            }

            this.pushBossOffering.Invoke();
        }

        private void OnOfferingTaken(OfferingTakenSignal signal)
        {
            if (!this.waitingForOffering || this.tracker.HasEnded)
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
