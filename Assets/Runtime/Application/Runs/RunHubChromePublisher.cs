using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Publishes hub meta-shop chrome availability. Does not decide when chrome should show —
    /// callers invoke <see cref="Publish"/> at begin-run, re-anchor, and death-recovery seams.
    /// </summary>
    public sealed class RunHubChromePublisher
    {
        private readonly ISignalBus signalBus;

        public RunHubChromePublisher(ISignalBus signalBus)
        {
            this.signalBus = signalBus;
        }

        public void Publish(bool isAvailable)
        {
            if (this.signalBus == null)
            {
                return;
            }

            this.signalBus.Publish(new HubChromeAvailabilityChangedSignal
            {
                IsAvailable = isAvailable,
            });
            Debug.Log($"[RunHubChromePublisher] Hub chrome available={isAvailable}");
        }
    }
}
