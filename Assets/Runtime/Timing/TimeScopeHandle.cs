using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Clears a single time scope on dispose. Safe to dispose more than once.
    /// </summary>
    public sealed class TimeScopeHandle : IDisposable
    {
        private ITimeService owner;
        private readonly string id;
        private bool disposed;

        internal TimeScopeHandle(ITimeService owner, string id)
        {
            this.owner = owner ?? throw new ArgumentNullException(nameof(owner));
            this.id = id ?? throw new ArgumentNullException(nameof(id));
        }

        public string Id => this.id;

        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;
            this.owner?.ClearScope(this.id);
            this.owner = null;
        }
    }
}
