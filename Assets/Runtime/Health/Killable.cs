using System;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public sealed class Killable : IDisposable
    {
        private readonly IHasHealth entity;
        private readonly ISignalBus signalBus;
        private readonly bool destroyOnKill;
        private readonly Action destroy;
        private bool wasDisposed;
        private bool isKilled;

        public bool IsKilled => this.isKilled;

        public Killable(IHasHealth entity, ISignalBus signalBus, bool destroyOnKill, Action destroy = null)
        {
            this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
            this.signalBus = signalBus;
            this.destroyOnKill = destroyOnKill;
            this.destroy = destroy;

            this.signalBus?.Subscribe<DamagedSignal>(this.OnDamaged);
        }

        public void Kill()
        {
            if (this.isKilled)
            {
                return;
            }

            this.isKilled = true;

            var signal = new KilledSignal
            {
                Target = this.entity,
            };

            this.signalBus?.Publish(signal);

            if (this.destroyOnKill)
            {
                this.destroy?.Invoke();
            }
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.signalBus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (this.isKilled)
            {
                return;
            }

            if (!ReferenceEquals(signal.Target, this.entity))
            {
                return;
            }

            if (this.entity.Health.Current.Value > 0f)
            {
                return;
            }

            this.Kill();
        }
    }
}
