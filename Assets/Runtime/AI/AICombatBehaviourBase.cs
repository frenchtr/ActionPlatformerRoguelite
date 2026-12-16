using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Shared lifecycle, phase scaling, telegraph/feedback coordination, and cleanup
    /// for all telegraphed modular combat verb components.
    /// Implements the shared pre-impact defense window (timed block + parry) and
    /// <see cref="AttackDeflectedSignal"/> for APR-146 riposte arming.
    /// </summary>
    public abstract class AICombatBehaviourBase : AIVerbBase, IAIBehaviour, IDamageSource, IParryableAttack
    {
        private static readonly List<IParryableAttack> ActiveParryables = new();

        [Header("Shared Combat Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        protected AICommandBridge commandBridge;

        [SerializeField]
        protected AIMotionModule motionModule;

        [SerializeField]
        protected PlayerTargetSensor targetSensor;

        [SerializeField]
        protected ArenaBoundsSensor arenaBoundsSensor;

        [SerializeField]
        protected CombatPhaseProfile phaseProfile;

        [SerializeField]
        protected AttackTelegraphVisual telegraphVisual;

        [SerializeField]
        protected AttackActiveFeedback attackFeedback;

        [SerializeField]
        protected HealthBehaviour selfHealth;

        [Header("Shared Combat Timing & Filtering")]
        [SerializeField]
        protected float minTelegraphDuration = 0.25f;

        [SerializeField]
        protected float trackingLockWindow = 0.25f;

        [Tooltip("Late-telegraph window used for parry and timed block. Ends at impact.")]
        [SerializeField]
        protected float preImpactDefenseWindow = 0.35f;

        [SerializeField]
        protected LayerMask hitMask = ~0;

        [Header("Parry / Deflect")]
        [Tooltip("When true, Attack during the late-telegraph window can deflect this attack.")]
        [SerializeField]
        protected bool isParryable = true;

        [SerializeField]
        private ParryWindowIndicator parryWindowIndicator;

        protected readonly TelegraphAttackScheduler scheduler = new();
        protected readonly HashSet<int> hitTargetsThisSwing = new();
        private readonly AttackTimeline timeline;

        /// <summary>
        /// Primary attack indicator for the current attack (typed indicator from the host pool).
        /// </summary>
        protected IAttackIndicator ActiveAttackIndicator
        {
            get => this.timeline.ActiveAttackIndicator;
            set => this.timeline.ActiveAttackIndicator = value;
        }

        /// <summary>
        /// Clock host for this verb. Shells assign shape, indicator, motion, and delivery onto it.
        /// </summary>
        protected AttackTimeline Timeline => this.timeline;

        public int ActiveDamageZoneCount => this.timeline.ActiveDamageZoneCount;

        public bool TryCopyActiveDamageZone(int index, out Vector3 center, out Vector3 size)
        {
            return this.timeline.TryCopyActiveDamageZone(index, out center, out size);
        }

        protected AICombatBehaviourBase()
        {
            this.facingPolicy = VerbFacingPolicy.FacePlayerTarget;
            this.timeline = new AttackTimeline(this.scheduler, this.hitTargetsThisSwing);
            this.BindTimelineHost(this.timeline.Host);
        }

        private void BindTimelineHost(AttackTimelineHost host)
        {
            host.IsParryable = () => this.isParryable;
            host.MinTelegraphDuration = () => this.minTelegraphDuration;
            host.TrackingLockWindow = () => this.trackingLockWindow;
            host.PreImpactDefenseWindow = () => this.preImpactDefenseWindow;
            host.HideTelegraphOnActiveEnter = () => this.HideTelegraphOnActiveEnter;
            host.IndicatorGrowthOrigin = () => this.IndicatorGrowthOrigin;
            host.MoveId = () => this.MoveId;
            host.Source = () => this;
            host.WorldPosition = () => this.transform.position;
            host.Bus = () => this.Bus;
            host.TelegraphVisual = () => this.telegraphVisual;
            host.AttackFeedback = () => this.attackFeedback;
            host.ParryWindowIndicator = () => this.parryWindowIndicator;
            host.Parryable = () => this;
            host.ParryableRegistry = ActiveParryables;
            host.StopLocomotion = () => this.commandBridge?.Stop();
            host.CancelExternalMotion = () =>
            {
                this.motionModule?.CancelMotion();
                this.commandBridge?.Stop();
            };
        }

        /// <summary>
        /// Live telegraphed attacks registered for parry queries (optional registry used by tests).
        /// Runtime parry discovery prefers overlap via <c>ParryModule</c>.
        /// </summary>
        public static IReadOnlyList<IParryableAttack> ActiveParryableAttacks => ActiveParryables;

        protected virtual void Reset()
        {
            this.facingPolicy = VerbFacingPolicy.FacePlayerTarget;
        }

        public override bool IsRunning => this.scheduler.IsBusy;

        /// <summary>
        /// Raises swing or dash for the shared animator. Idle verbs contribute nothing.
        /// </summary>
        public void ContributeActionPose(ref bool isSwinging, ref bool isDashing, ref SwingTiming timing)
        {
            if (!this.isActiveAndEnabled || !this.IsRunning)
            {
                return;
            }

            AiCharacterPose.Apply(
                this.MoveId,
                this.scheduler.Phase,
                this.scheduler.Remaining,
                this.scheduler.RecoveryDuration,
                ref isSwinging,
                ref isDashing,
                ref timing);
        }

        public virtual bool CanRun => this.isActiveAndEnabled && !this.IsRunning && !this.IsDead();

        public override bool CanActivate => this.CanRun;

        public override bool TryBegin() => this.Begin();

        /// <inheritdoc />
        public bool IsInPreImpactDefenseWindow => this.scheduler.IsInPreImpactDefenseWindow;

        /// <inheritdoc />
        public float RemainingPreImpactDefenseWindow => this.scheduler.RemainingPreImpactDefenseWindow;

        /// <inheritdoc />
        public bool IsParryWindowOpen =>
            this.isParryable && this.IsInPreImpactDefenseWindow && this.IsRunning;

        /// <inheritdoc />
        public Vector3 WorldPosition => this.transform.position;

        /// <summary>
        /// Move identity for telegraph/impact audio and feedback.
        /// </summary>
        protected abstract CombatMoveId MoveId { get; }

        CombatMoveId IParryableAttack.MoveId => this.MoveId;

        /// <summary>
        /// When true, the telegraph flashes and hides as the attack becomes Active.
        /// </summary>
        protected virtual bool HideTelegraphOnActiveEnter => true;

        /// <summary>
        /// Side of the outer hitbox the inner fill grows from (attack source).
        /// Directional verbs override this from facing; AoE defaults to Center.
        /// </summary>
        protected virtual AttackIndicatorOrigin IndicatorGrowthOrigin => AttackIndicatorOrigin.Center;

        private ISignalBus Bus => this.signalBus != null
            ? this.signalBus
            : ApplicationManager.Instance?.Service?.SignalBus;

        protected float TempoScale
        {
            get
            {
                var tempo = this.phaseProfile != null ? this.phaseProfile.TempoScale : 1f;
                var chill = this.GetComponent<ChillMark>();
                if (chill != null && chill.Active)
                {
                    tempo *= chill.Scale;
                }

                return tempo;
            }
        }

        private RunThreatScale threatScale;

        private bool threatScaleChecked;

        protected float DamageScale
        {
            get
            {
                var phase = this.phaseProfile != null ? this.phaseProfile.DamageScale : 1f;
                if (!this.threatScaleChecked)
                {
                    this.threatScale = this.GetComponent<RunThreatScale>();
                    this.threatScaleChecked = true;
                }

                var threat = this.threatScale != null ? this.threatScale.DamageMultiplier : 1f;
                return phase * threat * EncounterDamageScale.Of(this);
            }
        }

        /// <summary>
        /// Damage one connecting hit of this verb would deal, after phase and encounter scales.
        /// Verbs that do not deal damage stay at 0.
        /// </summary>
        public virtual float PotentialDamage => 0f;

        protected int FacingSign => this.commandBridge != null ? this.commandBridge.FacingSign : 1;

        /// <summary>
        /// Sign the blow travels on X. +1 strikes toward world +X (a hit from the left).
        /// </summary>
        public virtual int StrikeFacingSign => this.FacingSign >= 0 ? 1 : -1;

        protected Transform PlayerTarget => this.targetSensor != null ? this.targetSensor.PlayerTarget : null;

        protected virtual void Awake()
        {
            if (this.commandBridge == null)
            {
                this.commandBridge = this.GetComponent<AICommandBridge>();
            }

            if (this.motionModule == null)
            {
                this.motionModule = this.GetComponent<AIMotionModule>();
            }

            if (this.targetSensor == null)
            {
                this.targetSensor = this.GetComponent<PlayerTargetSensor>();
            }

            if (this.arenaBoundsSensor == null)
            {
                this.arenaBoundsSensor = this.GetComponent<ArenaBoundsSensor>();
            }

            if (this.phaseProfile == null)
            {
                this.phaseProfile = this.GetComponent<CombatPhaseProfile>();
            }

            if (this.telegraphVisual == null)
            {
                this.telegraphVisual = this.GetComponent<AttackTelegraphVisual>();
            }

            if (this.attackFeedback == null)
            {
                this.attackFeedback = this.GetComponent<AttackActiveFeedback>();
            }

            if (this.selfHealth == null)
            {
                this.selfHealth = this.GetComponent<HealthBehaviour>();
            }

            if (this.parryWindowIndicator == null)
            {
                this.parryWindowIndicator = this.GetComponent<ParryWindowIndicator>()
                    ?? this.GetComponentInChildren<ParryWindowIndicator>(true);
            }
        }

        protected virtual void OnDisable()
        {
            if (this.IsRunning)
            {
                this.Cancel();
            }

            this.timeline.EnsureUnregistered();
        }

        protected virtual void Update()
        {
            this.Tick(Time.deltaTime);
        }

        /// <summary>
        /// Advances the telegraphed attack lifecycle. Public for EditMode tests.
        /// </summary>
        public void Tick(float deltaTime)
        {
            this.timeline.Tick(deltaTime);
        }

        public abstract bool Begin();

        public override void Cancel()
        {
            this.timeline.Cancel();
        }

        /// <inheritdoc />
        public bool TryDeflect(Component parrier)
        {
            if (!this.IsParryWindowOpen)
            {
                return false;
            }

            var moveId = this.MoveId;
            var worldPosition = this.transform.position;
            this.Cancel();

            var signal = new AttackDeflectedSignal
            {
                Parrier = parrier,
                AttackSource = this,
                MoveId = moveId,
                WorldPosition = worldPosition,
            };
            this.Bus?.Publish(signal);
            this.timeline.Host.OnDeflected(signal);
            return true;
        }

        protected void BeginScheduledAttack(float telegraphDuration, float activeDuration, float recoveryDuration)
        {
            this.timeline.BeginScheduledAttack(telegraphDuration, activeDuration, recoveryDuration);
        }

        protected void ShowTelegraph(Vector3 worldCenter, Vector3 size)
        {
            this.timeline.ShowTelegraph(worldCenter, size);
        }

        protected void UpdateTelegraphLayout(Vector3 worldCenter, Vector3 size)
        {
            this.timeline.UpdateTelegraphLayout(worldCenter, size);
        }

        protected AttackSpace ReadAttackSpace()
        {
            var target = this.PlayerTarget;
            var space = new AttackSpace
            {
                BodyPosition = this.transform.position,
                FacingSign = this.FacingSign,
                HasTarget = target != null,
                TargetPosition = target != null ? target.position : this.transform.position,
            };

            if (target != null)
            {
                var targetMovement = target.GetComponent<CharacterMovementController>()
                    ?? target.GetComponentInParent<CharacterMovementController>(true);
                if (targetMovement != null)
                {
                    space.HasTargetFacing = true;
                    space.TargetFacingSign = targetMovement.FacingSign;
                }
            }

            if (this.arenaBoundsSensor != null)
            {
                space.HasArena = true;
                space.ArenaMinX = this.arenaBoundsSensor.ArenaMinX;
                space.ArenaMaxX = this.arenaBoundsSensor.ArenaMaxX;
                space.ArenaEdgeMargin = this.arenaBoundsSensor.ArenaEdgeMargin;
            }

            return space;
        }

        protected bool FaceTarget()
        {
            var target = this.PlayerTarget;
            if (target == null)
            {
                return false;
            }

            var prev = this.FacingSign;
            this.commandBridge?.FaceTarget(target);
            return this.FacingSign != prev;
        }

        protected int ApplyDamageBox(Vector3 center, Vector3 size, float damage)
        {
            return HitboxUtility.ApplyBoxDamage(
                this,
                this.transform.root,
                center,
                size,
                damage,
                this.hitMask,
                this.hitTargetsThisSwing);
        }

        private bool IsDead()
        {
            var health = this.selfHealth != null ? this.selfHealth.Health : null;
            return health != null && health.Current.Value <= 0f;
        }
    }
}
