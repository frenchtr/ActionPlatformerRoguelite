using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.ClearCriteria
{
    /// <summary>
    /// Marks a room cleared as soon as it activates (shops, gaps, and similar non-combat beats).
    /// </summary>
    public sealed class AutoClearCriteria : IRoomClearCriteria
    {
        private bool wasDisposed;

        public bool IsMet { get; private set; }

        public event Action Met;

        public void Activate()
        {
            if (this.wasDisposed || this.IsMet)
            {
                return;
            }

            this.IsMet = true;
            this.Met?.Invoke();
        }

        public void Dispose()
        {
            if (this.wasDisposed)
            {
                return;
            }

            this.wasDisposed = true;
            this.Met = null;
        }
    }
}
