using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class DashModule : CharacterModule
    {
        public float DashSpeed = 18f;
        public float Duration = 0.12f;
        public float Cooldown = 0.35f;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue dashCue;

        [Tooltip("Seconds after dash start before i-frames begin.")]
        public float InvulnerabilityDelay = 0f;

        [Tooltip("How long dash i-frames last. Independent of dash movement Duration.")]
        public float InvulnerabilityDuration = 0.12f;

        public override int Priority => 0;

        public bool IsDashing { get; private set; }

        private float timeRemaining;

        private float cooldownRemaining;

        private int dashDirection = 1;

        private bool airDashAvailable = true;

        private HealthBehaviour health;

        private IDashContactDamage dashContact;

        private bool holdsInvulnerability;

        private float invulnerabilityDelayRemaining = -1f;

        private float invulnerabilityTimeRemaining;

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);
            this.dashContact = this.GetComponent<IDashContactDamage>()
                ?? this.GetComponentInChildren<IDashContactDamage>(true);
        }

        private void OnDisable()
        {
            this.ClearInvulnerabilityWindow();
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (context.Motor.IsStableOnGround)
            {
                this.airDashAvailable = true;
            }

            if (this.cooldownRemaining > 0f)
            {
                this.cooldownRemaining = Mathf.Max(0f, this.cooldownRemaining - context.DeltaTime);
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (!this.IsDashing && context.Command.DashDown && this.cooldownRemaining <= 0f && this.CanDash(context))
            {
                this.BeginDash(context);
            }

            if (!this.IsDashing)
            {
                return;
            }

            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;
            context.FacingSign = this.dashDirection;
            velocity.x = this.dashDirection * this.DashSpeed;
            velocity.y = 0f;
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (this.IsDashing)
            {
                this.timeRemaining -= context.DeltaTime;
                if (this.timeRemaining <= 0f)
                {
                    // Keep moving through damageables until clear (or fail-safe), so we
                    // do not end the dash overlapping an enemy for KCC to resolve.
                    if (this.dashContact == null
                        || !this.dashContact.TryDeferDashEnd(context.DeltaTime))
                    {
                        this.EndDash();
                    }
                    else
                    {
                        this.timeRemaining = 0f;
                    }
                }
            }

            this.TickInvulnerability(context.DeltaTime);
        }

        private bool CanDash(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.airDashAvailable;
        }

        private void BeginDash(CharacterSimulationContext context)
        {
            this.dashDirection = ResolveDirection(context);
            this.IsDashing = true;
            this.timeRemaining = this.Duration;
            this.audioService?.Play(this.dashCue);
            this.BeginInvulnerabilityWindow();

            if (!context.Motor.IsStableOnGround)
            {
                this.airDashAvailable = false;
            }
        }

        private void EndDash()
        {
            this.IsDashing = false;
            this.cooldownRemaining = this.Cooldown;
        }

        private void BeginInvulnerabilityWindow()
        {
            this.ClearInvulnerabilityWindow();

            if (this.InvulnerabilityDuration <= 0f)
            {
                return;
            }

            this.invulnerabilityTimeRemaining = this.InvulnerabilityDuration;
            if (this.InvulnerabilityDelay <= 0f)
            {
                this.invulnerabilityDelayRemaining = -1f;
                this.GrantInvulnerability();
                return;
            }

            this.invulnerabilityDelayRemaining = this.InvulnerabilityDelay;
        }

        private void TickInvulnerability(float deltaTime)
        {
            if (this.invulnerabilityDelayRemaining >= 0f)
            {
                this.invulnerabilityDelayRemaining -= deltaTime;
                if (this.invulnerabilityDelayRemaining > 0f)
                {
                    return;
                }

                this.invulnerabilityDelayRemaining = -1f;
                this.GrantInvulnerability();
            }

            if (!this.holdsInvulnerability)
            {
                return;
            }

            this.invulnerabilityTimeRemaining -= deltaTime;
            if (this.invulnerabilityTimeRemaining <= 0f)
            {
                this.ReleaseInvulnerability();
            }
        }

        private void ClearInvulnerabilityWindow()
        {
            this.invulnerabilityDelayRemaining = -1f;
            this.invulnerabilityTimeRemaining = 0f;
            this.ReleaseInvulnerability();
        }

        private void GrantInvulnerability()
        {
            if (this.holdsInvulnerability || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddInvulnerabilitySource();
            this.holdsInvulnerability = true;
        }

        private void ReleaseInvulnerability()
        {
            if (!this.holdsInvulnerability || this.health?.Health == null)
            {
                this.holdsInvulnerability = false;
                return;
            }

            this.health.Health.RemoveInvulnerabilitySource();
            this.holdsInvulnerability = false;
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
