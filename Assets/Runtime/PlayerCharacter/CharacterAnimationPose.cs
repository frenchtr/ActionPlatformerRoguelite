using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Animator parameter names shared by <see cref="CharacterAnimator"/> and the editor graph builder.
    /// </summary>
    public static class CharacterAnimationParameters
    {
        public const string Speed = "Speed";
        public const string VerticalSpeed = "VerticalSpeed";
        public const string GroundedWeight = "GroundedWeight";
        public const string AirborneWeight = "AirborneWeight";
        public const string DashWeight = "DashWeight";
        public const string LocomotionWeight = "LocomotionWeight";
        public const string LocomotionPlayback = "LocomotionPlayback";
        public const string IsSwinging = "IsSwinging";
        public const string IsMoveSwinging = "IsMoveSwinging";
        public const string IsDashing = "IsDashing";
        public const string IsBackstepping = "IsBackstepping";
        public const string IsGrounded = "IsGrounded";
        public const string IsBlocking = "IsBlocking";
        public const string Dead = "Dead";
        public const string SwingPlayback = "SwingPlayback";

        public const string BaseLayer = "Base";
        public const string UpperBodyLayer = "Upper Body";
        public const string DeathLayer = "Death";
    }

    public struct CharacterAnimationInput
    {
        public float HorizontalSpeed;
        public float VerticalSpeed;
        public bool Grounded;
        public bool IsDashing;
        public bool IsBackstepping;
        public bool IsSwinging;
        public bool IsBlocking;
        public bool Dead;
        public float SpeedDeadzone;
        public float RunReferenceSpeed;
        public float DashClipLength;
        public float DashDuration;
    }

    public struct CharacterAnimationSample
    {
        public float Speed;
        public float VerticalSpeed;
        public float GroundedWeight;
        public float AirborneWeight;
        public float DashWeight;
        public float LocomotionWeight;
        public float LocomotionPlayback;
        public bool IsSwinging;
        public bool IsDashing;
        public bool IsBackstepping;
        public bool IsBlocking;
        public bool Dead;
    }

    /// <summary>
    /// Maps motor and module state onto animator parameters. Blend weights clamp to
    /// exactly 0 or 1 at the ends so a zero-weight child is not evaluated.
    /// </summary>
    public static class CharacterAnimationPose
    {
        public const float ActiveDuration = 0.08f;
        public const float RecoveryDuration = 0.27f;
        public const float SwingWindow = ActiveDuration + RecoveryDuration;
        public const float DashDuration = 0.12f;
        public const float BackstepDuration = 0.08f;
        public const float RunReferenceSpeed = 8f;
        public const float JumpSpeed = 12f;
        public const float JumpHold = 0.5f;
        public const float FallHold = -0.5f;
        public const float FallSpeed = -12f;

        /// <summary>Vertical speed at and below which the fall pose is fully selected.</summary>
        public const float FallPoseSpeed = 0f;

        /// <summary>Vertical speed at and above which the jump pose is fully selected.</summary>
        public const float JumpPoseSpeed = 6f;

        public const float PoseBlend = 0.06f;
        public const float DashEnterBlend = 0.04f;
        public const float DashExitBlend = 0.14f;
        public const float LandBlend = 0.1f;
        public const float SpeedDeadzone = 0.01f;
        public const float WeightSnap = 0.001f;
        public const float MoveSwingSpeed = 1.5f;
        public const float WalkSlowFallbackSpeed = 2f;
        public const float WalkFallbackSpeed = 4f;
        public const float MinimumAuthoredSpeed = 0.5f;
        public const float SpeedDampSeconds = 0.08f;
        public const float DashHoldFallback = 0.35f;

        /// <summary>How long a non-boss corpse holds the death pose before despawn.</summary>
        public const float DeathPoseHold = 0.9f;

        public static CharacterAnimationSample Map(CharacterAnimationInput input)
        {
            var speed = Mathf.Abs(input.HorizontalSpeed);
            if (speed <= input.SpeedDeadzone)
            {
                speed = 0f;
            }

            var groundedWeight = input.Grounded ? 1f : 0f;
            var dashWeight = input.IsDashing ? 1f : 0f;
            ComplementWeights(
                groundedWeight,
                dashWeight,
                out var airborneWeight,
                out var locomotionWeight,
                input.IsBackstepping);

            return new CharacterAnimationSample
            {
                Speed = speed,
                VerticalSpeed = input.VerticalSpeed,
                GroundedWeight = groundedWeight,
                AirborneWeight = airborneWeight,
                DashWeight = dashWeight,
                LocomotionWeight = locomotionWeight,
                LocomotionPlayback = LocomotionPlayback(
                    input.IsDashing || input.IsBackstepping,
                    input.Grounded,
                    speed,
                    input.RunReferenceSpeed),
                IsSwinging = input.IsSwinging,
                IsDashing = input.IsDashing,
                IsBackstepping = input.IsBackstepping,
                IsBlocking = input.IsBlocking,
                Dead = input.Dead,
            };
        }

        public static void ComplementWeights(
            float groundedWeight,
            float dashWeight,
            out float airborneWeight,
            out float locomotionWeight,
            bool backstepping = false)
        {
            groundedWeight = Mathf.Clamp01(groundedWeight);
            dashWeight = dashWeight > 0f ? 1f : 0f;
            airborneWeight = SnapComplement(groundedWeight);
            locomotionWeight = dashWeight > 0f || backstepping ? 0f : 1f;
        }

        public static float DampGroundedWeight(float current, float target, float deltaTime, float dampSeconds)
        {
            float next;
            if (dampSeconds <= 0f || deltaTime <= 0f)
            {
                next = target;
            }
            else
            {
                next = Mathf.MoveTowards(current, target, deltaTime / dampSeconds);
            }

            if (target <= 0f && next <= WeightSnap)
            {
                return 0f;
            }

            if (target >= 1f && next >= 1f - WeightSnap)
            {
                return 1f;
            }

            return Mathf.Clamp01(next);
        }

        public static float LocomotionPlayback(
            bool isDashing,
            bool grounded,
            float speed,
            float runReferenceSpeed)
        {
            if (isDashing || !grounded || speed <= runReferenceSpeed || runReferenceSpeed <= 0f)
            {
                return 1f;
            }

            return speed / runReferenceSpeed;
        }

        public static float DampSpeed(
            float current,
            float target,
            float deltaTime,
            float dampSeconds,
            float referenceSpeed)
        {
            if (dampSeconds <= 0f || deltaTime <= 0f)
            {
                return SnapToTarget(target, target);
            }

            var span = Mathf.Max(referenceSpeed, Mathf.Abs(target), Mathf.Abs(current));
            var next = Mathf.MoveTowards(current, target, span * deltaTime / dampSeconds);
            return SnapToTarget(next, target);
        }

        /// <summary>
        /// Keeps a grounded moving swing on the full-body clip until the swing ends.
        /// An airborne swing stays on the upper body.
        /// </summary>
        public static bool NextMoveSwing(bool swinging, bool latched, bool grounded, float rawSpeed)
        {
            if (!swinging)
            {
                return false;
            }

            if (latched)
            {
                return true;
            }

            return grounded && rawSpeed > MoveSwingSpeed;
        }

        /// <summary>
        /// Playback that reaches <paramref name="landNormalized"/> as the backstep hop ends.
        /// The Land frame is a forward plant, so the hop plays the step that leads into it.
        /// </summary>
        public static float BackstepPlayback(float clipLength, float landNormalized)
        {
            if (clipLength <= 0f || BackstepDuration <= 0f)
            {
                return 1f;
            }

            var span = Mathf.Clamp(landNormalized, 0.05f, 0.999f) * clipLength;
            return span / BackstepDuration;
        }

        /// <summary>
        /// Playback multiplier that puts <paramref name="strikeTime"/> at the end of <paramref name="window"/>.
        /// The player window is the active hit. An enemy window is that attack's telegraph, so the strike lands as the hit begins.
        /// </summary>
        public static float SwingStateSpeed(float strikeTime, float window = ActiveDuration)
        {
            if (strikeTime <= 0f || window <= 0f)
            {
                return 1f;
            }

            return strikeTime / window;
        }

        public static float UpperBodyWeight(bool isSwinging, bool isBlocking, bool dead, bool moveSwinging = false)
        {
            if (dead || moveSwinging || (!isSwinging && !isBlocking))
            {
                return 0f;
            }

            return 1f;
        }

        public static float DeathWeight(bool dead)
        {
            return dead ? 1f : 0f;
        }

        /// <summary>
        /// Yaw that aims a humanoid's +Z forward along the play axis.
        /// </summary>
        public static float VisualYaw(int facingSign)
        {
            return facingSign < 0 ? -90f : 90f;
        }

        private static float SnapToTarget(float value, float target)
        {
            if (Mathf.Abs(value - target) <= WeightSnap)
            {
                return target;
            }

            return value;
        }

        private static float SnapComplement(float weight)
        {
            if (weight <= 0f)
            {
                return 1f;
            }

            if (weight >= 1f)
            {
                return 0f;
            }

            return 1f - weight;
        }
    }

    /// <summary>
    /// Optional pose hints from a character that is not the player. Flags are only raised, never cleared.
    /// </summary>
    public interface ICharacterActionPose
    {
        void Contribute(ref bool isSwinging, ref bool isDashing, ref float swingWindow);
    }
}
