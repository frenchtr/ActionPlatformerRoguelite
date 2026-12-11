using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Multi-hop delivery: apply effects, then re-resolve from the last target with exclusions.
    /// </summary>
    public sealed class ChainDelivery : MonoBehaviour, IAbilityDelivery
    {
        [SerializeField]
        private int maxHops = 3;

        [SerializeField]
        private float hopDelay;

        [SerializeField]
        private float falloffPerHop = 0.85f;

        private bool active;
        private float delayRemaining;
        private AbilityContext context;
        private Action applyEffects;
        private Action onComplete;
        private IHasHealth lastTarget;

        public int MaxHops
        {
            get => this.maxHops;
            set => this.maxHops = Mathf.Max(1, value);
        }

        public void Deliver(AbilityContext context, Action applyEffects, Action onComplete)
        {
            this.context = context;
            this.applyEffects = applyEffects;
            this.onComplete = onComplete;
            this.active = true;
            this.delayRemaining = 0f;
            context.HopIndex = 0;
            context.FalloffMultiplier = 1f;

            this.ApplyCurrentHop();
            if (!this.active)
            {
                return;
            }

            if (this.hopDelay <= 0f)
            {
                this.ContinueSync();
            }
        }

        public void Tick(AbilityContext context, float deltaTime, Action applyEffects, Action onComplete)
        {
            if (!this.active || this.hopDelay <= 0f)
            {
                return;
            }

            this.applyEffects = applyEffects ?? this.applyEffects;
            this.onComplete = onComplete ?? this.onComplete;
            this.context = context ?? this.context;

            this.delayRemaining -= Mathf.Max(0f, deltaTime);
            if (this.delayRemaining > 0f)
            {
                return;
            }

            if (!this.AdvanceHop())
            {
                this.Finish();
                return;
            }

            this.delayRemaining = this.hopDelay;
        }

        public void Stop(AbilityContext context)
        {
            if (!this.active)
            {
                return;
            }

            this.Finish();
        }

        private void ContinueSync()
        {
            while (this.active && this.AdvanceHop())
            {
            }

            if (this.active)
            {
                this.Finish();
            }
        }

        private bool AdvanceHop()
        {
            if (this.context == null || this.context.HopIndex + 1 >= this.maxHops)
            {
                return false;
            }

            if (this.lastTarget == null)
            {
                return false;
            }

            foreach (var target in this.context.Targets)
            {
                if (target != null)
                {
                    this.context.ExcludedTargets.Add(target);
                }
            }

            this.context.HopIndex++;
            this.context.FalloffMultiplier *= this.falloffPerHop;

            if (this.lastTarget is MonoBehaviour behaviour)
            {
                var aim = this.context.AimData;
                aim.Origin = behaviour.transform.position;
                aim.LockedTarget = null;
                this.context.AimData = aim;
            }

            this.context.Ability?.ResolveTargets(this.context);
            if (this.context.Targets.Count == 0)
            {
                return false;
            }

            this.ApplyCurrentHop();
            return true;
        }

        private void ApplyCurrentHop()
        {
            this.lastTarget = this.context.Targets.Count > 0
                ? this.context.Targets[this.context.Targets.Count - 1]
                : null;
            this.applyEffects?.Invoke();
        }

        private void Finish()
        {
            this.active = false;
            var complete = this.onComplete;
            this.context = null;
            this.applyEffects = null;
            this.onComplete = null;
            this.lastTarget = null;
            complete?.Invoke();
        }
    }
}
