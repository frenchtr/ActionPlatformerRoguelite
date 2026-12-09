using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// Applies an offering and publishes <see cref="OfferingTakenSignal"/> the same way a room-reward pick does.
    /// </summary>
    public static class OfferingGrant
    {
        public static void Apply(IOffering offering, IOfferingHost host)
        {
            offering?.Apply(host);
        }

        public static void ApplyAsRoomReward(IOffering offering, IOfferingHost host, ISignalBus signalBus)
        {
            if (offering == null || signalBus == null)
            {
                return;
            }

            Apply(offering, host);
            signalBus.Publish(new OfferingTakenSignal
            {
                Id = OfferingIds.Of(offering),
                DisplayName = offering.DisplayName,
                Description = offering.Description,
                Icon = offering.Icon,
                Source = RunChoiceSource.Offering,
            });
        }
    }
}
