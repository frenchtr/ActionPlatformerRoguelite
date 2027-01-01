using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Gating cost and stage state for Shadowstep.
    /// Stage 1 (cloak) casts while the Stage 1 cooldown is ready and starts no cooldown;
    /// the Stage 1 cooldown starts only when the cloak breaks. While cloaked, Stage 2
    /// (strike) is ready at once. Taking damage breaks the cloak, returns to Stage 1,
    /// and starts the Stage 1 cooldown.
    /// </summary>
    public sealed class ShadowstepStageCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IAbilityCooldownTuning, IAbilityTickable
    {
        [SerializeField]
        private float stageOneCooldown = 8f;

        [SerializeField]
        private float damageBreakEpsilon = 0.001f;

        private IHasAbilityCooldown entity;
        private ISignalBus signalBus;
        private float remaining;
        private bool cloaked;
        private float cloakedHealth;

        public bool IsCloaked => this.cloaked;

        public ShadowstepCastStage CastStage { get; private set; } = ShadowstepCastStage.None;

        /// <summary>HUD stage id: 2 while the player is cloaked and Stage 2 strike is ready, else 1.</summary>
        public int StageIndex => this.cloaked ? ShadowstepStages.Strike : ShadowstepStages.Cloak;

        public float StageOneCooldown
        {
            get => this.stageOneCooldown;
            set => this.SetDuration(value);
        }

        public bool IsReady => this.cloaked || this.remaining <= 0f;

        public float Remaining => Mathf.Max(0f, this.remaining);

        public float Duration => this.stageOneCooldown;

        public void Bind(IHasAbilityCooldown target, ISignalBus bus)
        {
            this.entity = target;
            this.signalBus = bus;
            this.PublishCooldownChanged();
        }

        public void SetDuration(float value)
        {
            this.stageOneCooldown = Mathf.Max(0f, value);
            if (this.remaining > this.stageOneCooldown)
            {
                this.remaining = this.stageOneCooldown;
            }
        }

        public float GetReadyPercentage()
        {
            if (this.cloaked || this.remaining <= 0f || this.stageOneCooldown <= 0f)
            {
                return 1f;
            }

            return 1f - (this.Remaining / this.stageOneCooldown);
        }

        public bool Evaluate(AbilityContext context)
        {
            return this.IsReady;
        }

        public void Commit(AbilityContext context)
        {
            if (this.cloaked)
            {
                this.CastStage = ShadowstepCastStage.Strike;
            }
            else
            {
                this.CastStage = ShadowstepCastStage.Cloak;
                this.cloaked = true;
                this.CaptureHealth();
            }

            this.PublishCast();
            this.PublishCooldownChanged();
        }

        public void Tick(float deltaTime)
        {
            if (this.cloaked)
            {
                if (this.HasTakenDamage())
                {
                    this.BreakCloak();
                }

                return;
            }

            if (this.remaining <= 0f)
            {
                return;
            }

            this.remaining = Mathf.Max(0f, this.remaining - Mathf.Max(0f, deltaTime));
            this.PublishCooldownChanged();
        }

        public void ResetCooldown()
        {
            this.cloaked = false;
            this.CastStage = ShadowstepCastStage.None;
            this.remaining = 0f;
            this.PublishCooldownChanged();
        }

        /// <summary>
        /// Ends the cloak, returns to Stage 1, and starts the Stage 1 cooldown.
        /// Does nothing when the player is not cloaked.
        /// </summary>
        public void BreakCloak()
        {
            if (!this.cloaked)
            {
                return;
            }

            this.cloaked = false;
            this.CastStage = ShadowstepCastStage.None;
            this.remaining = this.stageOneCooldown;
            this.PublishCooldownChanged();
        }

        private void OnDestroy()
        {
            this.cloaked = false;
            this.CastStage = ShadowstepCastStage.None;
        }

        private void CaptureHealth()
        {
            var health = this.ResolveOwnerHealth();
            this.cloakedHealth = health != null && health.Health != null
                ? health.Health.Current.Value
                : 0f;
        }

        private bool HasTakenDamage()
        {
            var health = this.ResolveOwnerHealth();
            if (health == null || health.Health == null)
            {
                return false;
            }

            return health.Health.Current.Value < this.cloakedHealth - Mathf.Max(0f, this.damageBreakEpsilon);
        }

        private IHasHealth ResolveOwnerHealth()
        {
            if (this.entity is Component component)
            {
                var fromEntity = component.GetComponentInParent<IHasHealth>()
                    ?? component.GetComponentInChildren<IHasHealth>(true);
                if (fromEntity != null)
                {
                    return fromEntity;
                }
            }

            return this.GetComponentInParent<IHasHealth>()
                ?? this.GetComponentInChildren<IHasHealth>(true);
        }

        private void PublishCast()
        {
            if (this.entity == null)
            {
                return;
            }

            this.signalBus?.Publish(new AbilityCastSignal { Target = this.entity });
        }

        private void PublishCooldownChanged()
        {
            if (this.entity == null)
            {
                return;
            }

            this.signalBus?.Publish(new AbilityCooldownChangedSignal
            {
                Target = this.entity,
                Remaining = this.Remaining,
                Duration = this.stageOneCooldown,
                IsReady = this.IsReady,
            });
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.stageOneCooldown = Mathf.Max(0f, this.stageOneCooldown);
            this.damageBreakEpsilon = Mathf.Max(0f, this.damageBreakEpsilon);
        }
#endif
    }
}
