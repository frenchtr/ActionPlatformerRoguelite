using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ConvertAbilityCostToHealthEffect",
        menuName = "Action Platformer/Effects/Convert Ability Cost To Health")]
    public sealed class ConvertAbilityCostToHealthEffectTemplate : ContentEffectTemplate
    {
        public override IEffect Create(EffectPayload payload)
        {
            return new ConvertAbilityCostToHealthEffect(payload);
        }
    }
}
