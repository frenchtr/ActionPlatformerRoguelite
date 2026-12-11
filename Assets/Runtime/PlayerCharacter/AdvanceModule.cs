using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Forward footwork. Closes measure without i-frames or body-phasing (APR-264).
    /// </summary>
    public class AdvanceModule : CharacterModule, IAdvanceTuning
    {
        public float AdvanceSpeed = 7f;
        public float Duration = 0.25f;
        public float Cooldown = 0.65f;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue advanceCue;

        public override int Priority => 0;

        public bool IsAdvancing { get; private set; }

        public bool IsReady => !this.IsAdvancing && this.cooldownRemaining <= 0f;

        public void Ready()
        {
            this.cooldownRemaining = 0f;
        }

        public void SetRemainingCooldown(float seconds)
        {
            this.cooldownRemaining = Mathf.Max(0f, seconds);
        }

        private float timeRemaining;

        private float cooldownRemaining;

        private int advanceDirection = 1;

        private bool airAdvanceAvailable = true;

        private BackstepModule backstep;

        private PlungeModule plunge;

        private bool plungeResolved;

        private bool backstepResolved;

        private bool advanceBaselinesCaptured;
        private float baselineAdvanceSpeed;
        private float baselineDuration;
        private float baselineCooldown;

        float IAdvanceTuning.AdvanceSpeed
        {
            get => this.AdvanceSpeed;
            set => this.AdvanceSpeed = Mathf.Max(0f, value);
        }

        float IAdvanceTuning.Duration
        {
            get => this.Duration;
            set => this.Duration = Mathf.Max(0f, value);
        }

        float IAdvanceTuning.Cooldown
        {
            get => this.Cooldown;
            set => this.Cooldown = Mathf.Max(0f, value);
        }

        public void ResetTuning()
        {
            this.CaptureAdvanceBaselines();
            if (!this.advanceBaselinesCaptured)
            {
                return;
            }

            this.AdvanceSpeed = this.baselineAdvanceSpeed;
            this.Duration = this.baselineDuration;
            this.Cooldown = this.baselineCooldown;
        }

        private void Awake()
        {
            this.CaptureAdvanceBaselines();
        }

        private void CaptureAdvanceBaselines()
        {
            if (this.advanceBaselinesCaptured)
            {
                return;
            }

            this.baselineAdvanceSpeed = this.AdvanceSpeed;
            this.baselineDuration = this.Duration;
            this.baselineCooldown = this.Cooldown;
            this.advanceBaselinesCaptured = true;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (context.Motor.IsStableOnGround)
            {
                this.airAdvanceAvailable = true;
            }

            if (this.cooldownRemaining > 0f)
            {
                this.cooldownRemaining = Mathf.Max(0f, this.cooldownRemaining - context.DeltaTime);
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            var rules = this.GetComponent<BoonRulesBehaviour>();
            if (!this.IsAdvancing
                && context.Command.AdvanceDown
                && this.cooldownRemaining <= 0f
                && this.CanAdvance(context)
                && !context.AttackCommitted
                && !this.IsBackstepInProgress()
                && !this.PlungeIsBusy()
                && (rules == null || !rules.IsLocked(VerbLock.Advance)))
            {
                this.BeginAdvance(context);
            }

            if (!this.IsAdvancing)
            {
                return;
            }

            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;
            context.FacingSign = this.advanceDirection;
            velocity.y = 0f;
            velocity.z = 0f;
            velocity.x = this.advanceDirection * this.AdvanceSpeed;
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (!this.IsAdvancing)
            {
                return;
            }

            this.timeRemaining -= context.DeltaTime;
            if (this.timeRemaining <= 0f)
            {
                this.EndAdvance();
            }
        }

        private bool CanAdvance(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.airAdvanceAvailable;
        }

        private bool IsBackstepInProgress()
        {
            if (!this.backstepResolved)
            {
                this.backstep = this.GetComponent<BackstepModule>();
                this.backstepResolved = true;
            }

            return this.backstep != null
                && this.backstep.isActiveAndEnabled
                && this.backstep.IsBackstepping;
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

        private void BeginAdvance(CharacterSimulationContext context)
        {
            this.advanceDirection = ResolveDirection(context);
            this.IsAdvancing = true;
            this.timeRemaining = this.Duration;
            this.audioService?.Play(this.advanceCue);
            this.GetComponent<BoonRulesBehaviour>()?.OnDashStarted();

            if (!context.Motor.IsStableOnGround)
            {
                this.airAdvanceAvailable = false;
            }
        }

        private void EndAdvance()
        {
            this.IsAdvancing = false;
            this.cooldownRemaining = this.Cooldown;
            this.GetComponent<BoonRulesBehaviour>()?.OnDashEnded();
        }

        private static int ResolveDirection(CharacterSimulationContext context)
        {
            if (Mathf.Abs(context.Command.MoveX) > 0.01f)
            {
                return context.Command.MoveX > 0f ? 1 : -1;
            }

            return context.FacingSign < 0 ? -1 : 1;
        }
    }
}
