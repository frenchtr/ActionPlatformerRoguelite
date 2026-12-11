using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Retreat footwork. Clears the pocket by distance, not i-frames (APR-264).
    /// </summary>
    public class BackstepModule : CharacterModule, IBackstepTuning
    {
        public float BackstepSpeed = 8f;
        public float Duration = 0.25f;
        public float Cooldown = 0.85f;

        public const float FollowUpWindow = 0.45f;
        public const float LungeSpeed = 12f;
        public const float LungeSeconds = 0.16f;

        private float baselineCooldown = 0.85f;

        float IBackstepTuning.Cooldown
        {
            get => this.Cooldown;
            set => this.Cooldown = Mathf.Max(ReduceBackstepCooldownEffect.MinimumCooldown, value);
        }

        public void ResetTuning()
        {
            this.Cooldown = this.baselineCooldown;
        }

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue backstepCue;

        public override int Priority => 1;

        public bool IsBackstepping { get; private set; }

        /// <summary>True while the attack that cancels or follows a backstep is lunging forward.</summary>
        public bool IsFollowUp { get; private set; }

        public bool IsReady => !this.IsBackstepping && this.cooldownRemaining <= 0f;

        private float timeRemaining;

        private float cooldownRemaining;

        private int backstepDirection = -1;

        private float followUpRemaining;

        private float lungeRemaining;

        private int lungeDirection = 1;

        private bool airBackstepAvailable = true;

        private AdvanceModule advance;

        private PlungeModule plunge;

        private bool plungeResolved;

        private bool advanceResolved;

        private void Awake()
        {
            this.baselineCooldown = this.Cooldown;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (context.Motor.IsStableOnGround)
            {
                this.airBackstepAvailable = true;
            }

            if (this.cooldownRemaining > 0f)
            {
                this.cooldownRemaining = Mathf.Max(0f, this.cooldownRemaining - context.DeltaTime);
            }

            this.TickFollowUp(context);
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (this.lungeRemaining > 0f)
            {
                context.SuppressLocomotion = true;
                context.SuppressGravity = true;
                context.LockFacing = true;
                velocity.x = this.lungeDirection * LungeSpeed;
                velocity.y = 0f;
                return;
            }

            var rules = this.GetComponent<BoonRulesBehaviour>();
            if (!this.IsBackstepping
                && context.Command.BackstepDown
                && this.cooldownRemaining <= 0f
                && this.CanBackstep(context)
                && !context.AttackCommitted
                && !this.IsAdvanceInProgress()
                && !this.PlungeIsBusy()
                && (rules == null || !rules.IsLocked(VerbLock.Backstep)))
            {
                this.BeginBackstep(context);
            }

            if (!this.IsBackstepping)
            {
                return;
            }

            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;
            velocity.x = this.backstepDirection * this.BackstepSpeed;
            velocity.y = 0f;
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (!this.IsBackstepping)
            {
                return;
            }

            this.timeRemaining -= context.DeltaTime;
            if (this.timeRemaining <= 0f)
            {
                this.EndBackstep();
            }
        }

        private bool CanBackstep(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.airBackstepAvailable;
        }

        private bool IsAdvanceInProgress()
        {
            if (!this.advanceResolved)
            {
                this.advance = this.GetComponent<AdvanceModule>();
                this.advanceResolved = true;
            }

            return this.advance != null && this.advance.isActiveAndEnabled && this.advance.IsAdvancing;
        }

        private bool PlungeIsBusy()
        {
            if (!this.plungeResolved)
            {
                this.plunge = this.GetComponent<PlungeModule>();
                this.plungeResolved = true;
            }

            return this.plunge != null && this.plunge.isActiveAndEnabled && this.plunge.IsBusy;
        }

        private void BeginBackstep(CharacterSimulationContext context)
        {
            var facing = context.FacingSign < 0 ? -1 : 1;
            this.backstepDirection = -facing;
            this.IsBackstepping = true;
            this.timeRemaining = this.Duration;
            this.audioService?.Play(this.backstepCue);
            this.GetComponent<BoonRulesBehaviour>()?.OnBackstep();

            if (!context.Motor.IsStableOnGround)
            {
                this.airBackstepAvailable = false;
            }
        }

        private void TickFollowUp(CharacterSimulationContext context)
        {
            if (this.WantsFollowUp(context))
            {
                this.BeginFollowUp(context);
                return;
            }

            if (this.lungeRemaining > 0f)
            {
                this.lungeRemaining -= context.DeltaTime;
                if (this.lungeRemaining <= 0f)
                {
                    this.IsFollowUp = false;
                }

                return;
            }

            if (this.followUpRemaining > 0f)
            {
                this.followUpRemaining = Mathf.Max(0f, this.followUpRemaining - context.DeltaTime);
            }
        }

        private bool WantsFollowUp(CharacterSimulationContext context)
        {
            return !context.SuppressAttack
                && context.Command.AttackDown
                && (this.IsBackstepping || this.followUpRemaining > 0f);
        }

        private void BeginFollowUp(CharacterSimulationContext context)
        {
            if (this.IsBackstepping)
            {
                this.EndBackstep();
            }

            this.followUpRemaining = 0f;
            this.IsFollowUp = true;
            this.lungeRemaining = LungeSeconds;
            this.lungeDirection = context.FacingSign < 0 ? -1 : 1;
        }

        private void EndBackstep()
        {
            this.IsBackstepping = false;
            this.cooldownRemaining = this.Cooldown;
            this.followUpRemaining = FollowUpWindow;
        }
    }
}
