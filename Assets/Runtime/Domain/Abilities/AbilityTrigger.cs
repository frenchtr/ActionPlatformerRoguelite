using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public abstract class AbilityTrigger : MonoBehaviour, ITrigger, IAbilityTickable
    {
        public event Action Triggered;

        public event Action Stopped;

        public abstract void Pull();

        public abstract void Release();

        public virtual void Tick(float deltaTime)
        {
        }

        protected void RaiseTriggered()
        {
            this.Triggered?.Invoke();
        }

        protected void RaiseStopped()
        {
            this.Stopped?.Invoke();
        }
    }
}
