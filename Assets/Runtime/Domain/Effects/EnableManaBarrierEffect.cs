using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Applies the persistent mana-barrier condition and arms it to spend mana until removed.
    /// Ranked boons pass the resolved absorption as payload Magnitude.
    /// </summary>
    public sealed class EnableManaBarrierEffect : Effect
    {
        private const float DefaultAbsorptionRatio = 0.5f;

        private readonly ConditionTemplate conditionTemplate;

        public EnableManaBarrierEffect(EffectPayload payload, ConditionTemplate conditionTemplate)
            : base(payload)
        {
            this.conditionTemplate = conditionTemplate;
        }

        protected override void InvokeEffect()
        {
            if (this.conditionTemplate == null)
            {
                return;
            }

            var bank = this.Host.ConditionBank;
            if (bank == null)
            {
                return;
            }

            var ratio = this.Payload.HasMagnitude ? this.Payload.Magnitude : DefaultAbsorptionRatio;
            var templateId = this.conditionTemplate.Id;
            var conditions = bank.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                if (conditions[i] is Condition existing
                    && existing.TemplateId == templateId)
                {
                    existing.ArmSpendManaUntilRemoved();
                    existing.SetAbsorptionRatio(ratio);
                    return;
                }
            }

            var source = bank is Component component ? component.gameObject : null;
            var before = bank.Conditions.Count;
            bank.Apply(this.conditionTemplate, source);

            conditions = bank.Conditions;
            for (var i = before; i < conditions.Count; i++)
            {
                if (conditions[i] is Condition condition)
                {
                    condition.ArmSpendManaUntilRemoved();
                    condition.SetAbsorptionRatio(ratio);
                }
            }
        }
    }
}
