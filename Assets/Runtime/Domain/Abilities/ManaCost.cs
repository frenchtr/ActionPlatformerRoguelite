using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Gating cost: ready when the owner can afford <see cref="Amount"/>; commit spends that mana.
    /// </summary>
    public sealed class ManaCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IManaSpendSource, IAbilityDenialReporter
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

            var mana = ResolveMana(context);
            return mana != null && (mana.IsFrozen || mana.Current.Value >= this.amount);
        }

        public void Commit(AbilityContext context)
        {
            if (ShadowstepCostRules.SkipSpendCost(this))
            {
                return;
            }

            var mana = ResolveMana(context);
            mana?.Spend(this, this.amount);
        }

        public void ReportDenied(AbilityContext context)
        {
            if (ShadowstepCostRules.SkipSpendCost(this))
            {
                return;
            }

            var mana = ResolveMana(context);
            mana?.NotifySpendRejected(this);
        }

        private static IMana ResolveMana(AbilityContext context)
        {
            if (context?.Owner == null)
            {
                return null;
            }

            var hasMana = context.Owner.GetComponent<IHasMana>()
                ?? context.Owner.GetComponentInParent<IHasMana>();
            return hasMana?.Mana;
        }
    }
}
