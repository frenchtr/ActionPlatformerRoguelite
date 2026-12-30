using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    public sealed class InstantDelivery : MonoBehaviour, IAbilityDelivery
    {
        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            applyEffects?.Invoke();
            onComplete?.Invoke();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
        }

        public void Stop(AbilityContext context)
        {
        }
    }
}
