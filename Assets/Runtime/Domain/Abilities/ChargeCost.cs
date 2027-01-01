using UnityEngine;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Alternative gating cost to <see cref="CooldownCost"/>: spend charges at fire, regen over time.
    /// Implements <see cref="IAbilityCharges"/> for the Ability HUD.
    /// </summary>
    public sealed class ChargeCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IAbilityTickable, IAbilityCharges
    {
        [SerializeField]
        private int maxCharges = 2;

        [SerializeField]
        private float rechargeDuration = 4f;

        private int charges;
        private float rechargeRemaining;
        private IHasAbilityCharges entity;
        private ISignalBus signalBus;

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
            this.PublishChanged();
        }

        /// <summary>
        /// Wires the Ability HUD to this charge clock.
        /// </summary>
        public void BindHud(IHasAbilityCharges entity, ISignalBus signalBus)
        {
            this.entity = entity;
            this.signalBus = signalBus;
            this.PublishChanged();
        }

        public float GetRechargeReadyPercentage()
        {
            if (this.charges >= this.maxCharges || this.rechargeDuration <= 0f)
            {
                return 1f;
            }

            return 1f - (this.RechargeRemaining / this.rechargeDuration);
        }

        public bool Evaluate(AbilityContext context)
        {
            return this.IsShadowstepStrike() || this.charges >= 1;
        }

        public void Commit(AbilityContext context)
        {
            if (this.IsShadowstepStrike() || this.charges <= 0)
            {
                return;
            }

            this.charges--;
            if (this.charges < this.maxCharges && this.rechargeRemaining <= 0f)
            {
                this.rechargeRemaining = this.rechargeDuration;
            }

            this.PublishChanged();
        }

        /// <summary>
        /// Raises or lowers the charge cap. Extra cap grants those charges immediately.
        /// </summary>
        public void AddMaxCharges(int amount)
        {
            if (amount == 0)
            {
                return;
            }

            this.maxCharges = Mathf.Max(1, this.maxCharges + amount);
            if (amount > 0)
            {
                this.charges += amount;
            }

            this.charges = Mathf.Clamp(this.charges, 0, this.maxCharges);
            if (this.charges >= this.maxCharges)
            {
                this.rechargeRemaining = 0f;
            }

            this.PublishChanged();
        }

        /// <summary>
        /// Adds one charge, up to <see cref="MaxCharges"/>, and publishes the HUD change.
        /// </summary>
        public void GrantCharge()
        {
            if (this.charges >= this.maxCharges)
            {
                return;
            }

            this.charges++;
            if (this.charges >= this.maxCharges)
            {
                this.rechargeRemaining = 0f;
            }

            this.PublishChanged();
        }

        public void Tick(float deltaTime)
        {
            if (this.charges >= this.maxCharges)
            {
                if (this.rechargeRemaining != 0f)
                {
                    this.rechargeRemaining = 0f;
                    this.PublishChanged();
                }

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

            this.PublishChanged();
        }

        /// <summary>
        /// Shadowstep Stage 2 is the second half of a cloak that already spent a charge.
        /// </summary>
        private bool IsShadowstepStrike()
        {
            var stage = this.GetComponent<ShadowstepStageCost>();
            return stage != null && stage.IsCloaked;
        }

        private void PublishChanged()
        {
            if (this.entity == null)
            {
                return;
            }

            this.signalBus?.Publish(new AbilityChargesChangedSignal
            {
                Target = this.entity,
                Charges = this.Charges,
                MaxCharges = this.MaxCharges,
                RechargeRemaining = this.RechargeRemaining,
                RechargeDuration = this.rechargeDuration,
            });
        }
    }
}
