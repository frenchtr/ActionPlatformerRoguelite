using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ConvertAbilityCostToHealthEffect",
        menuName = "Action Platformer/Effects/Convert Ability Cost To Health")]
    public sealed class ConvertAbilityCostToHealthEffectTemplate : EffectTemplate
    {
        public override IEffect Create(EffectSituation situation)
        {
            return new ConvertAbilityCostToHealthEffect(situation);
        }
    }
}
