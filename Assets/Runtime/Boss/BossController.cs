using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;
using UnityEngine.Serialization;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Owns boss combat timing, hitboxes, and feedback. Attack selection is driven by
    /// Unity Behavior (<see cref="BeginAttack"/>) when a BehaviorGraphAgent is present.
    /// Requesting <see cref="BossAttackKind.Auto"/> lets the boss pick the best move for the
    /// situation reported by its <see cref="BossSensor"/>. A chosen attack expands into one or
    /// more steps (see <see cref="BossAttackPlan"/>) that run back to back through the attack
    /// scheduler. Health-based <see cref="BossPhase"/>s set the pacing of the whole fight.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class BossController : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [Header("Timing")]
        [Tooltip("Base rest between attacks. Scaled by the active phase's rest scale.")]
        [SerializeField]
        private float gapBetweenAttacks = 1f;

        [Tooltip("Floor for any telegraph so fast phases stay readable.")]
        [SerializeField]
        private float minTelegraphDuration = 0.22f;

        [SerializeField]
        private float initialDelay = 1.5f;

        [SerializeField]
        private float slashTelegraphDuration = 0.55f;

        [SerializeField]
        private float slamTelegraphDuration = 0.9f;

        [SerializeField]
        private float chargeTelegraphDuration = 1f;

        [SerializeField]
        private float slashActiveDuration = 0.2f;

        [SerializeField]
        private float slamActiveDuration = 0.25f;

        [SerializeField]
        private float slashRecoveryDuration = 0.35f;

        [SerializeField]
        private float slamRecoveryDuration = 0.6f;

        [SerializeField]
        private float chargeRecoveryDuration = 0.8f;

        [Tooltip("Telegraphs follow the player until this many seconds remain, then lock.")]
        [FormerlySerializedAs("slamTrackingLockWindow")]
        [SerializeField]
        private float trackingLockWindow = 0.25f;

        [Header("Damage")]
        [SerializeField]
        private float slashDamage = 15f;

        [SerializeField]
        private float slamDamage = 20f;

        [SerializeField]
        private float chargeDamage = 18f;

        [Header("Hitboxes")]
        [SerializeField]
        private Vector3 slashHitboxSize = new(2f, 1.6f, 1.2f);

        [SerializeField]
        private Vector3 slashHitboxOffset = new(1.2f, 1f, 0f);

        [SerializeField]
        private Vector3 slamHitboxSize = new(3.5f, 1.2f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        [SerializeField]
        private Vector3 chargeHitboxSize = new(2.2f, 1.8f, 1.2f);

        [SerializeField]
        private Vector3 chargeHitboxOffset = new(0f, 1f, 0f);

        [Tooltip("Charge active time is chargeDistance / chargeSpeed.")]
        [SerializeField]
        private float chargeSpeed = 24f;

        [SerializeField]
        private float chargeDistance = 14f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [Header("Combo slash")]
        [Tooltip("Each swipe of a multi-slash steps toward the player by up to this distance.")]
        [SerializeField]
        private float comboLungeDistance = 1.5f;

        [Header("Slam barrage")]
        [SerializeField]
        private float barrageTelegraphDuration = 1.3f;

        [SerializeField]
        private float barrageActiveDuration = 0.35f;

        [SerializeField]
        private float barrageRecoveryDuration = 0.9f;

        [SerializeField]
        private float barrageDamage = 18f;

        [SerializeField]
        private Vector3 barrageZoneSize = new(2.6f, 1.2f, 1.5f);

        [Header("Warp")]
        [SerializeField]
        private float warpTelegraphDuration = 0.6f;

        [SerializeField]
        private float warpActiveDuration = 0.1f;

        [SerializeField]
        private float warpRecoveryDuration = 0.15f;

        [Tooltip("The boss reappears this far past the player, on the side away from where it started.")]
        [SerializeField]
        private float warpBehindOffset = 2.2f;

        [SerializeField]
        private Vector3 warpMarkerSize = new(1.4f, 2.2f, 1.2f);

        [Header("Jump slam")]
        [SerializeField]
        private float jumpTelegraphDuration = 0.9f;

        [SerializeField]
        private float jumpAirDuration = 0.55f;

        [SerializeField]
        private float jumpRecoveryDuration = 0.9f;

        [SerializeField]
        private float jumpHeight = 3.5f;

        [SerializeField]
        private float jumpDamage = 22f;

        [SerializeField]
        private Vector3 jumpLandingSize = new(5f, 1.4f, 1.5f);

        [Header("Beam")]
        [SerializeField]
        private float beamTelegraphDuration = 1.1f;

        [SerializeField]
        private float beamActiveDuration = 0.35f;

        [SerializeField]
        private float beamRecoveryDuration = 0.7f;

        [SerializeField]
        private float beamDamage = 16f;

        [Tooltip("Height of the beam centerline above the boss's feet. Low enough that the player must jump it.")]
        [SerializeField]
        private float beamHeight = 0.9f;

        [SerializeField]
        private float beamThickness = 1f;

        [SerializeField]
        private float beamDepth = 1.2f;

        [Header("AI")]
        [Tooltip("Scorers used when the boss chooses its own attack. Empty uses the boss defaults.")]
        [SerializeField]
        private List<BossMoveProfile> moves = BossMoveProfile.CreateBossDefaults();

        [Tooltip("Health-based stages in descending threshold order. Empty uses the boss defaults.")]
        [SerializeField]
        private List<BossPhase> phases = BossPhase.CreateBossDefaults();

        [Header("Facing / refs")]
        [SerializeField]
        private Transform facingVisual;

        [SerializeField]
        private BossTelegraph telegraph;

        [SerializeField]
        private BossAttackFeedback attackFeedback;

        [SerializeField]
        private BossSensor sensor;

        [SerializeField]
        private HealthBehaviour selfHealth;

        [SerializeField]
        private KillableBehaviour killable;

        [Header("Legacy brain (fallback when no Behavior agent)")]
        [SerializeField]
        private bool useLegacyBrainFallback = true;

        private readonly HashSet<int> hitThisSwing = new();
        private readonly Queue<BossAttackStep> pendingSteps = new();
        private BossBrain brain;
        private BossAttackScheduler scheduler;
        private BossAttackKind currentAttack;
        private BossAttackStep currentStep;
        private int facingSign = 1;
        private Vector3 slamCenter;
        private Vector3 zoneSize;
        private Vector3 chargeStart;
        private Vector3 chargeEnd;
        private float chargeElapsed;
        private float currentChargeDistance;
        private float currentChargeDuration;
        private float currentDamageScale = 1f;
        private int phaseIndex;
        private BossPhase activePhase;
        private float restRemaining;
        private float[] barrageXs = new float[0];
        private float warpDestinationX;
        private Vector3 lungeStart;
        private Vector3 lungeEnd;
        private float lungeElapsed;
        private Vector3 jumpStart;
        private float jumpElapsed;
        private BossAttackSelector selector;
        private bool behaviorDriven;

        public BossAttackPhase Phase => this.scheduler?.Phase ?? BossAttackPhase.Idle;

        public BossAttackKind CurrentAttack => this.currentAttack;

        public bool IsBusy => this.scheduler != null && this.scheduler.IsBusy;

        /// <summary>
        /// True while the boss is catching its breath between attacks.
        /// </summary>
        public bool IsResting => this.restRemaining > 0f;

        public bool CanBeginAttack => !this.IsBusy && !this.IsResting;

        public int PhaseIndex => this.phaseIndex;

        public BossPhase ActivePhase => this.activePhase;

        public BossSensor Sensor
        {
            get
            {
                if (this.sensor == null)
                {
                    this.sensor = this.GetComponent<BossSensor>();
                    if (this.sensor == null)
                    {
                        this.sensor = this.gameObject.AddComponent<BossSensor>();
                    }
                }

                return this.sensor;
            }
        }

        public event Action<int> PhaseChanged;

        public float GapBetweenAttacks => this.gapBetweenAttacks;

        public float InitialDelay => this.initialDelay;

        private void Awake()
        {
            if (this.selfHealth == null)
            {
                this.selfHealth = this.GetComponent<HealthBehaviour>();
            }

            if (this.killable == null)
            {
                this.killable = this.GetComponent<KillableBehaviour>();
            }

            if (this.facingVisual == null)
            {
                var gfx = this.transform.Find("GFX");
                this.facingVisual = gfx != null ? gfx : this.transform;
            }

            if (this.attackFeedback == null)
            {
                this.attackFeedback = this.GetComponent<BossAttackFeedback>();
            }

            if (this.phases == null || this.phases.Count == 0)
            {
                this.phases = BossPhase.CreateBossDefaults();
            }

            this.brain = new BossBrain(0f, 0f);
            this.scheduler = new BossAttackScheduler();
            this.selector = new BossAttackSelector(this.moves);
            this.restRemaining = Mathf.Max(0f, this.initialDelay);
            this.phaseIndex = this.ResolvePhaseIndex();
            this.activePhase = this.phases[this.phaseIndex];
            this.currentChargeDistance = this.chargeDistance;
            this.currentChargeDuration = this.chargeDistance / Mathf.Max(0.01f, this.chargeSpeed);
            this.behaviorDriven = this.GetComponent("BehaviorGraphAgent") != null;
        }

        /// <summary>
        /// Injects the player transform. Prefer SerializeField wiring or encounter-activator injection over scene search.
        /// </summary>
        public void SetPlayer(Transform playerRoot)
        {
            this.Sensor.SetPlayer(playerRoot);
        }

        private void Start()
        {
            // Re-check after all Awakes; BehaviorGraphAgent may be added in the same frame.
            this.behaviorDriven = this.GetComponent("BehaviorGraphAgent") != null;
        }

        private void Update()
        {
            if (this.killable != null && this.killable.IsKilled)
            {
                this.pendingSteps.Clear();
                this.telegraph?.Hide();
                this.attackFeedback?.HideActive();
                return;
            }

            var dt = Time.deltaTime;
            this.scheduler.Tick(dt);
            this.UpdatePhase();
            if (this.restRemaining > 0f && !this.scheduler.IsBusy)
            {
                this.restRemaining = Mathf.Max(0f, this.restRemaining - dt);
            }

            this.TrackPlayerDuringTelegraph();

            // Edge flags are produced inside Tick; read them after it returns.
            if (this.scheduler.JustEnteredTelegraph)
            {
                this.ShowTelegraphForCurrent();
            }

            if (this.scheduler.JustEnteredActive)
            {
                this.telegraph?.Hide();
                this.hitThisSwing.Clear();
                this.ShowActiveFeedback();
                this.BeginActiveSetup();
            }

            if (this.scheduler.Phase == BossAttackPhase.Active)
            {
                this.ApplyActiveAttack(dt);
            }

            if (this.scheduler.JustEnteredRecovery && this.currentAttack == BossAttackKind.JumpSlam)
            {
                this.ResolveJumpLanding();
            }

            if (this.scheduler.JustEnteredRecovery || this.scheduler.JustCompleted)
            {
                this.telegraph?.Hide();
                this.attackFeedback?.HideActive();
            }

            if (this.scheduler.JustCompleted)
            {
                if (this.pendingSteps.Count > 0)
                {
                    this.StartStep(this.pendingSteps.Dequeue());
                }
                else
                {
                    this.restRemaining = this.gapBetweenAttacks * this.activePhase.RestScale;
                }
            }

            if (this.behaviorDriven || !this.useLegacyBrainFallback)
            {
                return;
            }

            this.brain.Tick(dt, !this.CanBeginAttack);
            if (this.brain.PendingAttack.HasValue)
            {
                this.BeginAttack(this.brain.PendingAttack.Value);
            }
        }

        /// <summary>
        /// Starts a telegraphed attack. Called by Behavior graph actions (or legacy brain).
        /// </summary>
        public bool BeginAttack(BossAttackKind requested)
        {
            if (this.scheduler.IsBusy)
            {
                return false;
            }

            this.UpdatePhase();
            var phase = this.activePhase;
            this.currentDamageScale = phase.DamageScale;
            this.currentChargeDistance = this.chargeDistance * phase.ChargeDistanceScale;
            this.currentChargeDuration = this.currentChargeDistance / Mathf.Max(0.01f, this.chargeSpeed);
            this.Sensor.RefreshArena();

            var kind = requested == BossAttackKind.Auto ? this.ChooseAttack() : requested;
            this.selector.Record(kind);
            this.restRemaining = 0f;

            var steps = BossAttackPlan.Build(kind, phase);
            this.pendingSteps.Clear();
            for (var i = 1; i < steps.Length; i++)
            {
                this.pendingSteps.Enqueue(steps[i]);
            }

            this.StartStep(steps[0]);
            Debug.Log($"[BossController] Begin {kind} (requested {requested}) phase={phase.Name} steps={steps.Length} {this.DescribeSituation()}", this);
            return true;
        }

        /// <summary>
        /// Senses the current situation and returns the most effective move without starting it.
        /// </summary>
        public BossAttackKind ChooseAttack()
        {
            var situation = this.Sensor.Sense(this.phaseIndex);
            return this.selector.Choose(in situation);
        }

        public BossSituation Sense()
        {
            return this.Sensor.Sense(this.phaseIndex);
        }

        private string DescribeSituation()
        {
            var s = this.Sensor.Sense(this.phaseIndex);
            return $"player={s.HasPlayer} dist={s.HorizontalDistance:F1} dy={s.VerticalOffset:F1} hp={s.HealthRatio:P0}";
        }

        private void StartStep(BossAttackStep step)
        {
            this.currentStep = step;
            this.currentAttack = step.Kind;
            this.UpdateFacingTowardPlayer();

            var tempo = this.activePhase.TempoScale;
            var target = this.ResolvePlayer();
            var playerX = target != null ? target.position.x : this.transform.position.x;

            float telegraphDuration;
            float active;
            float recovery;
            switch (step.Kind)
            {
                case BossAttackKind.Slam:
                    telegraphDuration = this.slamTelegraphDuration;
                    active = this.slamActiveDuration;
                    recovery = this.slamRecoveryDuration;
                    this.zoneSize = this.slamHitboxSize;
                    this.slamCenter = this.SlamCenterAt(playerX);
                    break;
                case BossAttackKind.Charge:
                    telegraphDuration = this.chargeTelegraphDuration;
                    active = this.currentChargeDuration;
                    recovery = this.chargeRecoveryDuration;
                    break;
                case BossAttackKind.SlamBarrage:
                    telegraphDuration = this.barrageTelegraphDuration;
                    active = this.barrageActiveDuration;
                    recovery = this.barrageRecoveryDuration;
                    this.zoneSize = this.barrageZoneSize;
                    this.barrageXs = BossBarrageLayout.Build(
                        this.Sensor.ArenaMinX,
                        this.Sensor.ArenaMaxX,
                        this.activePhase.BarrageZones,
                        playerX,
                        () => UnityEngine.Random.value);
                    break;
                case BossAttackKind.Warp:
                    telegraphDuration = this.warpTelegraphDuration;
                    active = this.warpActiveDuration;
                    recovery = this.warpRecoveryDuration;
                    this.warpDestinationX = this.ComputeWarpDestinationX();
                    break;
                case BossAttackKind.JumpSlam:
                    telegraphDuration = this.jumpTelegraphDuration;
                    active = this.jumpAirDuration;
                    recovery = this.jumpRecoveryDuration;
                    this.zoneSize = this.jumpLandingSize;
                    this.slamCenter = this.SlamCenterAt(playerX);
                    break;
                case BossAttackKind.Beam:
                    telegraphDuration = this.beamTelegraphDuration;
                    active = this.beamActiveDuration;
                    recovery = this.beamRecoveryDuration;
                    break;
                default:
                    telegraphDuration = this.slashTelegraphDuration;
                    active = this.slashActiveDuration;
                    recovery = this.slashRecoveryDuration;
                    break;
            }

            this.scheduler.Begin(
                Mathf.Max(this.minTelegraphDuration, telegraphDuration * step.TelegraphScale * tempo),
                active,
                recovery * step.RecoveryScale * tempo);
            // Behavior may call BeginAttack after Update; show immediately so the
            // JustEnteredTelegraph edge is not lost on the next scheduler.Tick clear.
            this.ShowTelegraphForCurrent();
        }

        private int ResolvePhaseIndex()
        {
            if (this.selfHealth == null || this.selfHealth.Health == null)
            {
                return 0;
            }

            return BossPhaseTuning.IndexFor(
                this.selfHealth.Health.Current.Value,
                this.selfHealth.Health.Maximum.Value,
                this.phases);
        }

        private void UpdatePhase()
        {
            var index = this.ResolvePhaseIndex();
            if (index == this.phaseIndex && this.activePhase != null)
            {
                return;
            }

            this.phaseIndex = index;
            this.activePhase = this.phases[index];
            Debug.Log($"[BossController] Phase {index}: {this.activePhase.Name}", this);
            this.PhaseChanged?.Invoke(index);
        }

        private Transform ResolvePlayer()
        {
            return this.Sensor.Player;
        }

        private Vector3 SlamCenterAt(float x)
        {
            return new Vector3(x, this.slamHeight, this.transform.position.z);
        }

        private Vector3 BarrageCenter(int index)
        {
            return new Vector3(this.barrageXs[index], this.slamHeight, this.transform.position.z);
        }

        private Vector3 WarpMarkerCenter()
        {
            return new Vector3(
                this.warpDestinationX,
                this.transform.position.y + (this.warpMarkerSize.y * 0.5f),
                this.transform.position.z);
        }

        private Vector3 BeamSize()
        {
            var wallX = this.facingSign > 0 ? this.Sensor.ArenaMaxX : this.Sensor.ArenaMinX;
            var length = Mathf.Abs(wallX - this.transform.position.x) + this.Sensor.ArenaEdgeMargin;
            return new Vector3(Mathf.Max(4f, length), this.beamThickness, this.beamDepth);
        }

        private Vector3 BeamCenter()
        {
            return this.transform.position
                + (Vector3.right * this.facingSign * (this.BeamSize().x * 0.5f))
                + (Vector3.up * this.beamHeight);
        }

        private float ComputeWarpDestinationX()
        {
            var target = this.ResolvePlayer();
            var x = this.transform.position.x;
            if (target == null)
            {
                return x;
            }

            var direction = target.position.x >= x ? 1f : -1f;
            return Mathf.Clamp(target.position.x + (direction * this.warpBehindOffset), this.Sensor.ArenaMinX, this.Sensor.ArenaMaxX);
        }

        private void TrackPlayerDuringTelegraph()
        {
            if (this.scheduler.Phase != BossAttackPhase.Telegraph
                || this.scheduler.Remaining <= this.trackingLockWindow)
            {
                return;
            }

            var target = this.ResolvePlayer();
            if (target == null)
            {
                return;
            }

            switch (this.currentAttack)
            {
                case BossAttackKind.Slash:
                case BossAttackKind.Charge:
                case BossAttackKind.Beam:
                    if (this.UpdateFacingTowardPlayer())
                    {
                        this.ShowTelegraphForCurrent();
                    }

                    break;
                case BossAttackKind.Slam:
                case BossAttackKind.JumpSlam:
                    this.slamCenter = this.SlamCenterAt(target.position.x);
                    this.telegraph?.MoveTo(this.slamCenter);
                    break;
                case BossAttackKind.SlamBarrage:
                    this.barrageXs[0] = Mathf.Clamp(target.position.x, this.Sensor.ArenaMinX, this.Sensor.ArenaMaxX);
                    this.telegraph?.MoveTo(this.BarrageCenter(0));
                    break;
                case BossAttackKind.Warp:
                    this.warpDestinationX = this.ComputeWarpDestinationX();
                    this.telegraph?.MoveTo(this.WarpMarkerCenter());
                    break;
            }
        }

        private void ShowTelegraphForCurrent()
        {
            if (this.telegraph == null)
            {
                return;
            }

            switch (this.currentAttack)
            {
                case BossAttackKind.Slash:
                {
                    var center = this.transform.position
                        + (Vector3.up * this.slashHitboxOffset.y)
                        + (Vector3.right * this.facingSign * this.slashHitboxOffset.x);
                    this.telegraph.Show(center, this.slashHitboxSize, BossAttackKind.Slash);
                    break;
                }
                case BossAttackKind.Slam:
                    this.telegraph.Show(this.slamCenter, this.zoneSize, BossAttackKind.Slam);
                    break;
                case BossAttackKind.JumpSlam:
                    this.telegraph.Show(this.slamCenter, this.zoneSize, BossAttackKind.JumpSlam);
                    break;
                case BossAttackKind.Charge:
                {
                    var mid = this.transform.position
                        + (Vector3.right * this.facingSign * (this.currentChargeDistance * 0.5f))
                        + this.chargeHitboxOffset;
                    var size = new Vector3(this.currentChargeDistance, this.chargeHitboxSize.y, this.chargeHitboxSize.z);
                    this.telegraph.Show(mid, size, BossAttackKind.Charge);
                    break;
                }
                case BossAttackKind.SlamBarrage:
                {
                    this.telegraph.Show(this.BarrageCenter(0), this.zoneSize, BossAttackKind.SlamBarrage);
                    var color = this.telegraph.GetColor(BossAttackKind.SlamBarrage);
                    for (var i = 1; i < this.barrageXs.Length; i++)
                    {
                        this.telegraph.ShowExtra(i - 1, this.BarrageCenter(i), this.zoneSize, color);
                    }

                    break;
                }
                case BossAttackKind.Warp:
                    this.telegraph.Show(this.WarpMarkerCenter(), this.warpMarkerSize, BossAttackKind.Warp);
                    break;
                case BossAttackKind.Beam:
                    this.telegraph.Show(this.BeamCenter(), this.BeamSize(), BossAttackKind.Beam);
                    break;
            }
        }

        private void ShowActiveFeedback()
        {
            if (this.attackFeedback == null)
            {
                return;
            }

            switch (this.currentAttack)
            {
                case BossAttackKind.Slash:
                {
                    var center = this.transform.position
                        + (Vector3.up * this.slashHitboxOffset.y)
                        + (Vector3.right * this.facingSign * this.slashHitboxOffset.x);
                    this.attackFeedback.ShowActive(center, this.slashHitboxSize, BossAttackKind.Slash);
                    break;
                }
                case BossAttackKind.Slam:
                    this.attackFeedback.ShowActive(this.slamCenter, this.zoneSize, BossAttackKind.Slam);
                    break;
                case BossAttackKind.Charge:
                    this.attackFeedback.ShowActive(
                        this.transform.position + this.chargeHitboxOffset,
                        this.chargeHitboxSize,
                        BossAttackKind.Charge);
                    break;
                case BossAttackKind.SlamBarrage:
                {
                    this.attackFeedback.ShowActive(this.BarrageCenter(0), this.zoneSize, BossAttackKind.SlamBarrage);
                    if (this.telegraph != null)
                    {
                        var color = Color.Lerp(this.telegraph.GetColor(BossAttackKind.SlamBarrage), Color.white, 0.5f);
                        color.a = 0.9f;
                        for (var i = 1; i < this.barrageXs.Length; i++)
                        {
                            this.telegraph.ShowExtra(i - 1, this.BarrageCenter(i), this.zoneSize, color);
                        }
                    }

                    break;
                }
                case BossAttackKind.Warp:
                {
                    var ghostCenter = this.transform.position + (Vector3.up * (this.warpMarkerSize.y * 0.5f));
                    this.attackFeedback.ShowActive(ghostCenter, this.warpMarkerSize, BossAttackKind.Warp);
                    this.attackFeedback.TickChargeTrail(ghostCenter, this.warpMarkerSize);
                    break;
                }
                case BossAttackKind.Beam:
                    this.attackFeedback.ShowActive(this.BeamCenter(), this.BeamSize(), BossAttackKind.Beam);
                    break;
            }
        }

        private void BeginActiveSetup()
        {
            switch (this.currentAttack)
            {
                case BossAttackKind.Charge:
                    this.chargeStart = this.transform.position;
                    this.chargeEnd = this.chargeStart + (Vector3.right * this.facingSign * this.currentChargeDistance);
                    this.chargeElapsed = 0f;
                    break;
                case BossAttackKind.Slash:
                    if (this.currentStep.Lunge)
                    {
                        var target = this.ResolvePlayer();
                        var gap = target != null ? Mathf.Abs(target.position.x - this.transform.position.x) - 1.2f : 0f;
                        var distance = Mathf.Clamp(gap, 0f, this.comboLungeDistance);
                        this.lungeStart = this.transform.position;
                        this.lungeEnd = this.lungeStart + (Vector3.right * this.facingSign * distance);
                        this.lungeElapsed = 0f;
                    }

                    break;
                case BossAttackKind.Warp:
                    this.transform.position = new Vector3(
                        this.warpDestinationX,
                        this.transform.position.y,
                        this.transform.position.z);
                    this.UpdateFacingTowardPlayer();
                    break;
                case BossAttackKind.JumpSlam:
                    this.jumpStart = this.transform.position;
                    this.jumpElapsed = 0f;
                    break;
            }
        }

        private void ApplyActiveAttack(float deltaTime)
        {
            switch (this.currentAttack)
            {
                case BossAttackKind.Slash:
                    if (this.currentStep.Lunge)
                    {
                        this.lungeElapsed += deltaTime;
                        var lungeT = Mathf.Clamp01(this.lungeElapsed / Mathf.Max(0.01f, this.slashActiveDuration));
                        this.transform.position = Vector3.Lerp(this.lungeStart, this.lungeEnd, lungeT);
                    }

                    this.ApplyHits(
                        this.transform.position
                        + (Vector3.up * this.slashHitboxOffset.y)
                        + (Vector3.right * this.facingSign * this.slashHitboxOffset.x),
                        this.slashHitboxSize,
                        this.slashDamage * this.currentDamageScale);
                    break;
                case BossAttackKind.Slam:
                    this.ApplyHits(this.slamCenter, this.zoneSize, this.slamDamage * this.currentDamageScale);
                    break;
                case BossAttackKind.Charge:
                    this.chargeElapsed += deltaTime;
                    var t = Mathf.Clamp01(this.chargeElapsed / Mathf.Max(0.01f, this.currentChargeDuration));
                    this.transform.position = Vector3.Lerp(this.chargeStart, this.chargeEnd, t);
                    var chargeCenter = this.transform.position + this.chargeHitboxOffset;
                    this.ApplyHits(chargeCenter, this.chargeHitboxSize, this.chargeDamage * this.currentDamageScale);
                    this.attackFeedback?.TickChargeTrail(chargeCenter, this.chargeHitboxSize);
                    break;
                case BossAttackKind.SlamBarrage:
                    for (var i = 0; i < this.barrageXs.Length; i++)
                    {
                        this.ApplyHits(this.BarrageCenter(i), this.zoneSize, this.barrageDamage * this.currentDamageScale);
                    }

                    break;
                case BossAttackKind.JumpSlam:
                    this.jumpElapsed += deltaTime;
                    var jumpT = Mathf.Clamp01(this.jumpElapsed / Mathf.Max(0.01f, this.jumpAirDuration));
                    this.transform.position = new Vector3(
                        Mathf.Lerp(this.jumpStart.x, this.slamCenter.x, Mathf.SmoothStep(0f, 1f, jumpT)),
                        this.jumpStart.y + (Mathf.Sin(jumpT * Mathf.PI) * this.jumpHeight),
                        this.jumpStart.z);
                    break;
                case BossAttackKind.Beam:
                    this.ApplyHits(this.BeamCenter(), this.BeamSize(), this.beamDamage * this.currentDamageScale);
                    break;
            }
        }

        private void ResolveJumpLanding()
        {
            this.transform.position = new Vector3(this.slamCenter.x, this.jumpStart.y, this.jumpStart.z);
            this.hitThisSwing.Clear();
            this.ApplyHits(this.slamCenter, this.zoneSize, this.jumpDamage * this.currentDamageScale);
            this.attackFeedback?.ShowActive(this.slamCenter, this.zoneSize, BossAttackKind.JumpSlam);
        }

        private void ApplyHits(Vector3 center, Vector3 size, float damage)
        {
            var halfExtents = size * 0.5f;
            var hitCount = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target == null || ReferenceEquals(target, this.selfHealth))
                {
                    continue;
                }

                if (hit.GetComponentInParent<EnemyDeath>() != null)
                {
                    continue;
                }

                var id = target.GetHashCode();
                if (!this.hitThisSwing.Add(id))
                {
                    continue;
                }

                target.Health.TakeDamage(this, damage, null);
            }
        }

        private bool UpdateFacingTowardPlayer()
        {
            var target = this.ResolvePlayer();
            if (target == null)
            {
                return false;
            }

            var delta = target.position.x - this.transform.position.x;
            var newSign = delta < 0f ? -1 : 1;
            var changed = newSign != this.facingSign;
            this.facingSign = newSign;
            if (this.facingVisual != null)
            {
                var scale = this.facingVisual.localScale;
                scale.x = Mathf.Abs(scale.x) * this.facingSign;
                this.facingVisual.localScale = scale;
            }

            return changed;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.35f);
            Gizmos.DrawCube(
                this.transform.position
                + (Vector3.up * this.slashHitboxOffset.y)
                + (Vector3.right * this.slashHitboxOffset.x),
                this.slashHitboxSize);
        }
    }
}
