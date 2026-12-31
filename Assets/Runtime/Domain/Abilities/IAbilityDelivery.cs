using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public interface IAbilityDelivery
    {
        /// <summary>
        /// Starts delivery. Call <paramref name="applyEffects"/> whenever targets should receive effects.
        /// Call <paramref name="onComplete"/> when this delivery has finished (channels call it on stop).
        /// </summary>
        void Deliver(AbilityContext context, Action applyEffects, Action onComplete);

        /// <summary>Optional per-frame update while the ability remains in Firing/Channeling.</summary>
        void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete);

        /// <summary>Request an early stop (channel release / interrupt).</summary>
        void Stop(AbilityContext context);
    }
}
