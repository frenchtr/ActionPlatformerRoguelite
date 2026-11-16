using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [CreateAssetMenu(
        fileName = "Gameplay Input Gate",
        menuName = "Action Platformer/Player/Gameplay Input Gate")]
    public sealed class GameplayInputGate : ScriptableObject, IGameplayInputGate
    {
        private readonly HashSet<string> reasons = new(StringComparer.Ordinal);

        public bool IsLocked => this.reasons.Count > 0;

        public event Action<bool> LockChanged;

        public void PushLock(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("Lock reason is required.", nameof(reason));
            }

            var wasLocked = this.IsLocked;
            this.reasons.Add(reason);
            if (!wasLocked && this.IsLocked)
            {
                this.LockChanged?.Invoke(true);
            }
        }

        public void PopLock(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("Lock reason is required.", nameof(reason));
            }

            var wasLocked = this.IsLocked;
            this.reasons.Remove(reason);
            if (wasLocked && !this.IsLocked)
            {
                this.LockChanged?.Invoke(false);
            }
        }

        public void Clear()
        {
            if (this.reasons.Count == 0)
            {
                return;
            }

            this.reasons.Clear();
            this.LockChanged?.Invoke(false);
        }
    }
}
