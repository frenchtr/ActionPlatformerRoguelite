using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    [CreateAssetMenu(
        fileName = "EnableManaBarrierEffect",
        menuName = "Action Platformer/Effects/Enable Mana Barrier")]
    public sealed class EnableManaBarrierEffectTemplate : EffectTemplate
    {
        [SerializeField]
        private ConditionTemplate conditionTemplate;

        private ConditionTemplate runtimeTemplate;

        public ConditionTemplate ConditionTemplate => this.conditionTemplate;

        public override IEffect Create(EffectSituation situation)
        {
            return new EnableManaBarrierEffect(situation, this.ResolveCondition());
        }

        private ConditionTemplate ResolveCondition()
        {
            if (this.conditionTemplate != null)
            {
                return this.conditionTemplate;
            }

            if (this.runtimeTemplate == null)
            {
                this.runtimeTemplate = ConditionTemplate.CreateRuntime(
                    "mana-barrier",
                    "Mana Barrier",
                    0f,
                    1,
                    true,
                    ConditionIncomingMitigation.SpendManaBeforeHealth,
                    description: "Mana soaks incoming damage.");
            }

            return this.runtimeTemplate;
        }
    }
}
