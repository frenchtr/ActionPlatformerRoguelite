using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana
{
    public sealed class Mana : IMana, IDisposable
    {
        private readonly IHasMana entity;
        private readonly ISignalBus signalBus;
        private readonly Stat current;
        private readonly Stat maximum;
        private bool wasDisposed;
        private bool frozen;

        public Stat Current => this.current;
        public Stat Maximum => this.maximum;

        /// <summary>
        /// Sticky God Mode latch. While true, <see cref="Spend"/> does not reduce current mana.
        /// </summary>
        public bool IsFrozen
        {
            get => this.frozen;
            set => this.frozen = value;
        }

        IStat IMana.Current => this.current;
        IStat IMana.Maximum => this.maximum;

        public Mana(IHasMana entity, ISignalBus signalBus, float baseValue)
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
            this.signalBus = signalBus;

            this.maximum.Changed += this.OnMaximumChanged;
            this.ClampCurrentToMaximum();
        }

        public void Spend(IManaSpendSource source, float amount)
        {
            if (this.frozen)
            {
                return;
            }

            this.current.Base = Mathf.Clamp(this.current.Base - amount, 0f, this.maximum.Value);

            var signal = new SpentSignal()
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
            };

            this.signalBus?.Publish(signal);
        }

        /// <summary>
        /// Publishes <see cref="ManaDeniedSignal"/> without changing current mana.
        /// </summary>
        public void NotifySpendRejected(IManaSpendSource source)
        {
            this.signalBus?.Publish(new ManaDeniedSignal
            {
                Source = source,
                Target = this.entity,
            });
        }

        public void Restore(IManaRestoreSource source, float amount)
        {
            this.current.Base = Mathf.Clamp(this.current.Base + amount, 0f, this.maximum.Value);

            var signal = new RestoredSignal()
            {
                Source = source,
                Target = this.entity,
                Amount = amount,
            };

            this.signalBus?.Publish(signal);
        }

        public void Reset()
        {
            this.current.Base = this.maximum.Value;

            var signal = new ManaResetSignal()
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
