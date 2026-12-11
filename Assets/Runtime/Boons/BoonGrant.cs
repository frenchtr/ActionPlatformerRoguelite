using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    /// <summary>
    /// Applies a boon and publishes <see cref="BoonGrantedSignal"/> the same way a room reward does.
    /// </summary>
    public static class BoonGrant
    {
        public static void Apply(IBoon boon, IRunHost host)
        {
            boon?.Apply(host);
        }

        public static void ApplyAsReward(IBoon boon, IRunHost host, ISignalBus signalBus, RunChoiceSource source)
        {
            if (boon == null || signalBus == null)
            {
                return;
            }

            Apply(boon, host);
            signalBus.Publish(new BoonGrantedSignal
            {
                Id = BoonIds.Of(boon),
                DisplayName = boon.DisplayName,
                Description = boon.Description,
                Icon = boon.Icon,
                Source = source,
            });
        }
    }
}
