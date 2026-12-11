using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Timed window that re-resolves and applies once per <see cref="Tick"/>.
    /// <see cref="Deliver"/> only arms the window so the caller's same-step Tick is the first query.
    /// Targets from each apply are excluded for the rest of the window.
    /// </summary>
    public sealed class ActiveWindowDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private float duration = 0.12f;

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
            this.applyEffects?.Invoke();
            this.ExcludeAppliedTargets();

            this.remaining -= Mathf.Max(0f, deltaTime);
            if (this.remaining <= 0f)
            {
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

        private void ExcludeAppliedTargets()
        {
            if (this.context?.Targets == null)
            {
                return;
            }

            for (var i = 0; i < this.context.Targets.Count; i++)
            {
                var target = this.context.Targets[i];
                if (target != null)
                {
                    this.context.ExcludedTargets.Add(target);
                }
            }
        }

        private void Finish()
        {
            if (!this.active || this.completing)
            {
                return;
            }

            this.completing = true;
            this.active = false;
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            complete?.Invoke();
            this.completing = false;
        }
    }
}
