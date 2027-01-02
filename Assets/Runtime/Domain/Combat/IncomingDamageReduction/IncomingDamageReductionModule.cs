using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction
{
    public sealed class IncomingDamageReductionModule
        : CharacterModule,
            IIncomingDamageReduction,
            IIncomingDamageMitigator,
            IEffectSource
    {
        public const float DefaultMaxReduction = 0.4f;

        [SerializeField]
        [Range(0f, 1f)]
        private float maxReduction = DefaultMaxReduction;

        private HealthBehaviour health;
        private bool registeredMitigator;

        private bool baselineCaptured;
        private float baselineReductionFraction;

        private float reductionFraction;

        public override int Priority => 12;

        public float ReductionFraction => this.reductionFraction;

        public float MaxReduction => this.maxReduction;

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);
            this.CaptureBaseline();
        }

        private void OnEnable()
        {
            this.TryRegisterMitigator();
        }

        private void OnDisable()
        {
            this.UnregisterMitigator();
        }

        public void AddReduction(float amount)
        {
            this.reductionFraction = Mathf.Clamp(
                this.reductionFraction + amount,
                0f,
                this.maxReduction);
        }

        public void CaptureBaseline()
        {
            if (this.baselineCaptured)
            {
                return;
            }

            this.baselineCaptured = true;
            this.baselineReductionFraction = this.reductionFraction;
        }

        public void ResetTuning()
        {
            this.CaptureBaseline();
            this.reductionFraction = this.baselineReductionFraction;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.TryRegisterMitigator();
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            var factor = 1f - Mathf.Clamp01(this.reductionFraction);
            return amount * factor;
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredMitigator || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddDamageMitigator(this);
            this.registeredMitigator = true;
        }

        private void UnregisterMitigator()
        {
            if (!this.registeredMitigator || this.health?.Health == null)
            {
                this.registeredMitigator = false;
                return;
            }

            this.health.Health.RemoveDamageMitigator(this);
            this.registeredMitigator = false;
        }
    }
}