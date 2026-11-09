using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Tracks per-target cooldowns so continuous contact does not melt health in one frame.
    /// Keys by <see cref="IHasHealth"/> reference (no obsolete EntityId→int cast).
    /// </summary>
    public sealed class ContactDamageCooldown
    {
        private readonly Dictionary<IHasHealth, float> remainingByTarget = new();
        private readonly List<IHasHealth> scratchKeys = new();

        public bool CanHit(IHasHealth target)
        {
            if (target == null)
            {
                return false;
            }

            return !this.remainingByTarget.TryGetValue(target, out var remaining) || remaining <= 0f;
        }

        public void MarkHit(IHasHealth target, float cooldown)
        {
            if (target == null)
            {
                return;
            }

            this.remainingByTarget[target] = Mathf.Max(0.01f, cooldown);
        }

        public void Tick(float deltaTime)
        {
            if (this.remainingByTarget.Count == 0 || deltaTime <= 0f)
            {
                return;
            }

            this.scratchKeys.Clear();
            foreach (var pair in this.remainingByTarget)
            {
                this.scratchKeys.Add(pair.Key);
            }

            for (var i = 0; i < this.scratchKeys.Count; i++)
            {
                var key = this.scratchKeys[i];
                var next = this.remainingByTarget[key] - deltaTime;
                if (next <= 0f)
                {
                    this.remainingByTarget.Remove(key);
                }
                else
                {
                    this.remainingByTarget[key] = next;
                }
            }
        }
    }
}
