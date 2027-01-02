using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Applies the Mana Barrier Condition asset. Rank reaches the mitigator as Condition Magnitude.
    /// A missing template does nothing and logs one editor error.
    /// </summary>
    public sealed class EnableManaBarrierEffect : Effect
    {
        public const string MissingTemplateError =
            "Enable Mana Barrier requires a Mana Barrier Condition template asset.";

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
                Debug.LogError(MissingTemplateError);
                return;
            }

            var bank = this.Host.ConditionBank;
            if (bank == null)
            {
                return;
            }

            var magnitude = this.Payload.Magnitude;
            var conditions = bank.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                if (conditions[i] is Condition existing
                    && ReferenceEquals(existing.Template, this.conditionTemplate))
                {
                    existing.Magnitude = magnitude;
                    existing.Apply(new ConditionPayload(bank));
                    return;
                }
            }

            var originator = bank is Component component ? component.gameObject : null;
            bank.Apply(
                this.conditionTemplate,
                this.SourceObject,
                originator,
                magnitude);
        }
    }
}
