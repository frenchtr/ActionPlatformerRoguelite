using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Conditions owner over a Condition Bank.
    /// </summary>
    public sealed class ConditionsOwner : IConditions
    {
        private readonly IConditionBank bank;

        public ConditionsOwner(IConditionBank bank)
        {
            this.bank = bank;
        }

        public IConditionBank Bank => this.bank;

        public ICondition Apply(
            IConditionTemplate template,
            object source,
            GameObject originator,
            float magnitude = 1f)
        {
            return this.bank?.Apply(template, source, originator, magnitude);
        }

        public void Clear()
        {
            this.bank?.Clear();
        }

        public static IConditions FromRoot(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            var bank = root.GetComponent<ConditionBank>()
                ?? root.GetComponentInChildren<ConditionBank>(true);
            return bank != null ? new ConditionsOwner(bank) : null;
        }
    }
}
