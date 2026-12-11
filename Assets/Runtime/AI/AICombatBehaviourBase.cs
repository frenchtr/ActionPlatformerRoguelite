using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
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
        private bool registeredAsParryable;

        /// <summary>
        /// Primary attack indicator for the current attack (typed indicator from the host pool).
        /// </summary>
        protected IAttackIndicator ActiveAttackIndicator { get; set; }

        private Vector3 shownDamageCenter;
        private Vector3 shownDamageSize;
        private bool hasShownDamageZone;

        public virtual int ActiveDamageZoneCount => this.HasLiveDamageZone ? 1 : 0;

        public virtual bool TryCopyActiveDamageZone(int index, out Vector3 center, out Vector3 size)
        {
            if (index != 0 || !this.HasLiveDamageZone)
            {
                center = default;
                size = default;
                return false;
            }

            center = this.shownDamageCenter;
            size = this.shownDamageSize;
            return true;
        }

        private bool HasLiveDamageZone =>
            this.hasShownDamageZone
            && (this.scheduler.Phase == AttackExecutionPhase.Telegraph
                || this.scheduler.Phase == AttackExecutionPhase.Active);

        protected AICombatBehaviourBase()
        {
            this.facingPolicy = VerbFacingPolicy.FacePlayerTarget;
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
        /// LeapSlam overrides this so the landing marker stays visible through flight.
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

        protected float TempoScale => this.phaseProfile != null ? this.phaseProfile.TempoScale : 1f;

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

            this.UnregisterParryable();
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
                this.UpdateParryWindowIndicator();
            }

            if (this.scheduler.JustEnteredActive)
            {
                this.UnregisterParryable();
                this.parryWindowIndicator?.Hide();
                if (this.HideTelegraphOnActiveEnter)
                {
                    this.telegraphVisual?.PlayImpactAndHide();
                    this.ActiveAttackIndicator = null;
                }
                else
                {
                    this.telegraphVisual?.HoldAtFullSize();
                }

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
                this.hasShownDamageZone = false;
                this.attackFeedback?.HideActive();
                this.OnRecoveryEnter();
            }

            if (this.scheduler.JustCompleted)
            {
                this.hasShownDamageZone = false;
                this.UnregisterParryable();
                this.parryWindowIndicator?.Hide();
                this.telegraphVisual?.HideAll();
                this.ActiveAttackIndicator = null;
                this.attackFeedback?.HideActive();
                this.OnCompleted();
            }
        }

        public abstract bool Begin();

        public override void Cancel()
        {
            this.hasShownDamageZone = false;
            this.UnregisterParryable();
            this.parryWindowIndicator?.Hide();
            this.scheduler.Cancel();
            this.hitTargetsThisSwing.Clear();
            this.telegraphVisual?.HideAll();
            this.ActiveAttackIndicator = null;
            this.attackFeedback?.HideActive();
            this.motionModule?.CancelMotion();
            this.commandBridge?.Stop();
            this.OnCancelled();
        }

        private void UpdateParryWindowIndicator()
        {
            if (this.parryWindowIndicator == null)
            {
                return;
            }

            if (!this.isParryable || !this.scheduler.IsInPreImpactDefenseWindow)
            {
                this.parryWindowIndicator.Hide();
                return;
            }

            this.parryWindowIndicator.Show(
                this.scheduler.RemainingPreImpactDefenseWindow,
                this.preImpactDefenseWindow);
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
        /// Hook for subclasses after a successful deflect.
        /// APR-146 also arms riposte via <see cref="AttackDeflectedSignal"/> on the signal bus.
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
            this.RegisterParryable();
            this.PublishAttackPhase(AttackExecutionPhase.Telegraph);
        }

        private void RegisterParryable()
        {
            if (!this.isParryable || this.registeredAsParryable)
            {
                return;
            }

            ActiveParryables.Add(this);
            this.registeredAsParryable = true;
        }

        private void UnregisterParryable()
        {
            if (!this.registeredAsParryable)
            {
                return;
            }

            ActiveParryables.Remove(this);
            this.registeredAsParryable = false;
        }

        protected void RememberDamageZone(Vector3 center, Vector3 size)
        {
            this.shownDamageCenter = center;
            this.shownDamageSize = size;
            this.hasShownDamageZone = true;
        }

        protected void MoveShownDamageZone(Vector3 center)
        {
            this.shownDamageCenter = center;
            this.ActiveAttackIndicator?.MoveTo(center);
        }

        protected void ShowTelegraph(Vector3 worldCenter, Vector3 size)
        {
            this.RememberDamageZone(worldCenter, size);
            if (this.telegraphVisual == null)
            {
                this.ActiveAttackIndicator = null;
                return;
            }

            if (this.ActiveAttackIndicator == null || !this.ActiveAttackIndicator.IsShowing)
            {
                this.ActiveAttackIndicator = this.telegraphVisual.Acquire(this.MoveId);
            }

            this.ActiveAttackIndicator.Show(
                worldCenter,
                size,
                this.scheduler.TelegraphDuration,
                this.IndicatorGrowthOrigin);
        }

        protected void UpdateTelegraphLayout(Vector3 worldCenter, Vector3 size)
        {
            this.RememberDamageZone(worldCenter, size);
            if (this.ActiveAttackIndicator != null && this.ActiveAttackIndicator.IsShowing)
            {
                // Show while already visible preserves progress and can retarget growth origin on face flips.
                this.ActiveAttackIndicator.Show(
                    worldCenter,
                    size,
                    this.scheduler.TelegraphDuration,
                    this.IndicatorGrowthOrigin);
            }
            else
            {
                this.ShowTelegraph(worldCenter, size);
            }
        }

        private void PublishAttackPhase(AttackExecutionPhase phase)
        {
            this.Bus?.Publish(new EnemyAttackPhaseSignal
            {
                MoveId = this.MoveId,
                Phase = phase,
                WorldPosition = this.transform.position,
                Source = this,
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
