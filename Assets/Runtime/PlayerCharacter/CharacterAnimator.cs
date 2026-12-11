using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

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
        private AdvanceModule dash;

        [SerializeField]
        private BackstepModule backstep;

        [SerializeField]
        private PlungeModule plunge;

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
        private AnimationClip swingClip;

        [SerializeField]
        private AnimationClip riposteClip;

        [SerializeField]
        private AnimationClip chainAttack;

        [SerializeField]
        private AnimationClip chainAttackSecond;

        [SerializeField]
        private AnimationClip chainAttackThird;

        [SerializeField]
        private AnimationClip backstepAttack;

        [SerializeField]
        private ScriptableAudioService footstepAudio;

        [SerializeField]
        private SoundCue footstepCue;

        private float groundedWeight = 1f;
        private ICharacterActionPose[] actionPoses = System.Array.Empty<ICharacterActionPose>();
        private bool actionPosesResolved;
        private float dampedSpeed;
        private bool approachLatched;
        private bool swingPoseOpen;
        private AbilityState observedAbilityState = AbilityState.Idle;
        private float latchedApproachSeconds;
        private int upperLayer = -1;
        private int deathLayer = -1;
        private readonly List<AnimatorClipInfo> clipBuffer = new();
        private readonly List<KeyValuePair<AnimationClip, AnimationClip>> clipOverrides = new();
        private RuntimeAnimatorController controllerBeforeRiposte;
        private AnimatorOverrideController riposteOverride;
        private bool appliedRiposte;
        private RuntimeAnimatorController controllerBeforeChain;
        private AnimatorOverrideController chainOverride;
        private int appliedChainStep = -1;
        private RuntimeAnimatorController controllerBeforeFollowUp;
        private AnimatorOverrideController followUpOverride;
        private bool appliedFollowUp;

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

            this.ApplyRiposteClip();
            this.ApplyChainClip();
            this.ApplyBackstepAttackClip();
            this.NoteCastEdge();

            var aiSwinging = false;
            var aiDashing = false;
            var aiTiming = default(SwingTiming);
            for (var i = 0; i < this.actionPoses.Length; i++)
            {
                this.actionPoses[i]?.Contribute(ref aiSwinging, ref aiDashing, ref aiTiming);
            }

            var playerDashing = this.dash != null && this.dash.IsAdvancing;
            var drawing = this.weapon != null && this.weapon.IsDrawing;
            var swinging = this.IsWeaponSwinging() || aiSwinging || drawing;
            var timing = this.ResolveSwingTiming(swinging, aiSwinging, aiTiming);
            var input = new CharacterAnimationInput
            {
                HorizontalSpeed = this.dampedSpeed,
                VerticalSpeed = velocity.y,
                Grounded = this.groundedWeight >= 1f,
                IsDashing = playerDashing || aiDashing,
                IsBackstepping = this.backstep != null && this.backstep.IsBackstepping,
                IsPlunging = this.plunge != null && this.plunge.IsPlunging,
                IsSwinging = swinging,
                IsBlocking = this.block != null && this.block.IsBlocking,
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
            return sample;
        }

        private SwingTiming ResolveSwingTiming(bool swinging, bool aiSwinging, SwingTiming aiTiming)
        {
            if (this.weapon != null && this.weapon.IsDrawing)
            {
                var remaining = this.weapon.DrawSecondsRemaining;
                if (this.weapon.DrawCharge >= 1f || remaining <= 0f)
                {
                    remaining = 0.0001f;
                }

                return new SwingTiming
                {
                    SecondsUntilImpact = remaining,
                    FollowThrough = 0f,
                    Supplied = true,
                };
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

            if (this.swingPoseOpen)
            {
                return SwingTiming.Follow(1f);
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
            this.animator.SetBool(CharacterAnimationParameters.IsPlunging, sample.IsPlunging);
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

            if (this.upperLayer >= 0)
            {
                this.animator.SetLayerWeight(
                    this.upperLayer,
                    CharacterAnimationPose.UpperBodyWeight(
                        sample.IsSwinging,
                        sample.IsBlocking,
                        sample.Dead));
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

        private void ApplyChainClip()
        {
            if (this.animator == null || this.weapon == null || this.weapon.UsesBow)
            {
                this.RestoreChainClip();
                return;
            }

            if (this.weapon.PlayingRiposte || (this.backstep != null && this.backstep.IsFollowUp))
            {
                return;
            }

            var step = this.weapon.ChainStep;
            var clip = SwingClipSelection.ForChain(
                this.chainAttack,
                this.chainAttackSecond,
                this.chainAttackThird,
                step);
            if (step <= 0 || clip == null || clip == this.chainAttack)
            {
                this.RestoreChainClip();
                return;
            }

            if (this.appliedChainStep == step
                && this.chainOverride != null
                && this.animator.runtimeAnimatorController == this.chainOverride)
            {
                return;
            }

            var current = this.animator.runtimeAnimatorController;
            if (current == null)
            {
                return;
            }

            if (this.controllerBeforeChain == null || current != this.chainOverride)
            {
                this.controllerBeforeChain = current;
            }

            this.chainOverride = new AnimatorOverrideController(this.controllerBeforeChain);
            this.clipOverrides.Clear();
            this.chainOverride.GetOverrides(this.clipOverrides);
            var replaced = false;
            for (var i = 0; i < this.clipOverrides.Count; i++)
            {
                var key = this.clipOverrides[i].Key;
                if (key == null)
                {
                    continue;
                }

                var isSwing = this.chainAttack != null
                    ? key == this.chainAttack
                    : key.name.IndexOf("Attack1", System.StringComparison.Ordinal) >= 0
                        && key.name.IndexOf("Move", System.StringComparison.Ordinal) < 0;
                if (!isSwing)
                {
                    continue;
                }

                this.clipOverrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, clip);
                replaced = true;
            }

            if (!replaced)
            {
                return;
            }

            this.chainOverride.ApplyOverrides(this.clipOverrides);
            this.appliedChainStep = step;
            this.animator.runtimeAnimatorController = this.chainOverride;
        }

        private void RestoreChainClip()
        {
            if (this.controllerBeforeChain == null || this.animator == null)
            {
                this.appliedChainStep = -1;
                return;
            }

            if (this.animator.runtimeAnimatorController == this.chainOverride)
            {
                this.animator.runtimeAnimatorController = this.controllerBeforeChain;
            }

            this.controllerBeforeChain = null;
            this.chainOverride = null;
            this.appliedChainStep = -1;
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

        private void ApplyRiposteClip()
        {
            if (this.animator == null || this.weapon == null || this.weapon.UsesBow)
            {
                this.RestoreRiposteClip();
                return;
            }

            if (this.backstep != null && this.backstep.IsFollowUp)
            {
                return;
            }

            var clip = RiposteClipSelection.ForSwing(this.swingClip, this.riposteClip, this.weapon.PlayingRiposte);
            if (!this.weapon.PlayingRiposte || clip == null || clip == this.swingClip)
            {
                this.RestoreRiposteClip();
                return;
            }

            if (this.appliedRiposte
                && this.riposteOverride != null
                && this.animator.runtimeAnimatorController == this.riposteOverride)
            {
                return;
            }

            var current = this.animator.runtimeAnimatorController;
            if (current == null)
            {
                return;
            }

            if (this.controllerBeforeRiposte == null || current != this.riposteOverride)
            {
                this.controllerBeforeRiposte = current;
            }

            this.riposteOverride = new AnimatorOverrideController(this.controllerBeforeRiposte);
            this.clipOverrides.Clear();
            this.riposteOverride.GetOverrides(this.clipOverrides);
            var replaced = false;
            for (var i = 0; i < this.clipOverrides.Count; i++)
            {
                var key = this.clipOverrides[i].Key;
                if (key == null)
                {
                    continue;
                }

                var isSwing = this.swingClip != null
                    ? key == this.swingClip
                    : key.name.IndexOf("Attack1", System.StringComparison.Ordinal) >= 0
                        && key.name.IndexOf("Move", System.StringComparison.Ordinal) < 0
                        && key.name.IndexOf("Special", System.StringComparison.Ordinal) < 0;
                if (!isSwing)
                {
                    continue;
                }

                this.clipOverrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, clip);
                replaced = true;
            }

            if (!replaced)
            {
                return;
            }

            this.riposteOverride.ApplyOverrides(this.clipOverrides);
            this.appliedRiposte = true;
            this.animator.runtimeAnimatorController = this.riposteOverride;
        }

        private void RestoreRiposteClip()
        {
            if (this.controllerBeforeRiposte == null || this.animator == null)
            {
                this.appliedRiposte = false;
                return;
            }

            if (this.animator.runtimeAnimatorController == this.riposteOverride)
            {
                this.animator.runtimeAnimatorController = this.controllerBeforeRiposte;
            }

            this.controllerBeforeRiposte = null;
            this.riposteOverride = null;
            this.appliedRiposte = false;
        }

        private void ApplyBackstepAttackClip()
        {
            var followUp = this.backstep != null && this.backstep.IsFollowUp && this.backstepAttack != null;
            if (this.animator == null || !followUp)
            {
                this.RestoreBackstepAttackClip();
                return;
            }

            if (this.appliedFollowUp
                && this.followUpOverride != null
                && this.animator.runtimeAnimatorController == this.followUpOverride)
            {
                return;
            }

            var current = this.animator.runtimeAnimatorController;
            if (current == null)
            {
                return;
            }

            if (this.controllerBeforeFollowUp == null || current != this.followUpOverride)
            {
                this.controllerBeforeFollowUp = current;
            }

            this.followUpOverride = new AnimatorOverrideController(this.controllerBeforeFollowUp);
            this.clipOverrides.Clear();
            this.followUpOverride.GetOverrides(this.clipOverrides);
            var replaced = false;
            for (var i = 0; i < this.clipOverrides.Count; i++)
            {
                var key = this.clipOverrides[i].Key;
                if (key == null)
                {
                    continue;
                }

                var isSwing = this.swingClip != null
                    ? key == this.swingClip
                    : key.name.IndexOf("Attack1", System.StringComparison.Ordinal) >= 0
                        && key.name.IndexOf("Move", System.StringComparison.Ordinal) < 0;
                if (!isSwing)
                {
                    continue;
                }

                this.clipOverrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, this.backstepAttack);
                replaced = true;
            }

            if (!replaced)
            {
                return;
            }

            this.followUpOverride.ApplyOverrides(this.clipOverrides);
            this.appliedFollowUp = true;
            this.animator.runtimeAnimatorController = this.followUpOverride;
        }

        private void RestoreBackstepAttackClip()
        {
            if (this.controllerBeforeFollowUp != null
                && this.animator != null
                && this.animator.runtimeAnimatorController == this.followUpOverride)
            {
                this.animator.runtimeAnimatorController = this.controllerBeforeFollowUp;
            }

            this.controllerBeforeFollowUp = null;
            this.followUpOverride = null;
            this.appliedFollowUp = false;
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
            var casting = this.WeaponCasting();
            var keep = casting || (this.swingPoseOpen && this.SwingClipHasTail());
            this.swingPoseOpen = keep;
            return keep;
        }

        private bool SwingClipHasTail()
        {
            return this.TryReadSwing(out var swingTime, out var swingLength)
                && swingLength - swingTime > CharacterAnimationPose.WeightSnap;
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
        }

        private void CacheLayers()
        {
            this.upperLayer = -1;
            this.deathLayer = -1;
            if (this.animator == null)
            {
                return;
            }

            this.upperLayer = this.animator.GetLayerIndex(CharacterAnimationParameters.UpperBodyLayer);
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
                this.dash = this.GetComponent<AdvanceModule>();
            }

            if (this.backstep == null)
            {
                this.backstep = this.GetComponent<BackstepModule>();
            }

            if (this.plunge == null)
            {
                this.plunge = this.GetComponent<PlungeModule>();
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
