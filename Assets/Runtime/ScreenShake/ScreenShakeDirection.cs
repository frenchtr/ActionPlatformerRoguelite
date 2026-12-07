using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
{
    /// <summary>
    /// Axis the camera kicks along when a blow has a clear travel direction.
    /// A hit from the left kicks right, a hit from the right kicks left, and a hit
    /// from above kicks down. Slams and body contact stay on the random sample.
    /// </summary>
    public static class ScreenShakeDirection
    {
        /// <summary>
        /// Planar separation below this keeps the random sample. Overlapping
        /// bodies do not invent a side.
        /// </summary>
        public const float MinimumSeparation = 0.05f;

        public static bool IsDirectionalMove(CombatMoveId moveId)
        {
            return moveId == CombatMoveId.MeleeSlash
                || moveId == CombatMoveId.ChargeAttack
                || moveId == CombatMoveId.BeamAttack
                || moveId == CombatMoveId.LeapSlam;
        }

        public static bool IsDirectional(IDamageSource source)
        {
            return source switch
            {
                DashContactDamageModule => true,
                AttackModule => true,
                IParryableAttack attack => IsDirectionalMove(attack.MoveId),
                _ => false,
            };
        }

        /// <summary>
        /// Unit axis from <paramref name="source"/> toward <paramref name="target"/>,
        /// or zero when the source is not a directional attack or the bodies overlap.
        /// </summary>
        public static Vector3 ForHit(IDamageSource source, Component target)
        {
            if (!IsDirectional(source) || source is not Component sourceComponent || target == null)
            {
                return Vector3.zero;
            }

            return TryTravelDirection(
                sourceComponent.transform.position,
                target.transform.position,
                out var direction)
                ? direction
                : Vector3.zero;
        }

        /// <summary>
        /// Unit axis from the deflected attack toward the parrier, or zero when the
        /// move is not directional or the bodies overlap.
        /// </summary>
        public static Vector3 ForDeflect(AttackDeflectedSignal signal)
        {
            if (signal.AttackSource == null || signal.Parrier == null)
            {
                return Vector3.zero;
            }

            var moveId = signal.MoveId;
            if (moveId == CombatMoveId.None && signal.AttackSource is IParryableAttack attack)
            {
                moveId = attack.MoveId;
            }

            if (!IsDirectionalMove(moveId))
            {
                return Vector3.zero;
            }

            return TryTravelDirection(
                signal.AttackSource.transform.position,
                signal.Parrier.transform.position,
                out var direction)
                ? direction
                : Vector3.zero;
        }

        /// <summary>
        /// Dominant planar axis of <paramref name="to"/> − <paramref name="from"/>.
        /// Z is ignored. A tie between X and Y follows X.
        /// </summary>
        public static bool TryTravelDirection(Vector3 from, Vector3 to, out Vector3 direction)
        {
            var delta = to - from;
            delta.z = 0f;
            if (delta.sqrMagnitude < MinimumSeparation * MinimumSeparation)
            {
                direction = Vector3.zero;
                return false;
            }

            if (Mathf.Abs(delta.y) > Mathf.Abs(delta.x))
            {
                direction = delta.y < 0f ? Vector3.down : Vector3.up;
                return true;
            }

            direction = delta.x < 0f ? Vector3.left : Vector3.right;
            return true;
        }
    }
}
