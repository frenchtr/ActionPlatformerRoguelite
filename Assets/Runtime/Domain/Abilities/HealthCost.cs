using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Gating cost: ready when the owner can afford <see cref="Amount"/>; commit spends that health.
    /// </summary>
    public sealed class HealthCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IHealthSpendSource, IAbilityDenialReporter
    {
        [SerializeField]
        private float amount = 25f;

        public float Amount
        {
            get => this.amount;
            set => this.amount = Mathf.Max(0f, value);
        }

        public bool Evaluate(AbilityContext context)
        {
            if (ShadowstepCostRules.SkipSpendCost(this))
            {
                return true;
            }

            var health = ResolveHealth(context);
            return health != null && health.Current.Value >= this.amount;
        }

        public void Commit(AbilityContext context)
        {
            if (ShadowstepCostRules.SkipSpendCost(this))
            {
                return;
            }

            var health = ResolveHealth(context);
            health?.Spend(this, this.amount);
        }

        public void ReportDenied(AbilityContext context)
        {
            if (ShadowstepCostRules.SkipSpendCost(this))
            {
                return;
            }

            var health = ResolveHealth(context);
            health?.NotifySpendRejected(this);
        }

        private static IHealth ResolveHealth(AbilityContext context)
        {
            if (context?.Owner == null)
            {
                return null;
            }

            var hasHealth = context.Owner.GetComponent<IHasHealth>()
                ?? context.Owner.GetComponentInParent<IHasHealth>();
            return hasHealth?.Health;
        }
    }
}
