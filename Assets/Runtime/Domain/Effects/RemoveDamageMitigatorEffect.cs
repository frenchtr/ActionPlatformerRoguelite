using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Unregisters the <see cref="DamageMitigator"/> created for this host.
    /// </summary>
    public sealed class RemoveDamageMitigatorEffect : Effect
    {
        public RemoveDamageMitigatorEffect(EffectPayload payload)
            : base(payload)
        {
        }

        protected override void InvokeEffect()
        {
            var health = this.Host.Health as Health;
            health?.RemoveDamageMitigators<DamageMitigator>();
        }
    }
}
