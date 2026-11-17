using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public sealed class Health : IHealth, IDisposable
    {
        private readonly IHasHealth entity;
        private readonly ISignalBus signalBus;
        private readonly Stat current;
        private readonly Stat maximum;
        private bool wasDisposed;
        private bool isDead;

        public Stat Current => this.current;
        public Stat Maximum => this.maximum;
        public bool IsDead => this.isDead;

        /// <summary>
        /// When true, <see cref="TakeDamage"/> is a no-op. Used by the developer console god-mode cheat.
        /// </summary>
        public bool IsInvulnerable { get; set; }

        IStat IHealth.Current => this.current;
        IStat IHealth.Maximum => this.maximum;
        
        public Health(IHasHealth entity, ISignalBus signalBus, float baseValue)
        {
            this.current = new Stat()
            {
                Base = baseValue,
            };
            this.maximum = new Stat()
            {
                Base = baseValue,
            };
            
            this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
            this.current = this.current ?? throw new ArgumentNullException(nameof(this.current));
            this.maximum = this.maximum ?? throw new ArgumentNullException(nameof(this.maximum));
            this.signalBus = signalBus;

            this.maximum.Changed += this.OnMaximumChanged;
            this.ClampCurrentToMaximum();
        }

        private void SetCurrent(float value)
        {
            this.current.Base = Mathf.Clamp(value, 0f, this.maximum.Value);
        }

        public void TakeDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (this.isDead || this.IsInvulnerable)
            {
                return;
            }

            this.current.Base = Mathf.Clamp(this.current.Base - amount, 0f, this.maximum.Value);

            var signal = new DamagedSignal()
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
                Type = type,
            };

            this.signalBus?.Publish(signal);

            if (this.current.Base > 0f)
            {
                return;
            }

            this.isDead = true;
            this.signalBus?.Publish(new DiedSignal
            {
                Source = source,
                Target = this.entity,
                Type = type,
            });
        }

        public void Heal(IHealingSource source, float amount)
        {
            if (this.isDead)
            {
                return;
            }

            this.current.Base = Mathf.Clamp(this.current.Base + amount, 0f, this.maximum.Value);

            var signal = new HealedSignal()
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
            };

            this.signalBus?.Publish(signal);
        }

        public void Reset()
        {
            this.isDead = false;
            this.current.Base = this.maximum.Value;

            var signal = new HealthResetSignal()
            {
                Target = this.entity,
            };

            this.signalBus?.Publish(signal);
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.maximum.Changed -= this.OnMaximumChanged;
        }

        private void OnMaximumChanged()
        {
            this.ClampCurrentToMaximum();
        }

        private void ClampCurrentToMaximum()
        {
            if (this.current.Base > this.maximum.Value)
            {
                this.current.Base = this.maximum.Value;
            }
        }
    }
}
