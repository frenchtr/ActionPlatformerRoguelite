using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Tracks per-target cooldowns so continuous contact does not melt health in one frame.
    /// </summary>
    public sealed class ContactDamageCooldown
    {
        private readonly Dictionary<EntityId, float> remainingByTarget = new();
        private readonly List<EntityId> scratchKeys = new();

        public bool CanHit(EntityId targetId)
        {
            return !this.remainingByTarget.TryGetValue(targetId, out var remaining) || remaining <= 0f;
        }

        public void MarkHit(EntityId targetId, float cooldown)
        {
            this.remainingByTarget[targetId] = Mathf.Max(0.01f, cooldown);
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
