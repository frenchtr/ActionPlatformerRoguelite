using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "ApplyConditionEffect",
        menuName = "Action Platformer/Effects/Apply Condition")]
    public sealed class ApplyConditionEffectTemplate : ContentEffectTemplate
    {
        [SerializeField]
        private ConditionTemplate conditionTemplate;

        public ConditionTemplate ConditionTemplate => this.conditionTemplate;

        public override IEffect Create(EffectSituation situation)
        {
            return new ApplyConditionEffect(situation, this.conditionTemplate);
        }
    }
}
