using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class JumpModule : CharacterModule, IJumpTuning
    {
        public float JumpSpeed = 12f;
        public float AirJumpSpeed = 12f;
        public float WallJumpUpSpeed = 12f;
        public float WallJumpPushSpeed = 10f;
        public int MaxAirJumps = 1;
        public float CoyoteTime = 0.1f;
        public float BufferTime = 0.1f;
        public float JumpCutMultiplier = 0.5f;
        public bool AllowAirJump = true;
        public bool AllowWallJump = true;

        /// <summary>
        /// Share of jump height to keep. 1 is a normal jump. Takeoff speed uses the square root,
        /// so this number is the height, not the speed.
        /// </summary>
        public float HeightScale { get; set; } = 1f;

        /// <summary>
        /// While set, a jump press in the air is an air jump even if the body is touching a wall.
        /// Double-jump escapes use this so a tall face does not kick the enemy back off the wall.
        /// </summary>
        public bool SuppressWallJump { get; set; }

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue jumpCue;

        [SerializeField]
        private SoundCue wallJumpCue;

        [SerializeField]
        private SoundCue landCue;

        public override int Priority => 20;

        private float timeSinceJumpRequested = Mathf.Infinity;

        private float timeSinceAbleToJump;

        private bool jumpRequested;

        private bool jumpConsumed;

        private bool jumpedThisFrame;

        private bool cutApplied;

        private int airJumpsRemaining;

        private bool jumpActiveForCut;

        private bool wasAirborne;

        private bool jumpBaselinesCaptured;
        private float baselineJumpSpeed;
        private float baselineAirJumpSpeed;
        private int baselineMaxAirJumps;
        private float baselineWallJumpUpSpeed;
        private float baselineWallJumpPushSpeed;
        private float baselineCoyoteTime;
        private float baselineBufferTime;
        private float baselineJumpCutMultiplier;

        float IJumpTuning.JumpSpeed
        {
            get => this.JumpSpeed;
            set => this.JumpSpeed = value;
        }

        float IJumpTuning.AirJumpSpeed
        {
            get => this.AirJumpSpeed;
            set => this.AirJumpSpeed = value;
        }

        int IJumpTuning.MaxAirJumps
        {
            get => this.MaxAirJumps;
            set => this.MaxAirJumps = Mathf.Max(0, value);
        }

        float IJumpTuning.WallJumpUpSpeed
        {
            get => this.WallJumpUpSpeed;
            set => this.WallJumpUpSpeed = value;
        }

        float IJumpTuning.WallJumpPushSpeed
        {
            get => this.WallJumpPushSpeed;
            set => this.WallJumpPushSpeed = value;
        }

        float IJumpTuning.CoyoteTime
        {
            get => this.CoyoteTime;
            set => this.CoyoteTime = Mathf.Max(0f, value);
        }

        float IJumpTuning.BufferTime
        {
            get => this.BufferTime;
            set => this.BufferTime = Mathf.Max(0f, value);
        }

        float IJumpTuning.JumpCutMultiplier
        {
            get => this.JumpCutMultiplier;
            set => this.JumpCutMultiplier = Mathf.Clamp01(value);
        }

        private void Awake()
        {
            this.CaptureJumpBaselines();
        }

        public void ResetTuning()
        {
            this.CaptureJumpBaselines();
            if (!this.jumpBaselinesCaptured)
            {
                return;
            }

            this.JumpSpeed = this.baselineJumpSpeed;
            this.AirJumpSpeed = this.baselineAirJumpSpeed;
            this.MaxAirJumps = this.baselineMaxAirJumps;
            this.WallJumpUpSpeed = this.baselineWallJumpUpSpeed;
            this.WallJumpPushSpeed = this.baselineWallJumpPushSpeed;
            this.CoyoteTime = this.baselineCoyoteTime;
            this.BufferTime = this.baselineBufferTime;
            this.JumpCutMultiplier = this.baselineJumpCutMultiplier;
        }

        private void CaptureJumpBaselines()
        {
            if (this.jumpBaselinesCaptured)
            {
                return;
            }

            this.baselineJumpSpeed = this.JumpSpeed;
            this.baselineAirJumpSpeed = this.AirJumpSpeed;
            this.baselineMaxAirJumps = this.MaxAirJumps;
            this.baselineWallJumpUpSpeed = this.WallJumpUpSpeed;
            this.baselineWallJumpPushSpeed = this.WallJumpPushSpeed;
            this.baselineCoyoteTime = this.CoyoteTime;
            this.baselineBufferTime = this.BufferTime;
            this.baselineJumpCutMultiplier = this.JumpCutMultiplier;
            this.jumpBaselinesCaptured = true;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (context.Command.JumpDown)
            {
                this.jumpRequested = true;
                this.timeSinceJumpRequested = 0f;
            }

            if (this.WillAcceptJump(context))
            {
                context.RequestWeaponCastCancel(WeaponCastCancel.Startup);
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.jumpedThisFrame = false;
            this.timeSinceJumpRequested += context.DeltaTime;

            if (!context.SuppressLocomotion && this.jumpRequested)
            {
                if (this.AllowWallJump && !this.SuppressWallJump && context.Motor.CanWallJump)
                {
                    this.PerformWallJump(context, ref velocity);
                }
                else if (!this.jumpConsumed && this.CanGroundJump(context))
                {
                    this.PerformGroundJump(context, ref velocity);
                }
                else if (this.AllowAirJump && this.airJumpsRemaining > 0)
                {
                    this.PerformAirJump(context, ref velocity);
                }
            }

            if (this.jumpActiveForCut && !this.cutApplied && !context.Command.JumpHeld && velocity.y > 0f)
            {
                velocity.y *= this.JumpCutMultiplier;
                this.cutApplied = true;
            }
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (this.jumpRequested && this.timeSinceJumpRequested > this.BufferTime)
            {
                this.jumpRequested = false;
            }

            var grounded = context.Motor.IsStableOnGround;
            if (this.wasAirborne && grounded && !this.jumpedThisFrame)
            {
                this.audioService?.Play(this.landCue);
            }

            this.wasAirborne = !grounded;

            if (grounded)
            {
                if (!this.jumpedThisFrame)
                {
                    this.jumpConsumed = false;
                    this.cutApplied = false;
                    this.jumpActiveForCut = false;
                    this.airJumpsRemaining = this.MaxAirJumps;
                }

                this.timeSinceAbleToJump = 0f;
            }
            else
            {
                this.timeSinceAbleToJump += context.DeltaTime;
            }
        }

        private bool CanGroundJump(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.timeSinceAbleToJump <= this.CoyoteTime;
        }

        private bool WillAcceptJump(CharacterSimulationContext context)
        {
            if (!this.jumpRequested || context.SuppressLocomotion || this.DodgeOwnsLocomotion())
            {
                return false;
            }

            if (this.AllowWallJump && !this.SuppressWallJump && context.Motor.CanWallJump)
            {
                return true;
            }

            if (!this.jumpConsumed && this.CanGroundJump(context))
            {
                return true;
            }

            return this.AllowAirJump && this.airJumpsRemaining > 0;
        }

        private bool DodgeOwnsLocomotion()
        {
            var dash = this.GetComponent<DashModule>();
            if (dash != null && dash.isActiveAndEnabled && dash.IsDashing)
            {
                return true;
            }

            var backstep = this.GetComponent<BackstepModule>();
            return backstep != null && backstep.isActiveAndEnabled && backstep.IsBackstepping;
        }

        private void PerformWallJump(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.UngroundRequested = true;
            velocity.y = this.ScaledVerticalSpeed(this.WallJumpUpSpeed);

            var pushSign = context.Motor.WallNormal.x >= 0f ? 1f : -1f;
            velocity.x = pushSign * this.WallJumpPushSpeed;
            context.FacingSign = pushSign >= 0f ? 1 : -1;
            context.LockFacing = true;

            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
            this.airJumpsRemaining = this.MaxAirJumps;
            this.audioService?.Play(this.wallJumpCue != null ? this.wallJumpCue : this.jumpCue);
        }

        private void PerformGroundJump(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.UngroundRequested = true;
            velocity.y = this.ScaledVerticalSpeed(this.JumpSpeed);
            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
            this.audioService?.Play(this.jumpCue);
        }

        public void RefundAirJump()
        {
            if (this.airJumpsRemaining < this.MaxAirJumps)
            {
                this.airJumpsRemaining++;
            }
        }

        private void PerformAirJump(CharacterSimulationContext context, ref Vector3 velocity)
        {
            context.UngroundRequested = true;
            velocity.y = this.ScaledVerticalSpeed(this.AirJumpSpeed);
            this.jumpRequested = false;
            this.jumpConsumed = true;
            this.airJumpsRemaining--;
            this.jumpedThisFrame = true;
            this.cutApplied = false;
            this.jumpActiveForCut = true;
            this.audioService?.Play(this.jumpCue);
        }

        private float ScaledVerticalSpeed(float speed)
        {
            return speed * Mathf.Sqrt(Mathf.Max(0f, this.HeightScale));
        }
    }
}
