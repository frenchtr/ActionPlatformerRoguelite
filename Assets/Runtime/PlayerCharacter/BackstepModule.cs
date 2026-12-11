using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class BackstepModule : CharacterModule, IBackstepTuning
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        public float BackstepSpeed = 14f;
        public float Duration = 0.08f;
        public float Cooldown = 0.45f;

        public const float FollowUpWindow = 0.2f;
        public const float LungeSpeed = 12f;
        public const float LungeSeconds = 0.16f;

        private float baselineCooldown = 0.45f;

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

        [Tooltip("Seconds after backstep start before i-frames begin.")]
        public float InvulnerabilityDelay = 0f;

        [Tooltip("How long backstep i-frames last. Independent of backstep movement Duration.")]
        public float InvulnerabilityDuration = 0.08f;

        [Tooltip("Max extra backstep time spent clearing out of a damageable after Duration.")]
        [SerializeField]
        private float exitClearanceFailSafe = 0.2f;

        [SerializeField]
        private LayerMask exitClearanceMask = ~0;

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

        private HealthBehaviour health;

        private CharacterMovementController movement;

        private CapsuleCollider bodyCapsule;

        private IHasHealth selfHealth;

        private DashModule dash;

        private PlungeModule plunge;

        private bool plungeResolved;

        private bool dashResolved;

        private bool holdsInvulnerability;

        private bool holdsPassThrough;

        private float invulnerabilityDelayRemaining = -1f;

        private float invulnerabilityTimeRemaining;

        private float clearanceTimeRemaining = -1f;

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);
            this.movement = this.GetComponent<CharacterMovementController>();
            this.bodyCapsule = this.GetComponent<CapsuleCollider>();
            this.selfHealth = this.GetComponent<IHasHealth>()
                ?? this.GetComponentInChildren<IHasHealth>(true);
            this.baselineCooldown = this.Cooldown;
        }

        private void OnDisable()
        {
            this.ClearInvulnerabilityWindow();
            this.ClearPassThrough();
            this.clearanceTimeRemaining = -1f;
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

            if (!this.IsBackstepping)
            {
                // Clear pass-through on the frame after the hop ends so the final
                // motor step still ignores enemies.
                this.ClearPassThrough();
                this.clearanceTimeRemaining = -1f;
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
                && !this.IsDashInProgress()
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
            if (this.IsBackstepping)
            {
                this.timeRemaining -= context.DeltaTime;
                if (this.timeRemaining <= 0f)
                {
                    if (!this.TryDeferBackstepEnd(context.DeltaTime))
                    {
                        this.EndBackstep();
                    }
                    else
                    {
                        this.timeRemaining = 0f;
                    }
                }
            }

            this.TickInvulnerability(context.DeltaTime);
        }

        private bool CanBackstep(CharacterSimulationContext context)
        {
            return context.Motor.IsStableOnGround || this.airBackstepAvailable;
        }

        private bool IsDashInProgress()
        {
            if (!this.dashResolved)
            {
                this.dash = this.GetComponent<DashModule>();
                this.dashResolved = true;
            }

            return this.dash != null && this.dash.isActiveAndEnabled && this.dash.IsDashing;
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
            this.clearanceTimeRemaining = -1f;
            this.audioService?.Play(this.backstepCue);
            this.BeginPassThrough();
            this.BeginInvulnerabilityWindow();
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
            this.clearanceTimeRemaining = -1f;
            this.followUpRemaining = FollowUpWindow;
        }

        private bool TryDeferBackstepEnd(float deltaTime)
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
    }
}
