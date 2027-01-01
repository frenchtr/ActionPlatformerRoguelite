using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "RegisterConditionOnKillEffect",
        menuName = "Action Platformer/Effects/Register Condition On Kill")]
    public sealed class RegisterConditionOnKillEffectTemplate : ContentEffectTemplate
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
