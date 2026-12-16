using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// Body, facing, target, and arena sample a shell reads for one attack tick.
    /// </summary>
    public struct AttackSpace
    {
        public Vector3 BodyPosition;

        public int FacingSign;

        public bool HasTarget;

        public Vector3 TargetPosition;

        public bool HasTargetFacing;

        public int TargetFacingSign;

        public bool HasArena;

        public float ArenaMinX;

        public float ArenaMaxX;

        public float ArenaEdgeMargin;
    }
}
