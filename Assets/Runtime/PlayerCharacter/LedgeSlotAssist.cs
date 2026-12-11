using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Decides when a jump should commit onto a nearby lip instead of dropping
    /// back into a capsule-width floor slot. The slot is too narrow to carry
    /// run speed, so a hop that clears a 2-high lip still falls back in.
    /// Drops taller than a standard jump-up stay put so arena walls are not a mantle.
    /// </summary>
    internal static class LedgeSlotAssist
    {
        public const float InputDeadzone = 0.15f;
        public const float MinDrop = 0.8f;
        public const float MaxDrop = 2.75f;
        /// <summary>
        /// Only commit when the feet are cresting the lip. A large value turned every
        /// mid-air hop beside a combat platform into a lateral SetPosition teleport.
        /// </summary>
        public const float MaxFeetAboveLedge = 0.85f;
        public const float FeetBelowTolerance = 0.05f;
        public const float MinFloorNormalY = 0.65f;
        public const float ProbePastRadiusNear = 0.2f;
        public const float ProbePastRadiusFar = 0.45f;
        public const float OntoLedgeSpeed = 1.5f;
        public const float CenterProbeDepth = 4f;

        public readonly struct Probe
        {
            public bool Hit { get; init; }

            public float SurfaceY { get; init; }

            public float NormalY { get; init; }
        }

        public static bool IsMountableLedge(float feetY, Probe center, Probe side)
        {
            if (!side.Hit || side.NormalY < MinFloorNormalY || !center.Hit)
            {
                return false;
            }

            var feetAbove = feetY - side.SurfaceY;
            if (feetAbove < -FeetBelowTolerance || feetAbove > MaxFeetAboveLedge)
            {
                return false;
            }

            var drop = side.SurfaceY - center.SurfaceY;
            return drop >= MinDrop && drop <= MaxDrop;
        }

        /// <summary>
        /// Steer input wins, then airborne speed. A neutral hop still leaves a slot
        /// whose both lips qualify, toward the way the body is facing.
        /// </summary>
        public static int ChooseDirection(
            float moveX,
            float velocityX,
            int facingSign,
            bool leftIsLedge,
            bool rightIsLedge)
        {
            if (Mathf.Abs(moveX) >= InputDeadzone)
            {
                return moveX > 0f ? 1 : -1;
            }

            if (Mathf.Abs(velocityX) >= InputDeadzone)
            {
                return velocityX > 0f ? 1 : -1;
            }

            if (leftIsLedge && rightIsLedge)
            {
                return facingSign < 0 ? -1 : 1;
            }

            return 0;
        }
    }
}
