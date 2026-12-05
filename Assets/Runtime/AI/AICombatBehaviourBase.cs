using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Shared lifecycle, phase scaling, telegraph/feedback coordination, and cleanup
    /// for all telegraphed modular combat verb components.
    /// </summary>
    public abstract class AICombatBehaviourBase : AIVerbBase, IAIBehaviour, IDamageSource, IParryableAttack
    {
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

        [Tooltip("Late-telegraph window used for parry (and timed block). Ends at impact.")]
        [SerializeField]
        protected float preImpactDefenseWindow = 0.2f;

        [SerializeField]
        protected LayerMask hitMask = ~0;

        protected readonly TelegraphAttackScheduler scheduler = new();
        protected readonly HashSet<int> hitTargetsThisSwing = new();

        protected AICombatBehaviourBase()
        {
            this.facingPolicy = VerbFacingPolicy.FacePlayerTarget;
        }

        protected virtual void Reset()
        {
            this.facingPolicy = VerbFacingPolicy.FacePlayerTarget;
        }

        public override bool IsRunning => this.scheduler.IsBusy;

        public virtual bool CanRun => this.isActiveAndEnabled && !this.IsRunning && !this.IsDead();

        public override bool CanActivate => this.CanRun;

        public override bool TryBegin() => this.Begin();

        /// <inheritdoc />
        public bool IsInPreImpactDefenseWindow => this.scheduler.IsInPreImpactDefenseWindow;

        /// <inheritdoc />
        public float RemainingPreImpactDefenseWindow => this.scheduler.RemainingPreImpactDefenseWindow;

        /// <inheritdoc />
        public bool IsParryWindowOpen => this.IsInPreImpactDefenseWindow && this.IsRunning;

        /// <inheritdoc />
        public Vector3 WorldPosition => this.transform.position;

        /// <summary>
        /// Move identity for telegraph/impact audio and feedback.
        /// </summary>
        protected abstract CombatMoveId MoveId { get; }

        CombatMoveId IParryableAttack.MoveId => this.MoveId;

        private ISignalBus Bus => this.signalBus != null
            ? this.signalBus
            : ApplicationManager.Instance?.Service?.SignalBus;

        protected float TempoScale => this.phaseProfile != null ? this.phaseProfile.TempoScale : 1f;

        protected float DamageScale => this.phaseProfile != null ? this.phaseProfile.DamageScale : 1f;

        protected int FacingSign => this.commandBridge != null ? this.commandBridge.FacingSign : 1;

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
        }

        protected virtual void OnDisable()
        {
            if (this.IsRunning)
            {
                this.Cancel();
            }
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
            if (!this.scheduler.IsBusy)
            {
                return;
            }

            this.scheduler.Tick(deltaTime);

            if (this.scheduler.Phase == AttackExecutionPhase.Telegraph)
            {
                this.OnTelegraphTick(deltaTime, this.scheduler.Remaining > this.trackingLockWindow);
            }

            if (this.scheduler.JustEnteredActive)
            {
                this.telegraphVisual?.Hide();
                this.hitTargetsThisSwing.Clear();
                this.PublishAttackPhase(AttackExecutionPhase.Active);
                this.OnActiveEnter();
            }

            if (this.scheduler.Phase == AttackExecutionPhase.Active)
            {
                this.OnActiveTick(deltaTime);
            }

            if (this.scheduler.JustEnteredRecovery)
            {
                this.attackFeedback?.HideActive();
                this.OnRecoveryEnter();
            }

            if (this.scheduler.JustCompleted)
            {
                this.telegraphVisual?.Hide();
                this.attackFeedback?.HideActive();
                this.OnCompleted();
            }
        }

        public abstract bool Begin();

        public override void Cancel()
        {
            this.scheduler.Cancel();
            this.hitTargetsThisSwing.Clear();
            this.telegraphVisual?.Hide();
            this.attackFeedback?.HideActive();
            this.motionModule?.CancelMotion();
            this.commandBridge?.Stop();
            this.OnCancelled();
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
            this.OnDeflected(signal);
            return true;
        }

        /// <summary>
        /// Hook for subclasses / listeners after a successful deflect (APR-146 may also
        /// subscribe to <see cref="AttackDeflectedSignal"/> on the signal bus).
        /// </summary>
        protected virtual void OnDeflected(AttackDeflectedSignal signal)
        {
        }

        protected void BeginScheduledAttack(float telegraphDuration, float activeDuration, float recoveryDuration)
        {
            this.commandBridge?.Stop();
            this.hitTargetsThisSwing.Clear();
            this.scheduler.Begin(
                Mathf.Max(this.minTelegraphDuration, telegraphDuration),
                Mathf.Max(0.01f, activeDuration),
                Mathf.Max(0f, recoveryDuration),
                Mathf.Max(0f, this.preImpactDefenseWindow));
            this.PublishAttackPhase(AttackExecutionPhase.Telegraph);
        }

        private void PublishAttackPhase(AttackExecutionPhase phase)
        {
            this.Bus?.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = this.MoveId,
                Phase = phase,
                WorldPosition = this.transform.position,
            });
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

        protected virtual void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
        }

        protected virtual void OnActiveEnter()
        {
        }

        protected virtual void OnActiveTick(float deltaTime)
        {
        }

        protected virtual void OnRecoveryEnter()
        {
        }

        protected virtual void OnCompleted()
        {
        }

        protected virtual void OnCancelled()
        {
        }

        private bool IsDead()
        {
            var health = this.selfHealth != null ? this.selfHealth.Health : null;
            return health != null && health.Current.Value <= 0f;
        }
    }
}
