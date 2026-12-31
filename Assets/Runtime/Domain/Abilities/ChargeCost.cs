using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Alternative gating cost to <see cref="CooldownCost"/>: spend charges at fire, regen over time.
    /// </summary>
    public sealed class ChargeCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IAbilityTickable
    {
        [SerializeField]
        private int maxCharges = 2;

        [SerializeField]
        private float rechargeDuration = 4f;

        private int charges;
        private float rechargeRemaining;

        public int Charges => this.charges;

        public int MaxCharges => this.maxCharges;

        public float RechargeDuration => this.rechargeDuration;

        public float RechargeRemaining => Mathf.Max(0f, this.rechargeRemaining);

        private void Awake()
        {
            this.charges = Mathf.Max(0, this.maxCharges);
        }

        public void Configure(int max, float recharge)
        {
            this.maxCharges = Mathf.Max(1, max);
            this.rechargeDuration = Mathf.Max(0.01f, recharge);
            this.charges = this.maxCharges;
            this.rechargeRemaining = 0f;
        }

        public bool Evaluate(AbilityContext context)
        {
            return this.charges >= 1;
        }

        public void Commit(AbilityContext context)
        {
            if (this.charges <= 0)
            {
                return;
            }

            this.charges--;
            if (this.charges < this.maxCharges && this.rechargeRemaining <= 0f)
            {
                this.rechargeRemaining = this.rechargeDuration;
            }
        }

        public void Grant(int amount = 1)
        {
            if (amount <= 0)
            {
                return;
            }

            this.charges = Mathf.Min(this.maxCharges, this.charges + amount);
            if (this.charges >= this.maxCharges)
            {
                this.rechargeRemaining = 0f;
            }
        }

        public void Tick(float deltaTime)
        {
            if (this.charges >= this.maxCharges)
            {
                this.rechargeRemaining = 0f;
                return;
            }

            if (this.rechargeRemaining <= 0f)
            {
                this.rechargeRemaining = this.rechargeDuration;
            }

            this.rechargeRemaining -= Mathf.Max(0f, deltaTime);
            while (this.rechargeRemaining <= 0f && this.charges < this.maxCharges)
            {
                this.charges++;
                if (this.charges < this.maxCharges)
                {
                    this.rechargeRemaining += this.rechargeDuration;
                }
                else
                {
                    this.rechargeRemaining = 0f;
                }
            }
        }
    }
}
