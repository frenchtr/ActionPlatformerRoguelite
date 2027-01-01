using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;
using UnityEngine.Animations;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Writes Mecanim parameters from the motor and modules. The motor keeps owning
    /// velocity. Root motion stays off except during a turn clip, and even then only
    /// the yaw is applied. When the turn ends, facing snaps back onto the play plane.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAnimator : MonoBehaviour
    {
        [SerializeField]
        private Animator animator;

        [SerializeField]
        private KinematicCharacterMotor motor;

        [SerializeField]
        private CharacterMovementController movement;

        [SerializeField]
        private DashModule dash;

        [SerializeField]
        private BackstepModule backstep;

        [SerializeField]
        private WeaponModule weapon;

        [SerializeField]
        private BlockModule block;

        [SerializeField]
        private PlayerDefeatSequence defeat;

        [SerializeField]
        private HealthBehaviour health;

        [SerializeField]
        private Transform visualRoot;

        [SerializeField]
        private Renderer capsuleRenderer;

        [SerializeField]
        private float speedDeadzone = CharacterAnimationPose.SpeedDeadzone;

        [SerializeField]
        private float runReferenceSpeed = CharacterAnimationPose.RunReferenceSpeed;

        [SerializeField]
        private float dashClipLength = CharacterAnimationPose.DashDuration;

        [SerializeField]
        private float dashDuration = CharacterAnimationPose.DashDuration;

        [SerializeField]
        private float groundedDampSeconds = 0.08f;

        [SerializeField]
        private float speedDampSeconds = CharacterAnimationPose.SpeedDampSeconds;

        [SerializeField]
        private float swingStrikeTime = CharacterAnimationPose.ActiveDuration;

        [SerializeField]
        private float swingWindowSeconds = CharacterAnimationPose.ActiveDuration;

        [SerializeField]
        private ScriptableAudioService footstepAudio;

        [SerializeField]
        private SoundCue footstepCue;

        private float groundedWeight = 1f;
        private ICharacterActionPose[] actionPoses = System.Array.Empty<ICharacterActionPose>();
        private bool actionPosesResolved;
        private float dampedSpeed;
        private bool approachLatched;
        private float bowLooseWindow;
        private AbilityState observedAbilityState = AbilityState.Idle;
        private float latchedApproachSeconds;
        private int upperLayer = -1;
        private int bowArmsLayer = -1;
        private int deathLayer = -1;
        private readonly List<AnimatorClipInfo> clipBuffer = new();

        public float GroundedWeight => this.groundedWeight;

        /// <summary>
        /// True while the turn clip's root yaw should rotate the visual.
        /// </summary>
        public bool ApplyingTurnRootMotion { get; private set; }

        private void Awake()
        {
            this.ResolveReferences();
            this.CacheLayers();
            this.EnsureFootsteps();
            this.EnsureTurnRootMotion();
            this.Apply(0f);
        }

        private void EnsureFootsteps()
        {
            if (this.animator == null)
            {
                return;
            }

            var events = this.animator.GetComponent<FootstepEvents>();
            if (events == null)
            {
                events = this.animator.gameObject.AddComponent<FootstepEvents>();
            }

            events.Bind(this.footstepAudio, this.footstepCue);
        }

        private void LateUpdate()
        {
            this.Apply(UnityEngine.Time.deltaTime);
        }

        public CharacterAnimationSample Apply(float deltaTime)
        {
            this.ResolveReferences();
            var grounded = this.motor != null && this.motor.GroundingStatus.IsStableOnGround;
            var velocity = this.motor != null ? this.motor.BaseVelocity : Vector3.zero;
            var targetGrounded = grounded ? 1f : 0f;
            this.groundedWeight = CharacterAnimationPose.DampGroundedWeight(
                this.groundedWeight,
                targetGrounded,
                deltaTime,
                this.groundedDampSeconds);
            var rawSpeed = Mathf.Abs(velocity.x);
            this.dampedSpeed = CharacterAnimationPose.DampSpeed(
                this.dampedSpeed,
                rawSpeed,
                deltaTime,
                this.speedDampSeconds,
                this.runReferenceSpeed);

            this.NoteCastEdge();

            var aiSwinging = false;
            var aiDashing = false;
            var aiTiming = default(SwingTiming);
            for (var i = 0; i < this.actionPoses.Length; i++)
            {
                this.actionPoses[i]?.Contribute(ref aiSwinging, ref aiDashing, ref aiTiming);
            }

            var playerDashing = this.dash != null && this.dash.IsDashing;
            var bowAiming = this.weapon != null && this.weapon.UsesBow && this.weapon.IsBowRaised;
            var swinging = this.IsWeaponSwinging() || aiSwinging;
            var timing = this.ResolveSwingTiming(swinging, aiSwinging, aiTiming);
            var input = new CharacterAnimationInput
            {
                HorizontalSpeed = this.dampedSpeed,
                VerticalSpeed = velocity.y,
                Grounded = this.groundedWeight >= 1f,
                IsDashing = playerDashing || aiDashing,
                IsBackstepping = this.backstep != null && this.backstep.IsBackstepping,
                IsSwinging = swinging,
                IsBlocking = !bowAiming && this.block != null && this.block.IsBlocking,
                Dead = (this.defeat != null && this.defeat.IsPlaying) || this.IsHealthDead(),
                SpeedDeadzone = this.speedDeadzone,
                RunReferenceSpeed = this.runReferenceSpeed,
                DashClipLength = this.dashClipLength,
                DashDuration = playerDashing ? this.dash.Duration : CharacterAnimationPose.DashDuration,
            };

            var sample = CharacterAnimationPose.Map(input);
            sample.GroundedWeight = this.groundedWeight;
            CharacterAnimationPose.ComplementWeights(
                sample.GroundedWeight,
                sample.DashWeight,
                out sample.AirborneWeight,
                out sample.LocomotionWeight,
                sample.IsBackstepping);

            this.Write(sample, grounded, timing);
            this.ApplyVisualYaw();
            this.PoseBowArms(timing);
            return sample;
        }

        private SwingTiming ResolveSwingTiming(bool swinging, bool aiSwinging, SwingTiming aiTiming)
        {
            if (this.weapon != null && this.weapon.UsesBow)
            {
                if (this.weapon.IsDrawing)
                {
                    return new SwingTiming
                    {
                        SecondsUntilImpact = Mathf.Max(0f, this.weapon.MaxDrawSeconds - this.weapon.DrawPoseElapsed),
                        Supplied = true,
                    };
                }

                if (this.WeaponCasting() && this.weapon.TryCopySwingTiming(out _, out var looseRemaining))
                {
                    return new SwingTiming
                    {
                        FollowThrough = looseRemaining,
                        Supplied = true,
                    };
                }

                return default;
            }

            if (aiSwinging && aiTiming.Supplied)
            {
                return aiTiming;
            }

            if (this.WeaponCasting() && this.weapon.TryCopySwingTiming(out var untilImpact, out var followThrough))
            {
                return new SwingTiming
                {
                    SecondsUntilImpact = untilImpact,
                    FollowThrough = followThrough,
                    Supplied = true,
                };
            }

            if (!swinging)
            {
                return default;
            }

            return SwingTiming.Approach(this.swingWindowSeconds);
        }

        private void Write(CharacterAnimationSample sample, bool grounded, SwingTiming timing)
        {
            if (this.animator == null || this.animator.runtimeAnimatorController == null)
            {
                return;
            }

            this.animator.SetFloat(CharacterAnimationParameters.Speed, sample.Speed);
            this.animator.SetFloat(CharacterAnimationParameters.VerticalSpeed, sample.VerticalSpeed);
            this.animator.SetFloat(CharacterAnimationParameters.GroundedWeight, sample.GroundedWeight);
            this.animator.SetFloat(CharacterAnimationParameters.AirborneWeight, sample.AirborneWeight);
            this.animator.SetFloat(CharacterAnimationParameters.DashWeight, sample.DashWeight);
            this.animator.SetFloat(CharacterAnimationParameters.LocomotionWeight, sample.LocomotionWeight);
            this.animator.SetFloat(CharacterAnimationParameters.LocomotionPlayback, sample.LocomotionPlayback);
            this.animator.SetFloat(CharacterAnimationParameters.DashPlayback, sample.DashPlayback);
            this.animator.SetBool(CharacterAnimationParameters.IsSwinging, sample.IsSwinging);
            this.animator.SetBool(CharacterAnimationParameters.IsDashing, sample.IsDashing);
            this.animator.SetBool(CharacterAnimationParameters.IsBackstepping, sample.IsBackstepping);
            this.animator.SetBool(CharacterAnimationParameters.IsGrounded, grounded);
            this.animator.SetBool(CharacterAnimationParameters.IsBlocking, sample.IsBlocking);
            this.animator.SetBool(CharacterAnimationParameters.Dead, sample.Dead);
            if (this.ClipOwnsTurn())
            {
                var turning = this.movement != null && this.movement.IsTurning && !sample.Dead;
                this.animator.SetBool(CharacterAnimationParameters.IsTurning, turning);
                this.animator.SetBool(
                    CharacterAnimationParameters.TurnLeft,
                    turning && this.movement.TurnLeft);
                this.SetTurnRootMotion(turning);
            }
            else
            {
                this.SetTurnRootMotion(false);
            }
            var weaponSet = this.ActiveWeaponSet();
            this.animator.SetInteger(
                CharacterAnimationParameters.WeaponType,
                weaponSet != null ? weaponSet.WeaponType : CharacterAnimationParameters.KnightWeapon);
            this.animator.SetFloat(
                CharacterAnimationParameters.SwingPlayback,
                this.SwingPlayback(sample.IsSwinging, this.StrikeSeconds(weaponSet), timing));

            var bowPose = this.weapon != null && this.weapon.UsesBow;
            CharacterAnimationPose.BowLayerWeights(
                bowPose,
                sample.IsSwinging,
                sample.IsBlocking,
                sample.Dead,
                out var upperWeight,
                out var bowArmsWeight);
            if (this.upperLayer >= 0)
            {
                this.animator.SetLayerWeight(this.upperLayer, upperWeight);
            }

            if (this.bowArmsLayer >= 0)
            {
                this.animator.SetLayerWeight(this.bowArmsLayer, bowArmsWeight);
            }

            if (this.deathLayer >= 0)
            {
                this.animator.SetLayerWeight(
                    this.deathLayer,
                    CharacterAnimationPose.DeathWeight(sample.Dead));
            }
        }

        private float SwingPlayback(bool swinging, float strike, SwingTiming timing)
        {
            if (!swinging)
            {
                this.approachLatched = false;
                return 1f;
            }

            if (this.weapon != null && this.weapon.UsesBow)
            {
                return 1f;
            }

            if (!this.approachLatched)
            {
                this.latchedApproachSeconds = timing.SecondsUntilImpact;
                this.approachLatched = true;
            }

            if (this.TryReadSwing(out var clipTime, out var clipLength))
            {
                if (clipLength > 0f)
                {
                    strike = Mathf.Min(strike, clipLength);
                }

                return CharacterAnimationPose.SwingPlayback(
                    clipTime,
                    strike,
                    clipLength,
                    timing.SecondsUntilImpact,
                    timing.FollowThrough);
            }

            if (timing.SecondsUntilImpact > 0f)
            {
                var window = Mathf.Max(this.latchedApproachSeconds, timing.SecondsUntilImpact);
                return CharacterAnimationPose.SwingPlayback(0f, strike, strike, window, 0f);
            }

            return CharacterAnimationPose.SwingPlayback(strike, strike, strike, 0f, timing.FollowThrough);
        }

        private bool TryReadSwing(out float clipTime, out float clipLength)
        {
            clipTime = 0f;
            clipLength = 0f;
            if (this.animator == null || !this.animator.isActiveAndEnabled || !this.animator.isInitialized)
            {
                return false;
            }

            var layer = this.upperLayer;
            if (layer < 0 || layer >= this.animator.layerCount)
            {
                return false;
            }

            var stateName = CharacterAnimationParameters.SwingState;
            var layerName = CharacterAnimationParameters.UpperBodyLayer;
            var inTransition = this.animator.IsInTransition(layer);
            var info = inTransition
                ? this.animator.GetNextAnimatorStateInfo(layer)
                : this.animator.GetCurrentAnimatorStateInfo(layer);
            if (!CharacterAnimationParameters.InMachine(info, layerName, stateName))
            {
                if (!inTransition)
                {
                    return false;
                }

                info = this.animator.GetCurrentAnimatorStateInfo(layer);
                if (!CharacterAnimationParameters.InMachine(info, layerName, stateName))
                {
                    return false;
                }

                inTransition = false;
            }

            this.clipBuffer.Clear();
            if (inTransition)
            {
                this.animator.GetNextAnimatorClipInfo(layer, this.clipBuffer);
            }
            else
            {
                this.animator.GetCurrentAnimatorClipInfo(layer, this.clipBuffer);
            }

            if (this.clipBuffer.Count == 0 || this.clipBuffer[0].clip == null)
            {
                return false;
            }

            clipLength = this.clipBuffer[0].clip.length;
            if (clipLength <= 0f)
            {
                return false;
            }

            var normalized = info.normalizedTime;
            if (float.IsNaN(normalized) || normalized < 0f)
            {
                normalized = 0f;
            }

            clipTime = normalized >= 1f ? clipLength : normalized * clipLength;
            return true;
        }

        private void NoteCastEdge()
        {
            var state = this.weapon != null && this.weapon.ActiveAbility != null
                ? this.weapon.ActiveAbility.State
                : AbilityState.Idle;
            var began = this.observedAbilityState == AbilityState.Idle && state != AbilityState.Idle;
            this.observedAbilityState = state;
            if (!began)
            {
                return;
            }

            this.approachLatched = false;
            if (this.weapon != null && this.weapon.UsesBow)
            {
                return;
            }

            this.RestartSwingClip();
        }

        private void RestartSwingClip()
        {
            if (this.animator == null || !this.animator.isActiveAndEnabled || !this.animator.isInitialized)
            {
                return;
            }

            if (this.upperLayer >= 0)
            {
                this.ReplayIfCurrent(this.upperLayer, CharacterAnimationParameters.SwingState);
            }
        }

        private void ReplayIfCurrent(int layer, string stateName)
        {
            if (layer < 0 || layer >= this.animator.layerCount)
            {
                return;
            }

            var layerName = layer == this.upperLayer
                ? CharacterAnimationParameters.UpperBodyLayer
                : CharacterAnimationParameters.BaseLayer;
            var current = this.animator.GetCurrentAnimatorStateInfo(layer);
            var next = this.animator.IsInTransition(layer)
                ? this.animator.GetNextAnimatorStateInfo(layer)
                : default;
            var info = CharacterAnimationParameters.InMachine(next, layerName, stateName) ? next : current;
            if (CharacterAnimationParameters.InMachine(info, layerName, stateName))
            {
                this.animator.Play(info.fullPathHash, layer, 0f);
            }
        }

        private WeaponAnimationSet ActiveWeaponSet()
        {
            return this.weapon != null
                ? this.weapon.GetComponentInChildren<WeaponAnimationSet>(true)
                : null;
        }

        private float StrikeSeconds(WeaponAnimationSet set)
        {
            if (set != null && set.SwingStrikeTime > 0f)
            {
                return set.SwingStrikeTime;
            }

            if (this.weapon != null && this.weapon.UsesBow)
            {
                return ShootTime(this.weapon.RangedAttackClip, this.swingStrikeTime);
            }

            return this.swingStrikeTime;
        }

        private bool WeaponCasting()
        {
            var ability = this.weapon != null ? this.weapon.ActiveAbility : null;
            return ability != null && ability.State != AbilityState.Idle;
        }

        private static float ShootTime(AnimationClip clip, float fallback)
        {
            if (clip == null)
            {
                return fallback;
            }

            var events = clip.events;
            for (var i = 0; i < events.Length; i++)
            {
                if (events[i].functionName == "Shoot")
                {
                    return events[i].time;
                }
            }

            return Mathf.Min(fallback, clip.length);
        }

        private bool IsWeaponSwinging()
        {
            if (this.weapon != null && this.weapon.UsesBow)
            {
                return this.weapon.IsBowRaised || this.weapon.IsDrawing || this.WeaponCasting();
            }

            return this.WeaponCasting();
        }

        private void ApplyVisualYaw()
        {
            if (this.visualRoot == null || this.movement == null)
            {
                return;
            }

            var scale = this.visualRoot.localScale;
            var magnitude = Mathf.Abs(scale.x);
            scale.x = magnitude < 0.0001f ? 1f : magnitude;
            this.visualRoot.localScale = scale;
            if (this.ApplyingTurnRootMotion)
            {
                this.visualRoot.localRotation = CharacterAnimationPose.PlayPlaneRotation(
                    this.visualRoot.localEulerAngles.y);
            }
            else
            {
                this.visualRoot.localRotation = CharacterAnimationPose.PlayPlaneRotation(
                    this.movement.VisualYawDegrees(this.ClipOwnsTurn()));
            }

            this.LockPlayPlaneFacing();
            this.StraightenBowAim();
        }

        /// <summary>
        /// Adds the turn clip's root yaw to the visual. Position stays with the motor.
        /// </summary>
        public void ApplyTurnRootYaw(Quaternion deltaRotation)
        {
            if (!this.ApplyingTurnRootMotion || this.visualRoot == null)
            {
                return;
            }

            var yaw = this.visualRoot.localEulerAngles.y + CharacterAnimationPose.YawDelta(deltaRotation);
            this.visualRoot.localRotation = CharacterAnimationPose.PlayPlaneRotation(yaw);
        }

        private void SetTurnRootMotion(bool enabled)
        {
            this.EnsureTurnRootMotion();
            this.ApplyingTurnRootMotion = enabled && this.animator != null;
            if (this.animator != null)
            {
                this.animator.applyRootMotion = this.ApplyingTurnRootMotion;
            }
        }

        private void EnsureTurnRootMotion()
        {
            if (this.animator == null)
            {
                return;
            }

            var driver = this.animator.GetComponent<TurnRootMotionDriver>();
            if (driver == null)
            {
                driver = this.animator.gameObject.AddComponent<TurnRootMotionDriver>();
            }

            driver.Bind(this);
        }

        /// <summary>
        /// Keeps the motor root on the play plane. Visual yaw is locked separately.
        /// </summary>
        private void LockPlayPlaneFacing()
        {
            var root = this.motor != null ? this.motor.transform : this.transform;
            if (Quaternion.Angle(root.rotation, Quaternion.identity) > 0.01f)
            {
                root.rotation = Quaternion.identity;
            }
        }

        private bool ClipOwnsTurn()
        {
            if (this.animator == null || this.animator.runtimeAnimatorController == null)
            {
                return false;
            }

            var parameters = this.animator.parameters;
            for (var i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == CharacterAnimationParameters.IsTurning)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The run cycle yaws the hips while the bow is up, which turns the whole body off the shot.
        /// </summary>
        private void StraightenBowAim()
        {
            if (this.animator == null
                || !this.animator.isHuman
                || this.movement == null
                || this.weapon == null
                || !this.weapon.UsesBow)
            {
                return;
            }

            var aiming = this.weapon.IsBowRaised || this.weapon.IsDrawing || this.WeaponCasting();
            if (!aiming)
            {
                return;
            }

            this.StraightenBone(
                this.animator.GetBoneTransform(HumanBodyBones.Hips),
                this.animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
                this.animator.GetBoneTransform(HumanBodyBones.RightUpperLeg));
        }

        private void StraightenBone(Transform bone, Transform left, Transform right)
        {
            if (bone == null || left == null || right == null)
            {
                return;
            }

            var facing = CharacterAnimationPose.ShoulderFacing(right.position, left.position);
            var correction = CharacterAnimationPose.AimYawCorrection(facing, this.movement.FacingSign);
            // A release pose crosses the arms, and that shoulder line reads as the opposite aim.
            // Turning the chest all the way around is the snap to the other facing.
            if (Mathf.Abs(correction) <= CharacterAnimationPose.WeightSnap
                || Mathf.Abs(correction) > 90f)
            {
                return;
            }

            bone.Rotate(Vector3.up, correction, Space.World);
        }

        /// <summary>
        /// Locomotion keeps the body. The hands reach along the shot, and the string hand pulls back.
        /// </summary>
        private void PoseBowArms(SwingTiming timing)
        {
            if (this.animator == null
                || !this.animator.isHuman
                || this.movement == null
                || this.weapon == null
                || !this.weapon.UsesBow)
            {
                return;
            }

            var aiming = this.weapon.IsBowRaised || this.weapon.IsDrawing || this.WeaponCasting();
            if (!aiming)
            {
                this.bowLooseWindow = 0f;
                return;
            }

            var loose = this.WeaponCasting();
            if (loose)
            {
                if (this.bowLooseWindow <= 0f)
                {
                    this.bowLooseWindow = timing.FollowThrough > CharacterAnimationPose.WeightSnap
                        ? timing.FollowThrough
                        : BowAimPose.LooseSeconds;
                }
            }
            else
            {
                this.bowLooseWindow = 0f;
            }

            var raiseWindow = Mathf.Max(this.weapon.MaxDrawSeconds, CharacterAnimationPose.WeightSnap)
                * CharacterAnimationPose.BowPullShare;
            BowAimPose.Weights(
                this.weapon.RaisePoseElapsed,
                raiseWindow,
                this.weapon.DrawPoseElapsed,
                Mathf.Max(this.weapon.MaxDrawSeconds, CharacterAnimationPose.WeightSnap),
                loose ? timing.FollowThrough : 0f,
                this.bowLooseWindow,
                this.weapon.IsDrawing,
                loose,
                this.weapon.ArrowLoaded || this.weapon.BowPoseSkipsPull,
                out var pose,
                out var pull);
            if (pose <= CharacterAnimationPose.WeightSnap)
            {
                return;
            }

            var bowShoulder = this.animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var bowElbow = this.animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var bowHand = this.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var drawShoulder = this.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var drawElbow = this.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var drawHand = this.animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (bowShoulder == null
                || bowElbow == null
                || bowHand == null
                || drawShoulder == null
                || drawElbow == null
                || drawHand == null)
            {
                return;
            }

            var reach = Vector3.Distance(bowShoulder.position, bowElbow.position)
                + Vector3.Distance(bowElbow.position, bowHand.position);
            var forward = this.movement.FacingSign < 0 ? Vector3.left : Vector3.right;
            BowAimPose.Targets(
                bowShoulder.position,
                drawShoulder.position,
                reach,
                this.movement.FacingSign,
                pull,
                out var bowTarget,
                out var drawTarget);
            var fromBow = bowHand.position;
            var fromDraw = drawHand.position;
            TwoBoneIk.Solve(
                bowShoulder,
                bowElbow,
                bowHand,
                Vector3.Lerp(fromBow, bowTarget, pose),
                bowTarget - Vector3.up);
            TwoBoneIk.Solve(
                drawShoulder,
                drawElbow,
                drawHand,
                Vector3.Lerp(fromDraw, drawTarget, pose),
                drawShoulder.position + Vector3.up);
            this.AlignBowHand(bowHand);
            drawHand.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        private void AlignBowHand(Transform hand)
        {
            var desired = CharacterAnimationPose.BowInHandRotation(this.movement.FacingSign);
            var slots = this.GetComponentsInChildren<HeldPropSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.Hand != HandSide.Left)
                {
                    continue;
                }

                var grip = slot.FindGrip(GripClass.Bow);
                var constraint = slot.GetComponent<ParentConstraint>();
                if (grip == null || constraint == null || constraint.sourceCount == 0)
                {
                    continue;
                }

                if (grip.transform.childCount > 0)
                {
                    grip.transform.GetChild(0).localRotation = Quaternion.identity;
                }

                var offset = Quaternion.Euler(constraint.GetRotationOffset(0));
                hand.rotation = desired
                    * Quaternion.Inverse(grip.transform.localRotation)
                    * Quaternion.Inverse(offset);
                return;
            }

            var forward = this.movement.FacingSign < 0 ? Vector3.left : Vector3.right;
            hand.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        private void CacheLayers()
        {
            this.upperLayer = -1;
            this.bowArmsLayer = -1;
            this.deathLayer = -1;
            if (this.animator == null)
            {
                return;
            }

            this.upperLayer = this.animator.GetLayerIndex(CharacterAnimationParameters.UpperBodyLayer);
            this.bowArmsLayer = this.animator.GetLayerIndex(CharacterAnimationParameters.BowArmsLayer);
            this.deathLayer = this.animator.GetLayerIndex(CharacterAnimationParameters.DeathLayer);
        }

        private bool IsHealthDead()
        {
            return this.health != null && this.health.Health != null && this.health.Health.IsDead;
        }

        private void ResolveReferences()
        {
            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            if (this.movement == null)
            {
                this.movement = this.GetComponent<CharacterMovementController>();
            }

            if (this.dash == null)
            {
                this.dash = this.GetComponent<DashModule>();
            }

            if (this.backstep == null)
            {
                this.backstep = this.GetComponent<BackstepModule>();
            }

            if (this.weapon == null)
            {
                this.weapon = this.GetComponent<WeaponModule>();
            }

            if (this.block == null)
            {
                this.block = this.GetComponent<BlockModule>();
            }

            if (this.defeat == null)
            {
                this.defeat = this.GetComponent<PlayerDefeatSequence>();
            }

            if (this.health == null)
            {
                this.health = this.GetComponent<HealthBehaviour>();
            }

            if (!this.actionPosesResolved)
            {
                this.actionPoses = this.GetComponents<ICharacterActionPose>();
                if (this.actionPoses == null)
                {
                    this.actionPoses = System.Array.Empty<ICharacterActionPose>();
                }

                this.actionPosesResolved = true;
            }

            if (this.animator == null)
            {
                this.animator = this.GetComponent<Animator>();
            }

            if (this.animator == null)
            {
                this.animator = this.GetComponentInChildren<Animator>();
            }
        }
    }
}
