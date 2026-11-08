using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Clears when every registered stub target reports dead.
    /// Used for Horde (last wave), Elite (elites + wave), and Boss.
    /// </summary>
    public sealed class KillTargetsClearCriteria : IRoomClearCriteria
    {
        private readonly HashSet<object> livingTargets = new();
        private bool wasActivated;
        private bool wasDisposed;

        public bool IsMet { get; private set; }

        public event Action Met;

        public void Register(object target)
        {
            if (this.wasDisposed || target == null || this.IsMet)
            {
                return;
            }

            this.livingTargets.Add(target);
        }

        public void ReportDead(object target)
        {
            if (this.wasDisposed || target == null || this.IsMet)
            {
                return;
            }

            if (!this.livingTargets.Remove(target))
            {
                return;
            }

            this.TryComplete();
        }

        public void Activate()
        {
            if (this.wasDisposed || this.wasActivated)
            {
                return;
            }

            this.wasActivated = true;
            this.TryComplete();
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.livingTargets.Clear();
            this.Met = null;
        }

        private void TryComplete()
        {
            if (!this.wasActivated || this.IsMet || this.livingTargets.Count > 0)
            {
                return;
            }

            this.IsMet = true;
            this.Met?.Invoke();
        }
    }
}
