using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat
{
    /// <summary>
    /// Extra damage when a combat hit connects from behind the victim's facing (APR-222).
    /// </summary>
    public static class BackstabDamage
    {
        public const float DefaultMultiplier = 1.5f;

        /// <summary>
        /// Hits closer than this to the victim's X stay frontal. Stacked bodies are not backstabs.
        /// </summary>
        public const float BehindEpsilon = 0.05f;

        public static bool IsBehind(float attackerX, float victimX, int victimFacingSign)
        {
            var sign = victimFacingSign < 0 ? -1 : 1;
            return (attackerX - victimX) * sign < -BehindEpsilon;
        }

        public static float Resolve(
            float amount,
            float attackerX,
            float victimX,
            int victimFacingSign,
            float multiplier = DefaultMultiplier)
        {
            if (amount <= 0f || !IsBehind(attackerX, victimX, victimFacingSign))
            {
                return amount;
            }

            var scale = multiplier > 0f ? multiplier : 0f;
            return amount * scale;
        }

        /// <summary>
        /// True when the attacker is on the opposite side of the victim's facing past
        /// <see cref="BehindEpsilon"/>. Non-Component sources or victims without a
        /// <see cref="CharacterMovementController"/> are treated as frontal.
        /// </summary>
        public static bool IsBehind(IDamageSource source, Component victim)
        {
            if (source is not Component attacker || victim == null)
            {
                return false;
            }

            var victimBody = Body(victim);
            if (victimBody.Movement == null)
            {
                return false;
            }

            var attackerBody = Body(attacker);
            return IsBehind(
                attackerBody.Transform.position.x,
                victimBody.Transform.position.x,
                victimBody.Movement.FacingSign);
        }

        public static bool HitsBehind(IDamageSource source, IHasHealth target)
        {
            return target is Component victim && IsBehind(source, victim);
        }

        /// <summary>
        /// Same facing test as <see cref="IsBehind(IDamageSource, Component)"/> for health targets.
        /// </summary>
        public static bool HitsBehind(IDamageSource source, IHasHealth target)
        {
            return target is Component victim && IsBehind(source, victim);
        }

        /// <summary>
        /// Uses each body's <see cref="CharacterMovementController"/> when one is present.
        /// A victim with no facing takes the unscaled amount.
        /// </summary>
        public static float Resolve(IDamageSource source, IHasHealth target, float amount)
        {
            if (amount <= 0f || !HitsBehind(source, target))
            {
                return amount;
            }

            var scale = DefaultMultiplier > 0f ? DefaultMultiplier : 0f;
            return amount * scale;
        }

        private readonly struct BodySample
        {
            public BodySample(Transform transform, CharacterMovementController movement)
            {
                this.Transform = transform;
                this.Movement = movement;
            }

            public Transform Transform { get; }

            public CharacterMovementController Movement { get; }
        }

        private static BodySample Body(Component component)
        {
            var movement = component.GetComponent<CharacterMovementController>()
                ?? component.GetComponentInParent<CharacterMovementController>(true);
            var transform = movement != null ? movement.transform : component.transform;
            return new BodySample(transform, movement);
        }
    }
}
