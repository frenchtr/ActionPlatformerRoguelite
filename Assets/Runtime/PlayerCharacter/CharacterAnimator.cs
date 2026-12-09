using KinematicCharacterController;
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
        private AttackModule attack;

        [SerializeField]
        private BlockModule block;

        [SerializeField]
        private PlayerDefeatSequence defeat;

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

        private float groundedWeight = 1f;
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

            var input = new CharacterAnimationInput
            {
                HorizontalSpeed = this.dampedSpeed,
                VerticalSpeed = velocity.y,
                Grounded = this.groundedWeight >= 1f,
                IsDashing = this.dash != null && this.dash.IsDashing,
                IsSwinging = this.attack != null && this.attack.IsSwinging,
                IsBlocking = this.block != null && this.block.IsBlocking,
                Dead = this.defeat != null && this.defeat.IsPlaying,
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
                out sample.LocomotionWeight);

            var swinging = this.attack != null && this.attack.IsSwinging;
            this.moveSwingLatched = CharacterAnimationPose.NextMoveSwing(
                swinging,
                this.moveSwingLatched,
                grounded,
                rawSpeed);
            this.Write(sample, this.moveSwingLatched, grounded);
            this.ApplyVisualYaw();
            return sample;
        }

        private void Write(CharacterAnimationSample sample, bool moveSwinging, bool grounded)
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
            this.animator.SetBool(CharacterAnimationParameters.IsGrounded, grounded);
            this.animator.SetBool(CharacterAnimationParameters.IsBlocking, sample.IsBlocking);
            this.animator.SetBool(CharacterAnimationParameters.Dead, sample.Dead);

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

            if (this.attack == null)
            {
                this.attack = this.GetComponent<AttackModule>();
            }

            if (this.block == null)
            {
                this.block = this.GetComponent<BlockModule>();
            }

            if (this.defeat == null)
            {
                this.defeat = this.GetComponent<PlayerDefeatSequence>();
            }

            if (this.animator == null)
            {
                this.animator = this.GetComponent<Animator>();
            }
        }
    }
}
