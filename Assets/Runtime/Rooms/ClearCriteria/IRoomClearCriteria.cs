using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.ClearCriteria
{
    /// <summary>
    /// Strategy for when a room's clear condition is satisfied.
    /// </summary>
    public interface IRoomClearCriteria : IDisposable
    {
        bool IsMet { get; }

        event Action Met;

        void Activate();
    }
}
