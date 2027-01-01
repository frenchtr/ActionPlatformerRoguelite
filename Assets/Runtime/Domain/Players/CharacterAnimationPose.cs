using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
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
        public const string DashPlayback = "DashPlayback";
        public const string IsSwinging = "IsSwinging";
        public const string IsDashing = "IsDashing";
        public const string IsBackstepping = "IsBackstepping";
        public const string IsGrounded = "IsGrounded";
        public const string IsBlocking = "IsBlocking";
        public const string Dead = "Dead";
        public const string IsTurning = "IsTurning";
        public const string TurnLeft = "TurnLeft";
        public const string SwingPlayback = "SwingPlayback";
        public const string SwingState = "Swing";
        public const string WeaponType = "WeaponType";
        public const string SelectState = "Select";

        public const int KnightWeapon = 0;
        public const int SwordsmanWeapon = 1;
        public const int HammerWeapon = 2;
        public const int TwoHandedWeapon = 3;
        public const int ArcherWeapon = 4;

        public const string BaseLayer = "Base";
        public const string UpperBodyLayer = "Upper Body";
        public const string DeathLayer = "Death";
        public const string BowArmsLayer = "Bow Arms";

        public static string WeaponStateName(int weaponType)
        {
            return "Weapon" + weaponType.ToString();
        }

        /// <summary>
        /// True when the animator is inside <paramref name="machine"/> or one of its weapon children.
        /// </summary>
        public static bool InMachine(AnimatorStateInfo info, string layer, string machine)
        {
            if (info.IsName(machine))
            {
                return true;
            }

            for (var type = KnightWeapon; type <= ArcherWeapon; type++)
            {
                var child = WeaponStateName(type);
                if (info.IsName(machine + "." + child))
                {
                    return true;
                }

                if (!string.IsNullOrEmpty(layer) && info.IsName(layer + "." + machine + "." + child))
                {
                    return true;
                }
            }

            return false;
        }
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
        public float DashPlayback;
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
        public const float TurnaroundSeconds = 1.5f;

        /// <summary>
        /// Normalized time of the hop crouch in Knight@DashBackward.
        /// The Land frame is a forward plant, so the short hop holds this frame.
        /// </summary>
        public const float BackstepHold = 0.10f;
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

        /// <summary>
        /// Instant enter so a blend does not eat the start of the dash root track.
        /// </summary>
        public const float DashRootEnterBlend = 0f;
        public const float DashExitBlend = 0.14f;
        public const float LandBlend = 0.1f;
        public const float SpeedDeadzone = 0.01f;
        public const float WeightSnap = 0.001f;

        /// <summary>
        /// Share of the pre-loose clip, and of the raise time, spent pulling an arrow.
        /// Skipped when an arrow is already loaded. The clip has no phase events before Shoot.
        /// </summary>
        public const float BowPullShare = 0.34f;

        /// <summary>
        /// Share of the pre-loose clip, and of the raise time, spent knocking the arrow.
        /// The rest of the raise draws to the loose pose.
        /// </summary>
        public const float BowKnockShare = 0.33f;
        public const float WalkSlowFallbackSpeed = 2f;
        public const float WalkFallbackSpeed = 4f;
        public const float MinimumAuthoredSpeed = 0.5f;
        public const float SpeedDampSeconds = 0.08f;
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
                DashPlayback = DashPlayback(input.IsDashing, input.DashClipLength, input.DashDuration),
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

        public static float DashPlayback(bool isDashing, float clipLength, float duration)
        {
            if (!isDashing || clipLength <= 0f || duration <= 0f)
            {
                return 1f;
            }

            return clipLength / duration;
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
        /// Playback from the start of the clip. <paramref name="window"/> is the time until impact.
        /// </summary>
        public static float SwingStateSpeed(float strikeTime, float window = ActiveDuration)
        {
            if (strikeTime <= 0f || window <= 0f)
            {
                return 1f;
            }

            return SwingPlayback(0f, strikeTime, strikeTime, window, 0f);
        }

        /// <summary>
        /// Mecanim speed that carries the clip to the strike with the impact, then plays the tail as authored.
        /// Before impact, <paramref name="clipTime"/> reaches <paramref name="strikeTime"/> in
        /// <paramref name="secondsUntilImpact"/>. Arriving early holds the strike pose.
        /// After impact, the remainder plays at authored speed. A short recovery must not skip it.
        /// </summary>
        public static float SwingPlayback(
            float clipTime,
            float strikeTime,
            float clipLength,
            float secondsUntilImpact,
            float followThrough)
        {
            if (strikeTime <= 0f)
            {
                return 1f;
            }

            var length = Mathf.Max(clipLength, strikeTime);
            var time = Mathf.Clamp(clipTime, 0f, length);
            if (secondsUntilImpact > 0f)
            {
                var untilStrike = strikeTime - time;
                if (untilStrike <= WeightSnap)
                {
                    return 0f;
                }

                return untilStrike / secondsUntilImpact;
            }

            if (followThrough <= 0f)
            {
                return 0f;
            }

            var untilEnd = length - time;
            if (untilEnd <= WeightSnap)
            {
                return 0f;
            }

            return 1f;
        }

        /// <summary>
        /// Pull, knock, and draw split the clip up to the loose pose. Loose runs from the shoot mark to the clip end.
        /// </summary>
        public static void BowMarks(
            float looseTime,
            float clipLength,
            out float pullEnd,
            out float knockEnd,
            out float looseStart,
            out float clipEnd)
        {
            var length = Mathf.Max(0f, clipLength);
            looseStart = Mathf.Clamp(looseTime, 0f, Mathf.Max(length, looseTime));
            pullEnd = looseStart * BowPullShare;
            knockEnd = looseStart * Mathf.Clamp01(BowPullShare + BowKnockShare);
            clipEnd = Mathf.Max(length, looseStart);
        }

        /// <summary>
        /// Speed that carries the clip from <paramref name="phaseStart"/> to <paramref name="phaseEnd"/>
        /// in <paramref name="secondsRemaining"/>. A shorter window speeds the phase up. Arriving early holds.
        /// A window that has already closed catches up instead of freezing short of the pose.
        /// </summary>
        public static float BowPhasePlayback(float clipTime, float phaseStart, float phaseEnd, float secondsRemaining)
        {
            var end = Mathf.Max(phaseEnd, phaseStart);
            var time = Mathf.Clamp(clipTime, 0f, end);
            var target = time < phaseStart ? phaseStart : end;
            var remaining = target - time;
            if (remaining <= WeightSnap)
            {
                return 0f;
            }

            var window = secondsRemaining > WeightSnap ? secondsRemaining : WeightSnap;
            return remaining / window;
        }

        public static float UpperBodyWeight(bool isSwinging, bool isBlocking, bool dead)
        {
            if (dead || (!isSwinging && !isBlocking))
            {
                return 0f;
            }

            return 1f;
        }

        /// <summary>
        /// The bow pose is solved onto the arms. The swing clip stays off so it cannot yaw the spine.
        /// </summary>
        public static void BowLayerWeights(
            bool bowPose,
            bool isSwinging,
            bool isBlocking,
            bool dead,
            out float upperBody,
            out float bowArms)
        {
            upperBody = UpperBodyWeight(isSwinging, isBlocking, dead);
            bowArms = 0f;
            if (!bowPose || isBlocking)
            {
                return;
            }

            upperBody = 0f;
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

        /// <summary>
        /// Yaw carried by a root-motion delta. Pitch and roll stay off the play plane.
        /// </summary>
        public static float YawDelta(Quaternion deltaRotation)
        {
            var flat = deltaRotation * Vector3.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
            {
                return 0f;
            }

            return Vector3.SignedAngle(Vector3.forward, flat, Vector3.up);
        }

        /// <summary>
        /// Play-plane rotation: yaw only, pitch and roll locked at zero.
        /// </summary>
        public static Quaternion PlayPlaneRotation(float yawDegrees)
        {
            return Quaternion.Euler(0f, yawDegrees, 0f);
        }

        /// <summary>
        /// Horizontal facing implied by the shoulder line. The chest bone's own axes are not the character's facing.
        /// </summary>
        public static Vector3 ShoulderFacing(Vector3 rightShoulder, Vector3 leftShoulder)
        {
            var across = rightShoulder - leftShoulder;
            across.y = 0f;
            if (across.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }

            return Vector3.Cross(across, Vector3.up);
        }

        /// <summary>
        /// World-up yaw that turns a posed body onto the horizontal aim. Zero when it already faces that way.
        /// </summary>
        public static float AimYawCorrection(Vector3 bodyForward, int facingSign)
        {
            bodyForward.y = 0f;
            if (bodyForward.sqrMagnitude < 0.0001f)
            {
                return 0f;
            }

            var aim = facingSign < 0 ? Vector3.left : Vector3.right;
            return Vector3.SignedAngle(bodyForward, aim, Vector3.up);
        }

        /// <summary>
        /// Stands the rigged bow up in the hand and points it down the shot.
        /// The stave is tall on local Y. The bow root is yawed, so the curve aims along local Z.
        /// </summary>
        public static Quaternion BowInHandRotation(int facingSign)
        {
            var target = facingSign < 0 ? Vector3.left : Vector3.right;
            return Quaternion.LookRotation(target, Vector3.up);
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
    /// Live swing clock. <see cref="SecondsUntilImpact"/> stretches the clip up to the strike.
    /// <see cref="FollowThrough"/> plays the rest of the clip after the hit.
    /// </summary>
    public struct SwingTiming
    {
        public float SecondsUntilImpact;
        public float FollowThrough;
        public bool Supplied;

        public static SwingTiming Approach(float seconds)
        {
            return new SwingTiming
            {
                SecondsUntilImpact = Mathf.Max(0f, seconds),
                Supplied = true,
            };
        }

        public static SwingTiming Follow(float seconds)
        {
            return new SwingTiming
            {
                FollowThrough = Mathf.Max(0f, seconds),
                Supplied = true,
            };
        }
    }

    /// <summary>
    /// Optional pose hints from a character that is not the player. Flags are only raised, never cleared.
    /// </summary>
    public interface ICharacterActionPose
    {
        void Contribute(ref bool isSwinging, ref bool isDashing, ref SwingTiming timing);
    }
}
