using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;
using UnityEngine.Animations;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Writes Mecanim parameters from the motor and modules. The motor keeps owning
    /// velocity. Root motion stays off so the dash pose cannot pitch the skeleton.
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
        private int bowPoseVersion;
        private AnimationClip appliedBowClip;
        private RuntimeAnimatorController controllerBeforeBow;
        private AnimatorOverrideController bowOverride;
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> clipOverrides = new();
        private AbilityState observedAbilityState = AbilityState.Idle;
        private float latchedApproachSeconds;
        private int upperLayer = -1;
        private int bowArmsLayer = -1;
        private int deathLayer = -1;
        private readonly List<AnimatorClipInfo> clipBuffer = new();

        public float GroundedWeight => this.groundedWeight;

        private void Awake()
        {
            this.ResolveReferences();
            this.CacheLayers();
            this.EnsureFootsteps();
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

        private void OnEnable()
        {
            UnityEngine.Application.onBeforeRender -= this.SeatBowInHand;
            UnityEngine.Application.onBeforeRender += this.SeatBowInHand;
        }

        private void OnDisable()
        {
            UnityEngine.Application.onBeforeRender -= this.SeatBowInHand;
        }

        private void LateUpdate()
        {
            this.Apply(Time.deltaTime);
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
            this.ApplyBowPhaseClip();
            this.NoteBowPoseEdge();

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
            this.SeatBowInHand();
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
            var weaponSet = this.ActiveWeaponSet();
            this.animator.SetInteger(
                CharacterAnimationParameters.WeaponType,
                weaponSet != null ? weaponSet.WeaponType : CharacterAnimationParameters.KnightWeapon);
            this.animator.SetFloat(
                CharacterAnimationParameters.SwingPlayback,
                this.SwingPlayback(sample.IsSwinging, this.StrikeSeconds(weaponSet), timing));

            var usesBowLayer = this.bowArmsLayer >= 0 && this.weapon != null && this.weapon.UsesBow;
            CharacterAnimationPose.BowLayerWeights(
                usesBowLayer,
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
                if (this.appliedBowClip != null)
                {
                    return this.BowClipSpeed(timing);
                }

                if (!this.TryReadSwing(out var bowTime, out var bowLength))
                {
                    bowTime = 0f;
                    bowLength = strike;
                }

                return this.BowPlayback(bowTime, strike, bowLength, timing);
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

        private float BowPlayback(float clipTime, float looseTime, float clipLength, SwingTiming timing)
        {
            CharacterAnimationPose.BowMarks(
                looseTime,
                clipLength,
                out var pullEnd,
                out var knockEnd,
                out var looseStart,
                out var clipEnd);
            if (this.weapon != null && this.weapon.IsDrawing)
            {
                var window = Mathf.Max(this.weapon.MaxDrawSeconds, CharacterAnimationPose.WeightSnap);
                var elapsed = Mathf.Clamp(this.weapon.DrawPoseElapsed, 0f, window);
                var knockShare = CharacterAnimationPose.BowKnockShare
                    / Mathf.Max(CharacterAnimationPose.WeightSnap, 1f - CharacterAnimationPose.BowPullShare);
                var knockWindow = window * Mathf.Clamp01(knockShare);
                if (elapsed < knockWindow)
                {
                    return CharacterAnimationPose.BowPhasePlayback(clipTime, pullEnd, knockEnd, knockWindow - elapsed);
                }

                if (elapsed < window)
                {
                    return CharacterAnimationPose.BowPhasePlayback(clipTime, knockEnd, looseStart, window - elapsed);
                }

                return CharacterAnimationPose.BowPhasePlayback(clipTime, looseStart, looseStart, 0f);
            }

            if (this.weapon != null && this.weapon.IsBowRaised && timing.FollowThrough <= 0f)
            {
                var pullWindow = Mathf.Max(this.weapon.MaxDrawSeconds, CharacterAnimationPose.WeightSnap)
                    * CharacterAnimationPose.BowPullShare;
                var elapsed = Mathf.Clamp(this.weapon.RaisePoseElapsed, 0f, pullWindow);
                if (elapsed < pullWindow)
                {
                    return CharacterAnimationPose.BowPhasePlayback(clipTime, 0f, pullEnd, pullWindow - elapsed);
                }

                return CharacterAnimationPose.BowPhasePlayback(clipTime, pullEnd, pullEnd, 0f);
            }

            if (timing.FollowThrough > 0f)
            {
                return CharacterAnimationPose.BowPhasePlayback(clipTime, looseStart, clipEnd, timing.FollowThrough);
            }

            return 0f;
        }

        private float BowClipSpeed(SwingTiming timing)
        {
            var length = this.appliedBowClip != null ? this.appliedBowClip.length : 0f;
            if (length <= CharacterAnimationPose.WeightSnap)
            {
                return 1f;
            }

            if (this.TryReadSwing(out var time, out var clipLength)
                && time >= clipLength - 0.02f)
            {
                return 0f;
            }

            var window = this.BowClipWindow(timing);
            if (window <= CharacterAnimationPose.WeightSnap)
            {
                return 0f;
            }

            return length / window;
        }

        private float BowClipWindow(SwingTiming timing)
        {
            if (this.weapon.BowPoseIsLoose)
            {
                return timing.FollowThrough > CharacterAnimationPose.WeightSnap
                    ? timing.FollowThrough
                    : 0.35f;
            }

            if (this.weapon.IsDrawing)
            {
                return Mathf.Max(this.weapon.MaxDrawSeconds, CharacterAnimationPose.WeightSnap);
            }

            if (this.weapon.BowPoseSkipsPull)
            {
                return 0f;
            }

            return Mathf.Max(this.weapon.MaxDrawSeconds, CharacterAnimationPose.WeightSnap)
                * CharacterAnimationPose.BowPullShare;
        }

        private void ApplyBowPhaseClip()
        {
            if (this.animator == null
                || this.weapon == null
                || !this.weapon.UsesBow
                || (!this.weapon.IsBowRaised && !this.weapon.IsDrawing && !this.WeaponCasting()))
            {
                this.RestoreBowOverride();
                return;
            }

            var phase = this.CurrentBowClip();
            var key = this.ActiveWeaponSet()?.Attack;
            if (phase == null || key == null)
            {
                return;
            }

            this.EnsureBowOverride(key, phase);
        }

        private AnimationClip CurrentBowClip()
        {
            if (this.weapon.BowPoseIsLoose)
            {
                return this.weapon.BowLooseClip;
            }

            if (this.weapon.IsDrawing || this.weapon.BowPoseSkipsPull)
            {
                return this.weapon.BowDrawClip;
            }

            return this.weapon.BowRaiseClip;
        }

        private void EnsureBowOverride(AnimationClip key, AnimationClip phase)
        {
            if (this.appliedBowClip == phase
                && this.bowOverride != null
                && this.animator.runtimeAnimatorController == this.bowOverride)
            {
                return;
            }

            var current = this.animator.runtimeAnimatorController;
            if (current == null)
            {
                return;
            }

            var source = current == this.bowOverride ? this.controllerBeforeBow : current;
            if (source == null)
            {
                return;
            }

            if (this.bowOverride == null || this.controllerBeforeBow != source)
            {
                this.controllerBeforeBow = source;
                this.bowOverride = new AnimatorOverrideController(source);
            }

            this.clipOverrides.Clear();
            this.bowOverride.GetOverrides(this.clipOverrides);
            var replaced = false;
            for (var i = 0; i < this.clipOverrides.Count; i++)
            {
                var original = this.clipOverrides[i].Key;
                if (original != key && (original == null || original.name != key.name))
                {
                    continue;
                }

                this.clipOverrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(original, phase);
                replaced = true;
            }

            if (!replaced)
            {
                return;
            }

            this.bowOverride.ApplyOverrides(this.clipOverrides);
            this.appliedBowClip = phase;
            this.animator.runtimeAnimatorController = this.bowOverride;
        }

        private void RestoreBowOverride()
        {
            if (this.bowOverride == null || this.animator == null)
            {
                return;
            }

            if (this.animator.runtimeAnimatorController == this.bowOverride && this.controllerBeforeBow != null)
            {
                this.animator.runtimeAnimatorController = this.controllerBeforeBow;
            }

            this.appliedBowClip = null;
            this.bowOverride = null;
            this.controllerBeforeBow = null;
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

        private void NoteBowPoseEdge()
        {
            if (this.weapon == null || !this.weapon.UsesBow)
            {
                return;
            }

            var version = this.weapon.BowPoseVersion;
            if (version == this.bowPoseVersion)
            {
                return;
            }

            this.bowPoseVersion = version;
            this.approachLatched = false;
            if (this.animator == null || !this.animator.isActiveAndEnabled || !this.animator.isInitialized)
            {
                return;
            }

            if (this.upperLayer < 0)
            {
                return;
            }

            var set = this.ActiveWeaponSet();
            var type = set != null ? set.WeaponType : CharacterAnimationParameters.ArcherWeapon;
            var path = CharacterAnimationParameters.UpperBodyLayer
                + "."
                + CharacterAnimationParameters.SwingState
                + "."
                + CharacterAnimationParameters.WeaponStateName(type);
            this.animator.Play(path, this.upperLayer, 0f);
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
            this.visualRoot.localRotation = Quaternion.Euler(
                0f,
                CharacterAnimationPose.VisualYaw(this.movement.FacingSign),
                0f);
            this.StraightenBowAim();
        }

        /// <summary>
        /// The bow clip plays on an arms mask, so the spine stays on the base facing.
        /// The run cycle still yaws the hips, and the clip aims the arms along the model's side.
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
            this.AimBowArms();
        }

        /// <summary>
        /// The masked clip holds the bow out to the model's side, perpendicular to the shot.
        /// Swing both arms around world up so the bow hand lines up with the shot.
        /// </summary>
        private void AimBowArms()
        {
            var bowHand = this.animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var drawHand = this.animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (bowHand == null || drawHand == null)
            {
                return;
            }

            var aim = bowHand.position - drawHand.position;
            if (aim.sqrMagnitude < 0.0001f)
            {
                var chest = this.animator.GetBoneTransform(HumanBodyBones.Chest)
                    ?? this.animator.GetBoneTransform(HumanBodyBones.Spine);
                if (chest == null)
                {
                    return;
                }

                aim = bowHand.position - chest.position;
            }

            if (!CharacterAnimationPose.BowArmYaw(aim, this.movement.FacingSign, out var yaw))
            {
                return;
            }

            this.YawBone(this.animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), yaw);
            this.YawBone(this.animator.GetBoneTransform(HumanBodyBones.RightUpperArm), yaw);
        }

        private void YawBone(Transform bone, float yaw)
        {
            if (bone == null)
            {
                return;
            }

            bone.Rotate(Vector3.up, yaw, Space.World);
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
        /// The hand constraint runs after LateUpdate and would leave the bow on the pre-yaw hand.
        /// Put the slot back on the bone, then stand the bow up along the shot.
        /// </summary>
        private void SeatBowInHand()
        {
            if (this == null || this.weapon == null || !this.weapon.UsesBow || this.movement == null)
            {
                return;
            }

            var grip = this.FindBowGrip();
            if (grip == null || grip.transform.childCount == 0)
            {
                return;
            }

            var bow = grip.transform.GetChild(0);
            var aiming = this.weapon.IsBowRaised || this.weapon.IsDrawing || this.WeaponCasting();
            if (!aiming)
            {
                bow.localPosition = Vector3.zero;
                bow.localRotation = Quaternion.identity;
                return;
            }

            this.ReseatHandSlots();
            var hand = grip.transform.parent != null ? grip.transform.parent : grip.transform;
            bow.SetPositionAndRotation(
                hand.position,
                CharacterAnimationPose.BowInHandRotation(this.movement.FacingSign));
        }

        private HandGrip FindBowGrip()
        {
            var slots = this.GetComponentsInChildren<HeldPropSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                var grip = slots[i] != null ? slots[i].FindGrip(GripClass.Bow) : null;
                if (grip != null && grip.transform.childCount > 0)
                {
                    return grip;
                }
            }

            return null;
        }

        private void ReseatHandSlots()
        {
            var slots = this.GetComponentsInChildren<HeldPropSlot>(true);
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null)
                {
                    continue;
                }

                var constraint = slot.GetComponent<ParentConstraint>();
                if (constraint == null || constraint.sourceCount == 0)
                {
                    continue;
                }

                var source = constraint.GetSource(0).sourceTransform;
                if (source == null)
                {
                    continue;
                }

                slot.transform.SetPositionAndRotation(
                    source.TransformPoint(constraint.GetTranslationOffset(0)),
                    source.rotation * Quaternion.Euler(constraint.GetRotationOffset(0)));
            }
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
        }
    }
}
