using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    /// <summary>
    /// Snapshot of player-facing aim selection at fire (and optionally while previewing).
    /// </summary>
    public struct AimData
    {
        public Vector3 Origin;
        public Vector3 Direction;
        public float Radius;
        public IHasHealth LockedTarget;
    }
}
