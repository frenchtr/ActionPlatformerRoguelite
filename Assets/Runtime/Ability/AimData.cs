using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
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
