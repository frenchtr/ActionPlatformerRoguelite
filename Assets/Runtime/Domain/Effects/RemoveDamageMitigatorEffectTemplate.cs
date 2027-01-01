using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    [CreateAssetMenu(
        fileName = "RemoveDamageMitigatorEffect",
        menuName = "Action Platformer/Effects/Remove Damage Mitigator")]
    public sealed class RemoveDamageMitigatorEffectTemplate : EffectTemplate
    {
        public override IEffect Create(EffectPayload payload)
        {
            return new RemoveDamageMitigatorEffect(payload);
        }
    }
}
