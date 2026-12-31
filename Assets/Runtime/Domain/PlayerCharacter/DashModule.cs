using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    public class DashModule : CharacterModule, IDashTuning
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        public float DashSpeed = 36f;
        public float Duration = 0.12f;
        public float Cooldown = 0.35f;

        [Tooltip("How long a dash press stays armed when the dash cannot start yet.")]
        public float BufferTime = 0.1f;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue dashCue;

        [Tooltip("Seconds after dash start before i-frames begin.")]
        public float InvulnerabilityDelay = 0f;

        [Tooltip("How long dash i-frames last. Covers the dash plus the afterimage fade.")]
        public float InvulnerabilityDuration = 0.32f;

        [Tooltip("Max extra dash time spent clearing out of a damageable after Duration.")]
        [SerializeField]
        private float exitClearanceFailSafe = 0.2f;

        [SerializeField]
        private LayerMask exitClearanceMask = ~0;

        [SerializeField]
        private AnimationCurve travel = new AnimationCurve();

        public override int Priority => 0;

        public bool IsDashing { get; private set; }

        public int DashSerial { get; private set; }

        public bool IsReady => !this.IsDashing && this.cooldownRemaining <= 0f;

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

        private bool dashRequested;

        private float timeSinceDashRequested;

        private int dashDirection = 1;

        private bool airDashAvailable = true;

        private HealthBehaviour health;

        private CharacterMovementController movement;

        private CapsuleCollider bodyCapsule;

        private BackstepModule backstep;

        private bool backstepResolved;

        private IHasHealth selfHealth;

        private bool holdsInvulnerability;

        private bool holdsPassThrough;

        private float invulnerabilityDelayRemaining = -1f;

        private float invulnerabilityTimeRemaining;

        private float clearanceTimeRemaining = -1f;

        private bool dashBaselinesCaptured;
        private float baselineDashSpeed;
        private float baselineDuration;
        private float baselineCooldown;
        private float baselineInvulnerabilityDuration;
        private float baselineInvulnerabilityDelay;

        float IDashTuning.DashSpeed
        {
            get => this.DashSpeed;
            set => this.DashSpeed = Mathf.Max(0f, value);
        }

        float IDashTuning.Duration
        {
            get => this.Duration;
            set => this.Duration = Mathf.Max(0f, value);
        }

        float IDashTuning.Cooldown
        {
            get => this.Cooldown;
            set => this.Cooldown = Mathf.Max(0f, value);
        }

        float IDashTuning.InvulnerabilityDuration
        {
            get => this.InvulnerabilityDuration;
            set => this.InvulnerabilityDuration = Mathf.Max(0f, value);
        }

        float IDashTuning.InvulnerabilityDelay
        {
            get => this.InvulnerabilityDelay;
            set => this.InvulnerabilityDelay = Mathf.Max(0f, value);
        }

        public void ResetTuning()
        {
            this.CaptureDashBaselines();
            if (!this.dashBaselinesCaptured)
            {
                return;
            }

            this.DashSpeed = this.baselineDashSpeed;
            this.Duration = this.baselineDuration;
            this.Cooldown = this.baselineCooldown;
            this.InvulnerabilityDuration = this.baselineInvulnerabilityDuration;
            this.InvulnerabilityDelay = this.baselineInvulnerabilityDelay;
        }

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);
            this.movement = this.GetComponent<CharacterMovementController>();
            this.bodyCapsule = this.GetComponent<CapsuleCollider>();
            this.selfHealth = this.GetComponent<IHasHealth>()
                ?? this.GetComponentInChildren<IHasHealth>(true);
            this.CaptureDashBaselines();
        }

        private void CaptureDashBaselines()
        {
            if (this.dashBaselinesCaptured)
            {
                return;
            }

            this.baselineDashSpeed = this.DashSpeed;
            this.baselineDuration = this.Duration;
            this.baselineCooldown = this.Cooldown;
            this.baselineInvulnerabilityDuration = this.InvulnerabilityDuration;
            this.baselineInvulnerabilityDelay = this.InvulnerabilityDelay;
            this.dashBaselinesCaptured = true;
        }

        private void OnDisable()
        {
            this.ClearInvulnerabilityWindow();
            this.ClearPassThrough();
            this.clearanceTimeRemaining = -1f;
            this.dashRequested = false;
            this.timeSinceDashRequested = 0f;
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

            if (!this.IsDashing)
            {
                // Clear pass-through on the frame after dash ends so the final dash
                // motor step still ignores enemies.
                this.ClearPassThrough();
                this.clearanceTimeRemaining = -1f;
            }

            this.NoteDashPress(context);
            if (this.CanBeginDash(context))
            {
                context.RequestWeaponCastCancel(WeaponCastCancel.All);
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            this.NoteDashPress(context);
            if (this.dashRequested)
            {
                this.timeSinceDashRequested += context.DeltaTime;
            }

            if (this.CanBeginDash(context))
            {
                this.BeginDash(context);
            }
            else if (this.dashRequested && this.timeSinceDashRequested > this.BufferTime)
            {
                this.dashRequested = false;
            }

            if (!this.IsDashing)
            {
                return;
            }

            context.SuppressLocomotion = true;
            context.SuppressGravity = true;
            context.LockFacing = true;
            context.FacingSign = this.dashDirection;
            velocity.y = 0f;
            velocity.z = 0f;
            velocity.x = this.DashVelocityX(context.DeltaTime);
        }

        private float DashVelocityX(float deltaTime)
        {
            if (this.Duration <= DashRootMotion.DeltaEpsilon)
            {
                return this.dashDirection * this.DashSpeed;
            }

            var elapsed = this.Duration - this.timeRemaining;
            var u0 = Mathf.Clamp01(elapsed / this.Duration);
            var u1 = Mathf.Clamp01((elapsed + deltaTime) / this.Duration);
            if (!DashRootMotion.TryCurveVelocityX(
                    this.travel,
                    u0,
                    u1,
                    deltaTime,
                    this.dashDirection,
                    this.DashSpeed,
                    this.Duration,
                    out var velocityX))
            {
                return this.dashDirection * this.DashSpeed;
            }

            return velocityX;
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
                    if (!this.TryDeferDashEnd(context.DeltaTime))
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

        private bool CanBeginDash(CharacterSimulationContext context)
        {
            if (this.IsDashing
                || !this.dashRequested
                || this.cooldownRemaining > 0f
                || !this.CanDash(context)
                || this.IsBackstepInProgress())
            {
                return false;
            }

            var rules = this.GetComponent<BoonRulesBehaviour>();
            return rules == null || !rules.IsLocked(VerbLock.Dash);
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

        private void NoteDashPress(CharacterSimulationContext context)
        {
            if (!context.Command.DashDown)
            {
                return;
            }

            this.dashRequested = true;
            this.timeSinceDashRequested = 0f;
        }

        private void BeginDash(CharacterSimulationContext context)
        {
            this.dashRequested = false;
            this.timeSinceDashRequested = 0f;
            this.dashDirection = ResolveDirection(context);
            this.IsDashing = true;
            this.DashSerial++;
            this.timeRemaining = this.Duration;
            this.clearanceTimeRemaining = -1f;
            this.audioService?.Play(this.dashCue);
            this.BeginPassThrough();
            this.BeginInvulnerabilityWindow();
            this.GetComponent<BoonRulesBehaviour>()?.OnDashStarted();

            if (!context.Motor.IsStableOnGround)
            {
                this.airDashAvailable = false;
            }
        }

        private void EndDash()
        {
            this.IsDashing = false;
            this.cooldownRemaining = this.Cooldown;
            this.clearanceTimeRemaining = -1f;
            this.GetComponent<BoonRulesBehaviour>()?.OnDashEnded();
        }

        private bool TryDeferDashEnd(float deltaTime)
        {
            if (!this.IsOverlappingForeignDamageable())
            {
                this.clearanceTimeRemaining = -1f;
                return false;
            }

            if (this.clearanceTimeRemaining < 0f)
            {
                this.clearanceTimeRemaining = Mathf.Max(0.01f, this.exitClearanceFailSafe);
            }

            this.clearanceTimeRemaining -= Mathf.Max(0f, deltaTime);
            if (this.clearanceTimeRemaining <= 0f)
            {
                this.clearanceTimeRemaining = -1f;
                return false;
            }

            return true;
        }

        private void BeginPassThrough()
        {
            if (this.movement == null || this.holdsPassThrough)
            {
                return;
            }

            this.movement.IgnoreDamageableColliders = true;
            this.holdsPassThrough = true;
        }

        private void ClearPassThrough()
        {
            if (!this.holdsPassThrough || this.movement == null)
            {
                this.holdsPassThrough = false;
                return;
            }

            this.movement.IgnoreDamageableColliders = false;
            this.holdsPassThrough = false;
        }

        private bool IsOverlappingForeignDamageable()
        {
            var count = this.OverlapBody(OverlapBuffer);
            for (var i = 0; i < count; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit == null || hit.transform.root == this.transform.root)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target == null
                    || target.Health == null
                    || target.Health.Current.Value <= 0f
                    || ReferenceEquals(target, this.selfHealth))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private int OverlapBody(Collider[] buffer)
        {
            if (this.bodyCapsule == null)
            {
                return 0;
            }

            var transform = this.bodyCapsule.transform;
            var center = transform.TransformPoint(this.bodyCapsule.center);
            var lossy = transform.lossyScale;
            var radiusScale = Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z));
            var radius = this.bodyCapsule.radius * radiusScale;
            var height = Mathf.Max(
                this.bodyCapsule.height * Mathf.Abs(lossy.y),
                radius * 2f);
            var axis = this.bodyCapsule.direction switch
            {
                0 => transform.right,
                2 => transform.forward,
                _ => transform.up,
            };
            var half = axis * ((height * 0.5f) - radius);
            return Physics.OverlapCapsuleNonAlloc(
                center - half,
                center + half,
                radius,
                buffer,
                this.exitClearanceMask,
                QueryTriggerInteraction.Ignore);
        }

        private float EffectiveInvulnerabilityDuration()
        {
            if (this.InvulnerabilityDuration <= 0f)
            {
                return 0f;
            }

            var afterimage = this.GetComponent<DashAfterimage>();
            if (afterimage == null)
            {
                return this.InvulnerabilityDuration;
            }

            return Mathf.Max(this.InvulnerabilityDuration, this.Duration + afterimage.FadeDuration);
        }

        private void BeginInvulnerabilityWindow()
        {
            this.ClearInvulnerabilityWindow();

            var window = this.EffectiveInvulnerabilityDuration();
            if (window <= 0f)
            {
                return;
            }

            this.invulnerabilityTimeRemaining = window;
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
