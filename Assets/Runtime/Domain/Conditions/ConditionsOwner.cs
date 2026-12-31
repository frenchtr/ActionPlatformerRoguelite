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

        public void Apply(IConditionTemplate template, GameObject source)
        {
            this.bank?.Apply(template, source);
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
