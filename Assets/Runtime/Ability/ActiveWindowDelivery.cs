using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Timed window that overlaps once per <see cref="Tick"/> and applies on the tick that closes it.
    /// <see cref="Deliver"/> only arms the window so the caller's same-step Tick is the first query.
    /// Anyone who overlapped during the window is hit once, on that closing tick.
    /// Stopping the window before it closes applies nothing.
    /// </summary>
    public sealed class ActiveWindowDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private float duration = 0.12f;

        private readonly List<IHasHealth> struck = new();
        private bool active;
        private bool completing;
        private float remaining;
        private Action applyEffects;
        private Action onComplete;
        private AbilityContext context;

        public float Duration => this.duration;

        public float Remaining => this.active ? Mathf.Max(0f, this.remaining) : 0f;

        public bool IsActive => this.active;

        public void SetDuration(float value)
        {
            this.duration = Mathf.Max(0f, value);
            if (this.active && this.remaining > this.duration)
            {
                this.remaining = this.duration;
            }
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            this.active = true;
            this.completing = false;
            this.remaining = this.duration;
            this.struck.Clear();
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.context = context ?? this.context;
            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            if (this.context == null)
            {
                return;
            }

            this.context.Ability?.ResolveTargets(this.context);
            this.CollectNewTargets();

            this.remaining -= Mathf.Max(0f, deltaTime);
            if (this.remaining <= 0f)
            {
                this.ApplyStruck();
                this.Finish();
            }
        }

        public void Stop(AbilityContext context)
        {
            if (!this.active)
            {
                return;
            }

            this.context = context ?? this.context;
            this.Finish();
        }

        private void CollectNewTargets()
        {
            if (this.context?.Targets == null)
            {
                return;
            }

            for (var i = 0; i < this.context.Targets.Count; i++)
            {
                var target = this.context.Targets[i];
                if (target == null || !this.context.ExcludedTargets.Add(target))
                {
                    continue;
                }

                this.struck.Add(target);
            }
        }

        private void ApplyStruck()
        {
            if (this.context == null)
            {
                return;
            }

            this.context.Targets.Clear();
            for (var i = 0; i < this.struck.Count; i++)
            {
                this.context.Targets.Add(this.struck[i]);
            }

            this.applyEffects?.Invoke();
        }

        private void Finish()
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.completing = true;
            this.active = false;
            this.struck.Clear();
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
            this.completing = false;
        }
    }
}
