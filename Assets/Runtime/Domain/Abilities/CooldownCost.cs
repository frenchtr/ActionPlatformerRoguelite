using System;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Gating cost: ready when remaining &lt;= 0; commit starts the cooldown timer.
    /// Implements <see cref="IAbilityCooldown"/> for HUD / loadout facades.
    /// </summary>
    public sealed class CooldownCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IAbilityCooldownTuning, IAbilityTickable
    {
        [SerializeField]
        private float duration = 3f;

        private IHasAbilityCooldown entity;
        private ISignalBus signalBus;
        private float remaining;

        public bool IsReady => this.remaining <= 0f;

        public float Remaining => Mathf.Max(0f, this.remaining);

        public float Duration => this.duration;

        public void Configure(IHasAbilityCooldown entity, ISignalBus signalBus, float initialDuration)
        {
            this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
            this.signalBus = signalBus;
            this.SetDuration(initialDuration);
        }

        public void SetDuration(float value)
        {
            this.duration = Mathf.Max(0f, value);
            if (this.remaining > this.duration)
            {
                this.remaining = this.duration;
            }
        }

        public float GetReadyPercentage()
        {
            if (this.IsReady || this.duration <= 0f)
            {
                return 1f;
            }

            return 1f - (this.Remaining / this.duration);
        }

        public bool Evaluate(AbilityContext context)
        {
            return this.IsReady;
        }

        public void Commit(AbilityContext context)
        {
            this.remaining = this.duration;
            this.PublishCast();
            this.PublishCooldownChanged();
        }

        public void Tick(float deltaTime)
        {
            if (this.IsReady)
            {
                return;
            }

            this.remaining = Mathf.Max(0f, this.remaining - Mathf.Max(0f, deltaTime));
            this.PublishCooldownChanged();
        }

        public void ResetCooldown()
        {
            this.remaining = 0f;
            this.PublishCooldownChanged();
        }

        /// <summary>
        /// Starts cooldown without publishing cast (used by tests that want timer-only behaviour).
        /// Prefer <see cref="Commit"/> during normal casts.
        /// </summary>
        public bool TryBeginCooldown()
        {
            if (!this.IsReady)
            {
                return false;
            }

            this.remaining = this.duration;
            this.PublishCast();
            this.PublishCooldownChanged();
            return true;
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
                Duration = this.duration,
                IsReady = this.IsReady,
            });
        }
    }
}
