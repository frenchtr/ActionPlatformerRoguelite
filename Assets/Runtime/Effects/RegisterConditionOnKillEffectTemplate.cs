using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterConditionOnKillEffect",
        menuName = "Action Platformer/Effects/Register Condition On Kill")]
    public sealed class RegisterConditionOnKillEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private ConditionTemplate conditionTemplate;

        public ConditionTemplate ConditionTemplate => this.conditionTemplate;

        public override IEffect Create(EffectSituation situation)
        {
            return new RegisterConditionOnKillEffect(situation, this.conditionTemplate);
        }
    }
}
