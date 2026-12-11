using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "ApplyConditionEffect",
        menuName = "Action Platformer/Effects/Apply Condition")]
    public sealed class ApplyConditionEffectTemplate : EffectTemplate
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
