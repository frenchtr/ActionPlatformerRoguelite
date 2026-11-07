using System;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public sealed class SignatureAbility : IAbilityCooldown
    {
        private readonly IHasAbilityCooldown entity;
        private readonly ISignalBus signalBus;
        private float duration;
        private float remaining;

        public bool IsReady => this.remaining <= 0f;

        public float Remaining => Mathf.Max(0f, this.remaining);

        public float Duration => this.duration;

        public SignatureAbility(IHasAbilityCooldown entity, ISignalBus signalBus, float duration)
        {
            this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
            this.signalBus = signalBus;
            this.duration = Mathf.Max(0f, duration);
            this.remaining = 0f;
        }

        public float GetReadyPercentage()
        {
            if (this.IsReady || this.duration <= 0f)
            {
                return 1f;
            }

            return 1f - (this.Remaining / this.duration);
        }

        public bool TryCast()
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

        public void Tick(float deltaTime)
        {
            if (this.IsReady)
            {
                return;
            }

            var wasCooling = this.remaining > 0f;
            this.remaining = Mathf.Max(0f, this.remaining - Mathf.Max(0f, deltaTime));

            if (wasCooling && this.remaining <= 0f)
            {
                this.PublishCooldownChanged();
            }
        }

        public void Reset()
        {
            this.remaining = 0f;
            this.PublishCooldownChanged();
        }

        public void SetDuration(float value)
        {
            this.duration = Mathf.Max(0f, value);
            if (this.remaining > this.duration)
            {
                this.remaining = this.duration;
            }
        }

        private void PublishCast()
        {
            var signal = new AbilityCastSignal
            {
                Target = this.entity,
            };

            this.signalBus?.Publish(signal);
        }

        private void PublishCooldownChanged()
        {
            var signal = new AbilityCooldownChangedSignal
            {
                Target = this.entity,
                Remaining = this.Remaining,
                Duration = this.duration,
                IsReady = this.IsReady,
            };

            this.signalBus?.Publish(signal);
        }
    }
}
