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
    /// velocity. Apply Root Motion stays off.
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
        private float moveSwingStrikeTime = CharacterAnimationPose.ActiveDuration;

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
        private bool moveSwingLatched;
        private int upperLayer = -1;
        private int deathLayer = -1;

        public float GroundedWeight => this.groundedWeight;

        private void Awake()
        {
            this.ResolveReferences();
            this.CacheLayers();
            if (this.animator != null)
            {
                this.animator.applyRootMotion = false;
            }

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

            var aiSwinging = false;
            var aiDashing = false;
            var aiWindow = 0f;
            for (var i = 0; i < this.actionPoses.Length; i++)
            {
                this.actionPoses[i]?.Contribute(ref aiSwinging, ref aiDashing, ref aiWindow);
            }

            var swinging = this.IsWeaponSwinging() || aiSwinging;
            var window = aiSwinging && aiWindow > 0f ? aiWindow : this.swingWindowSeconds;
            var input = new CharacterAnimationInput
            {
                HorizontalSpeed = this.dampedSpeed,
                VerticalSpeed = velocity.y,
                Grounded = this.groundedWeight >= 1f,
                IsDashing = (this.dash != null && this.dash.IsDashing) || aiDashing,
                IsBackstepping = this.backstep != null && this.backstep.IsBackstepping,
                IsSwinging = swinging,
                IsBlocking = this.block != null && this.block.IsBlocking,
                Dead = (this.defeat != null && this.defeat.IsPlaying) || this.IsHealthDead(),
                SpeedDeadzone = this.speedDeadzone,
                RunReferenceSpeed = this.runReferenceSpeed,
                DashClipLength = this.dashClipLength,
                DashDuration = this.dashDuration,
            };

            var sample = CharacterAnimationPose.Map(input);
            sample.GroundedWeight = this.groundedWeight;
            CharacterAnimationPose.ComplementWeights(
                sample.GroundedWeight,
                sample.DashWeight,
                out sample.AirborneWeight,
                out sample.LocomotionWeight,
                sample.IsBackstepping);

            this.moveSwingLatched = CharacterAnimationPose.NextMoveSwing(
                swinging,
                this.moveSwingLatched,
                grounded,
                rawSpeed);
            this.Write(sample, this.moveSwingLatched, grounded, window);
            this.ApplyVisualYaw();
            return sample;
        }

        private void Write(CharacterAnimationSample sample, bool moveSwinging, bool grounded, float swingWindow)
        {
            if (this.animator == null || this.animator.runtimeAnimatorController == null)
            {
                return;
            }

            this.animator.applyRootMotion = false;
            this.animator.SetFloat(CharacterAnimationParameters.Speed, sample.Speed);
            this.animator.SetFloat(CharacterAnimationParameters.VerticalSpeed, sample.VerticalSpeed);
            this.animator.SetFloat(CharacterAnimationParameters.GroundedWeight, sample.GroundedWeight);
            this.animator.SetFloat(CharacterAnimationParameters.AirborneWeight, sample.AirborneWeight);
            this.animator.SetFloat(CharacterAnimationParameters.DashWeight, sample.DashWeight);
            this.animator.SetFloat(CharacterAnimationParameters.LocomotionWeight, sample.LocomotionWeight);
            this.animator.SetFloat(CharacterAnimationParameters.LocomotionPlayback, sample.LocomotionPlayback);
            this.animator.SetBool(CharacterAnimationParameters.IsSwinging, sample.IsSwinging);
            this.animator.SetBool(CharacterAnimationParameters.IsMoveSwinging, moveSwinging);
            this.animator.SetBool(CharacterAnimationParameters.IsDashing, sample.IsDashing);
            this.animator.SetBool(CharacterAnimationParameters.IsBackstepping, sample.IsBackstepping);
            this.animator.SetBool(CharacterAnimationParameters.IsGrounded, grounded);
            this.animator.SetBool(CharacterAnimationParameters.IsBlocking, sample.IsBlocking);
            this.animator.SetBool(CharacterAnimationParameters.Dead, sample.Dead);
            var strike = moveSwinging ? this.moveSwingStrikeTime : this.swingStrikeTime;
            this.animator.SetFloat(
                CharacterAnimationParameters.SwingPlayback,
                CharacterAnimationPose.SwingStateSpeed(strike, swingWindow));

            if (this.upperLayer >= 0)
            {
                this.animator.SetLayerWeight(
                    this.upperLayer,
                    CharacterAnimationPose.UpperBodyWeight(
                        sample.IsSwinging,
                        sample.IsBlocking,
                        sample.Dead,
                        moveSwinging));
            }

            if (this.deathLayer >= 0)
            {
                this.animator.SetLayerWeight(
                    this.deathLayer,
                    CharacterAnimationPose.DeathWeight(sample.Dead));
            }
        }

        private bool IsWeaponSwinging()
        {
            var ability = this.weapon != null ? this.weapon.ActiveAbility : null;
            return ability != null && ability.State != AbilityState.Idle;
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
