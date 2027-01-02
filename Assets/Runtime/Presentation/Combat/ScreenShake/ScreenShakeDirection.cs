using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Axis the camera kicks along when a blow has a clear travel direction.
    /// A hit from the left kicks right, a hit from the right kicks left, and a hit
    /// from above kicks down. Slams stay on the random sample.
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
                WeaponModule => true,
                IParryableAttack attack => IsDirectionalMove(attack.MoveId),
                _ => false,
            };
        }

        /// <summary>
        /// Unit axis the blow travels, or zero when the hit stays on the random sample.
        /// Enemy slashes, charges, and beams use the strike facing so a connecting
        /// overlap still has a side. A leap always kicks down. Player swings and
        /// dashes use the gap from attacker to target.
        /// </summary>
        public static Vector3 ForHit(IDamageSource source, Component target)
        {
            if (TryVerbTravel(source, out var travel))
            {
                return travel;
            }

            // PROTOTYPE: Smite dump kicks down like a slam instead of along the swing.
            if (source is WeaponModule weapon && PrototypeSmiteRuntime.ShouldSlamShake(weapon.gameObject))
            {
                PrototypeSmiteRuntime.LastShakeAxis = "down";
                return Vector3.down;
            }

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

            if (TryVerbTravel(signal.AttackSource, out var travel))
            {
                return travel;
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
        /// Slash, charge, and beam travel with the attacker's facing. A leap travels down.
        /// Other sources return false so the caller can use positions.
        /// </summary>
        public static bool TryVerbTravel(object source, out Vector3 direction)
        {
            if (source is AICombatBehaviourBase verb)
            {
                var moveId = ((IParryableAttack)verb).MoveId;
                if (moveId == CombatMoveId.LeapSlam)
                {
                    direction = Vector3.down;
                    return true;
                }

                if (IsDirectionalMove(moveId))
                {
                    direction = verb.StrikeFacingSign >= 0 ? Vector3.right : Vector3.left;
                    return true;
                }
            }

            direction = Vector3.zero;
            return false;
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
