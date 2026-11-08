using System;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Signal Bus")]
    public sealed class ScriptableSignalBus : ScriptableObject, ISignalBus
    {
        private SignalBus signalBus;

        public void Initialize()
        {
            // Keep an existing bus so late/early subscribers are not wiped on re-init.
            this.signalBus ??= new SignalBus();
        }

        public void Dispose()
        {
            this.signalBus = null;
        }

        private SignalBus Bus
        {
            get
            {
                this.signalBus ??= new SignalBus();
                return this.signalBus;
            }
        }

        void ISignalBus.Subscribe<T>(Action<T> callback)
        {
            this.Bus.Subscribe(callback);
        }

        void ISignalBus.Unsubscribe<T>(Action<T> callback)
        {
            this.signalBus?.Unsubscribe(callback);
        }

        void ISignalBus.Publish<T>(T signal)
        {
            this.Bus.Publish(signal);
        }

        ISignalScope ISignalBus.CreateScope()
        {
            return this.Bus.CreateScope();
        }
    }
}
