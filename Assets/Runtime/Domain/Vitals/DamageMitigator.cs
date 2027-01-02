using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
{
    /// <summary>
    /// Spends Mana to absorb a share of incoming damage. Holds no Condition reference.
    /// </summary>
    public sealed class DamageMitigator : IIncomingDamageMitigator, IManaSpendSource
    {
        private readonly IMana mana;

        public DamageMitigator(IMana mana, float mitigationPercentage, float mitigationAmount)
        {
            this.mana = mana;
            this.Set(mitigationPercentage, mitigationAmount);
        }

        public float MitigationPercentage { get; private set; }

        public float MitigationAmount { get; private set; }

        public void Set(float mitigationPercentage, float mitigationAmount)
        {
            this.MitigationPercentage = mitigationPercentage < 0f ? 0f : mitigationPercentage;
            this.MitigationAmount = mitigationAmount < 0f ? 0f : mitigationAmount;
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (amount <= 0f)
            {
                return amount;
            }

            var absorbable = Mathf.Min(
                amount,
                (amount * this.MitigationPercentage) + this.MitigationAmount);
            if (absorbable <= 0f)
            {
                return amount;
            }

            if (this.mana == null || this.mana.Current.Value <= 0f)
            {
                return amount;
            }

            var spent = Mathf.Min(absorbable, this.mana.Current.Value);
            if (spent <= 0f)
            {
                return amount;
            }

            this.mana.Spend(this, spent);
            return amount - spent;
        }
    }
}
