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
            this.signalBus = new SignalBus();
        }

        public void Dispose()
        {
            this.signalBus = null;
        }

        void ISignalBus.Subscribe<T>(Action<T> callback)
        {
            this.signalBus?.Subscribe(callback);
        }

        void ISignalBus.Unsubscribe<T>(Action<T> callback)
        {
            this.signalBus?.Unsubscribe(callback);
        }

        void ISignalBus.Publish<T>(T signal)
        {
            this.signalBus?.Publish(signal);
        }

        ISignalScope ISignalBus.CreateScope()
        {
            return this.signalBus?.CreateScope();
        }
    }
}
