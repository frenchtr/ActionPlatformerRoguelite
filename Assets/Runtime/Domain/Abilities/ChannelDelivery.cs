using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// First-class channel: after fire, ticks Resolve+Effects on an interval until Stop.
    /// Tick costs are committed when <see cref="commitTickCosts"/> is set on the owning Ability path.
    /// </summary>
    public sealed class ChannelDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private float tickInterval = 0.5f;

        [SerializeField]
        private bool tickImmediately = true;

        private bool active;
        private float elapsed;
        private Action applyEffects;
        private Action onComplete;
        private AbilityContext context;
        private Action onTick;

        public float TickInterval
        {
            get => this.tickInterval;
            set => this.tickInterval = Mathf.Max(0.01f, value);
        }

        /// <summary>Optional hook invoked before each tick's resolve/effects (tick costs / conditions).</summary>
        public void SetTickHook(Action hook)
        {
            this.onTick = hook;
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            this.active = true;
            this.elapsed = 0f;
            context.Phase = AbilityPhase.Channeling;
            context.ChannelTickIndex = 0;

            if (this.tickImmediately)
            {
                this.RunTick();
            }
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.active)
            {
                return;
            }

            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            this.context = context ?? this.context;

            this.elapsed += Mathf.Max(0f, deltaTime);
            var interval = Mathf.Max(0.01f, this.tickInterval);
            while (this.active && this.elapsed >= interval)
            {
                this.elapsed -= interval;
                this.RunTick();
            }
        }

        public void Stop(AbilityContext context)
        {
            if (!this.active)
            {
                return;
            }

            this.active = false;
            var complete = this.onComplete;
            this.Clear();
            complete?.Invoke();
        }

        private void RunTick()
        {
            if (this.context == null)
            {
                return;
            }

            this.onTick?.Invoke();
            if (this.context.WasCancelled)
            {
                this.Stop(this.context);
                return;
            }

            this.context.Ability?.ResolveTargets(this.context);
            this.applyEffects?.Invoke();
            this.context.ChannelTickIndex++;
        }

        private void Clear()
        {
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
        }
    }
}
