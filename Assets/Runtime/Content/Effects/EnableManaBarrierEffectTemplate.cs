using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "EnableManaBarrierEffect",
        menuName = "Action Platformer/Effects/Enable Mana Barrier")]
    public sealed class EnableManaBarrierEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private ConditionTemplate conditionTemplate;

        public ConditionTemplate ConditionTemplate => this.conditionTemplate;

        public override IEffect Create(EffectContext context)
        {
            return new EnableManaBarrierEffect(context, this.conditionTemplate);
        }
    }
}
