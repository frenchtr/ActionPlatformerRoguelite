using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Owns boss combat timing, hitboxes, and feedback. Attack selection is driven by
    /// Unity Behavior (<see cref="BeginAttack"/>) when a BehaviorGraphAgent is present.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class BossController : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [Header("Timing")]
        [SerializeField]
        private float gapBetweenAttacks = 1.25f;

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

        [Tooltip("The slam marker follows the player until this many seconds remain in its telegraph, then locks.")]
        [SerializeField]
        private float slamTrackingLockWindow = 0.25f;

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

        [Header("Variation")]
        [Tooltip("Remap the requested attack so the pattern is not a fixed cycle.")]
        [SerializeField]
        private bool varyAttacks;

        [Tooltip("Phase two starts at or below this health ratio. Zero disables phase two.")]
        [SerializeField]
        private float phaseTwoHealthRatio = 0.5f;

        [Tooltip("Multiplier applied to telegraph and recovery durations in phase two.")]
        [SerializeField]
        private float phaseTwoTempoScale = 0.8f;

        [SerializeField]
        private float phaseTwoDamageScale = 1.1f;

        [SerializeField]
        private float phaseTwoChargeDistanceScale = 1.2f;

        [Header("Facing / refs")]
        [SerializeField]
        private Transform facingVisual;

        [SerializeField]
        private BossTelegraph telegraph;

        [SerializeField]
        private BossAttackFeedback attackFeedback;

        [SerializeField]
        private Transform player;

        [SerializeField]
        private HealthBehaviour selfHealth;

        [SerializeField]
        private KillableBehaviour killable;

        [Header("Legacy brain (fallback when no Behavior agent)")]
        [SerializeField]
        private bool useLegacyBrainFallback = true;

        private BossBrain brain;
        private BossAttackScheduler scheduler;
        private BossAttackKind currentAttack;
        private readonly HashSet<int> hitThisSwing = new();
        private int facingSign = 1;
        private Vector3 slamCenter;
        private Vector3 chargeStart;
        private Vector3 chargeEnd;
        private float chargeElapsed;
        private float currentChargeDistance;
        private float currentChargeDuration;
        private float currentDamageScale = 1f;
        private BossAttackVariation variation;
        private bool behaviorDriven;

        public BossAttackPhase Phase => this.scheduler?.Phase ?? BossAttackPhase.Idle;

        public BossAttackKind CurrentAttack => this.currentAttack;

        public bool IsBusy => this.scheduler != null && this.scheduler.IsBusy;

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

            this.brain = new BossBrain(this.gapBetweenAttacks, this.initialDelay);
            this.scheduler = new BossAttackScheduler();
            this.variation = new BossAttackVariation();
            this.currentChargeDistance = this.chargeDistance;
            this.currentChargeDuration = this.chargeDistance / Mathf.Max(0.01f, this.chargeSpeed);
            this.behaviorDriven = this.GetComponent("BehaviorGraphAgent") != null;
        }

        /// <summary>
        /// Injects the player transform. Prefer SerializeField wiring or encounter-activator injection over scene search.
        /// </summary>
        public void SetPlayer(Transform playerRoot)
        {
            if (playerRoot != null)
            {
                this.player = playerRoot;
            }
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
                this.telegraph?.Hide();
                this.attackFeedback?.HideActive();
                return;
            }

            var dt = Time.deltaTime;
            this.scheduler.Tick(dt);

            this.TrackSlamTarget();

            // Edge flags are produced inside Tick; read them after it returns.
            if (this.scheduler.JustEnteredTelegraph)
            {
                this.ShowTelegraphForCurrent();
            }

            if (this.scheduler.JustEnteredActive)
            {
                this.telegraph?.Hide();
                this.hitThisSwing.Clear();
                if (this.currentAttack == BossAttackKind.Charge)
                {
                    this.chargeStart = this.transform.position;
                    this.chargeEnd = this.chargeStart + (Vector3.right * this.facingSign * this.currentChargeDistance);
                    this.chargeElapsed = 0f;
                }

                this.ShowActiveFeedback();
            }

            if (this.scheduler.Phase == BossAttackPhase.Active)
            {
                this.ApplyActiveAttack(dt);
            }

            if (this.scheduler.JustEnteredRecovery || this.scheduler.JustCompleted)
            {
                this.telegraph?.Hide();
                this.attackFeedback?.HideActive();
            }

            if (this.behaviorDriven || !this.useLegacyBrainFallback)
            {
                return;
            }

            this.brain.Tick(dt, this.scheduler.IsBusy);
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

            var phaseTwo = this.IsPhaseTwo();
            var kind = this.varyAttacks ? this.variation.Resolve(requested, phaseTwo) : requested;
            var tempo = phaseTwo ? this.phaseTwoTempoScale : 1f;
            this.currentDamageScale = phaseTwo ? this.phaseTwoDamageScale : 1f;
            this.currentChargeDistance = this.chargeDistance * (phaseTwo ? this.phaseTwoChargeDistanceScale : 1f);
            this.currentChargeDuration = this.currentChargeDistance / Mathf.Max(0.01f, this.chargeSpeed);

            this.currentAttack = kind;
            this.UpdateFacingTowardPlayer();

            float telegraphDuration;
            float active;
            float recovery;
            switch (kind)
            {
                case BossAttackKind.Slam:
                    telegraphDuration = this.slamTelegraphDuration;
                    active = this.slamActiveDuration;
                    recovery = this.slamRecoveryDuration;
                    break;
                case BossAttackKind.Charge:
                    telegraphDuration = this.chargeTelegraphDuration;
                    active = this.currentChargeDuration;
                    recovery = this.chargeRecoveryDuration;
                    break;
                default:
                    telegraphDuration = this.slashTelegraphDuration;
                    active = this.slashActiveDuration;
                    recovery = this.slashRecoveryDuration;
                    break;
            }

            if (kind == BossAttackKind.Slam)
            {
                this.slamCenter = this.SlamCenterForPlayer();
            }

            this.scheduler.Begin(telegraphDuration * tempo, active, recovery * tempo);
            // Behavior may call BeginAttack after Update; show immediately so the
            // JustEnteredTelegraph edge is not lost on the next scheduler.Tick clear.
            this.ShowTelegraphForCurrent();
            Debug.Log($"[BossController] Begin {kind} (requested {requested}) phaseTwo={phaseTwo} facing={this.facingSign}", this);
            return true;
        }

        private bool IsPhaseTwo()
        {
            if (this.selfHealth == null || this.selfHealth.Health == null)
            {
                return false;
            }

            return BossPhaseTuning.IsPhaseTwo(
                this.selfHealth.Health.Current.Value,
                this.selfHealth.Health.Maximum.Value,
                this.phaseTwoHealthRatio);
        }

        private Vector3 SlamCenterForPlayer()
        {
            var x = this.player != null ? this.player.position.x : this.transform.position.x;
            return new Vector3(x, this.slamHeight, this.transform.position.z);
        }

        private void TrackSlamTarget()
        {
            if (this.currentAttack != BossAttackKind.Slam
                || this.scheduler.Phase != BossAttackPhase.Telegraph
                || this.player == null
                || this.scheduler.Remaining <= this.slamTrackingLockWindow)
            {
                return;
            }

            this.slamCenter = this.SlamCenterForPlayer();
            this.telegraph?.MoveTo(this.slamCenter);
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
                    this.telegraph.Show(this.slamCenter, this.slamHitboxSize, BossAttackKind.Slam);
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
                    this.attackFeedback.ShowActive(this.slamCenter, this.slamHitboxSize, BossAttackKind.Slam);
                    break;
                case BossAttackKind.Charge:
                    this.attackFeedback.ShowActive(
                        this.transform.position + this.chargeHitboxOffset,
                        this.chargeHitboxSize,
                        BossAttackKind.Charge);
                    break;
            }
        }

        private void ApplyActiveAttack(float deltaTime)
        {
            switch (this.currentAttack)
            {
                case BossAttackKind.Slash:
                    this.ApplyHits(
                        this.transform.position
                        + (Vector3.up * this.slashHitboxOffset.y)
                        + (Vector3.right * this.facingSign * this.slashHitboxOffset.x),
                        this.slashHitboxSize,
                        this.slashDamage * this.currentDamageScale);
                    break;
                case BossAttackKind.Slam:
                    this.ApplyHits(this.slamCenter, this.slamHitboxSize, this.slamDamage * this.currentDamageScale);
                    break;
                case BossAttackKind.Charge:
                    this.chargeElapsed += deltaTime;
                    var t = Mathf.Clamp01(this.chargeElapsed / Mathf.Max(0.01f, this.currentChargeDuration));
                    this.transform.position = Vector3.Lerp(this.chargeStart, this.chargeEnd, t);
                    var chargeCenter = this.transform.position + this.chargeHitboxOffset;
                    this.ApplyHits(chargeCenter, this.chargeHitboxSize, this.chargeDamage * this.currentDamageScale);
                    this.attackFeedback?.TickChargeTrail(chargeCenter, this.chargeHitboxSize);
                    break;
            }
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

        private void UpdateFacingTowardPlayer()
        {
            if (this.player == null)
            {
                return;
            }

            var delta = this.player.position.x - this.transform.position.x;
            this.facingSign = delta < 0f ? -1 : 1;
            if (this.facingVisual != null)
            {
                var scale = this.facingVisual.localScale;
                scale.x = Mathf.Abs(scale.x) * this.facingSign;
                this.facingVisual.localScale = scale;
            }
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
