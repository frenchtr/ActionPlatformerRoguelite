using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Applies the persistent mana-barrier condition and arms it to spend mana until removed.
    /// </summary>
    public sealed class EnableManaBarrierEffect : Effect
    {
        private readonly ConditionTemplate conditionTemplate;

        public EnableManaBarrierEffect(EffectPayload payload, ConditionTemplate conditionTemplate)
            : base(payload)
        {
            this.conditionTemplate = conditionTemplate;
        }

        public EnableManaBarrierEffect(EffectSituation situation, ConditionTemplate conditionTemplate)
            : base(situation)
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

            var ratio = this.Rank.HasValue ? this.Rank.Value : 0.5f;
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
