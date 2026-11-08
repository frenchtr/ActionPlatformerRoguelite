using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Clears when an event beat explicitly resolves. Reserved for Release 3; not used in APR-20.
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
