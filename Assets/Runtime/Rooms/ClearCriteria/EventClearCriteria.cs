using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.ClearCriteria
{
    /// <summary>
    /// Clears when an event beat explicitly resolves.
    /// </summary>
    public sealed class EventClearCriteria : IRoomClearCriteria
    {
        private bool wasDisposed;

        public bool IsMet { get; private set; }

        public event Action Met;

        public void Activate()
        {
        }

        public void Resolve()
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
