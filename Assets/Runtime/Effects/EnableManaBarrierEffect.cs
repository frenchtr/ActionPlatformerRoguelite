using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Applies the persistent mana-barrier condition and arms it to spend mana until removed.
    /// </summary>
    public sealed class EnableManaBarrierEffect : Effect
    {
        private readonly ConditionTemplate conditionTemplate;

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

            var bank = EffectStatResolver.Resolve<IConditionBank>(this.Situation.Subject);
            if (bank == null)
            {
                return;
            }

            var source = bank is Component component ? component.gameObject : null;
            var before = bank.Conditions.Count;
            bank.Apply(this.conditionTemplate, source);

            for (var i = before; i < bank.Conditions.Count; i++)
            {
                if (bank.Conditions[i] is Condition condition)
                {
                    condition.ArmSpendManaUntilRemoved();
                }
            }
        }
    }
}
