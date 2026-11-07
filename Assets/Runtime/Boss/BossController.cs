using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Drives the three readable boss patterns via <see cref="BossBrain"/> + <see cref="BossAttackScheduler"/>.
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
        private float telegraphDuration = 0.75f;

        [SerializeField]
        private float slashActiveDuration = 0.2f;

        [SerializeField]
        private float slamActiveDuration = 0.25f;

        [SerializeField]
        private float chargeActiveDuration = 0.45f;

        [SerializeField]
        private float recoveryDuration = 0.35f;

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

        [SerializeField]
        private float chargeSpeed = 16f;

        [SerializeField]
        private float chargeDistance = 14f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [Header("Facing / refs")]
        [SerializeField]
        private Transform facingVisual;

        [SerializeField]
        private BossTelegraph telegraph;

        [SerializeField]
        private Transform player;

        [SerializeField]
        private HealthBehaviour selfHealth;

        [SerializeField]
        private KillableBehaviour killable;

        private BossBrain brain;
        private BossAttackScheduler scheduler;
        private BossAttackKind currentAttack;
        private readonly HashSet<int> hitThisSwing = new();
        private int facingSign = 1;
        private Vector3 slamCenter;
        private Vector3 chargeStart;
        private Vector3 chargeEnd;
        private float chargeElapsed;

        public BossAttackPhase Phase => this.scheduler?.Phase ?? BossAttackPhase.Idle;

        public BossAttackKind CurrentAttack => this.currentAttack;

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

            this.brain = new BossBrain(this.gapBetweenAttacks, this.initialDelay);
            this.scheduler = new BossAttackScheduler();
        }

        private void Start()
        {
            if (this.player == null)
            {
                var playerGo = GameObject.Find("PlayerCharacter");
                if (playerGo != null)
                {
                    this.player = playerGo.transform;
                }
            }
        }

        private void Update()
        {
            if (this.killable != null && this.killable.IsKilled)
            {
                this.telegraph?.Hide();
                return;
            }

            var dt = Time.deltaTime;
            this.scheduler.Tick(dt);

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
                    this.chargeEnd = this.chargeStart + (Vector3.right * this.facingSign * this.chargeDistance);
                    this.chargeElapsed = 0f;
                }
            }

            if (this.scheduler.Phase == BossAttackPhase.Active)
            {
                this.ApplyActiveAttack(dt);
            }

            if (this.scheduler.JustEnteredRecovery || this.scheduler.JustCompleted)
            {
                this.telegraph?.Hide();
            }

            this.brain.Tick(dt, this.scheduler.IsBusy);
            if (this.brain.PendingAttack.HasValue)
            {
                this.BeginAttack(this.brain.PendingAttack.Value);
            }
        }

        private void BeginAttack(BossAttackKind kind)
        {
            this.currentAttack = kind;
            this.UpdateFacingTowardPlayer();

            var active = kind switch
            {
                BossAttackKind.Slash => this.slashActiveDuration,
                BossAttackKind.Slam => this.slamActiveDuration,
                BossAttackKind.Charge => this.chargeActiveDuration,
                _ => this.slashActiveDuration,
            };

            if (kind == BossAttackKind.Slam)
            {
                var x = this.player != null ? this.player.position.x : this.transform.position.x;
                this.slamCenter = new Vector3(x, this.slamHeight, this.transform.position.z);
            }

            this.scheduler.Begin(this.telegraphDuration, active, this.recoveryDuration);
            Debug.Log($"[BossController] Begin {kind} facing={this.facingSign}", this);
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
                    this.telegraph.Show(center, this.slashHitboxSize);
                    break;
                }
                case BossAttackKind.Slam:
                    this.telegraph.Show(this.slamCenter, this.slamHitboxSize);
                    break;
                case BossAttackKind.Charge:
                {
                    var mid = this.transform.position
                        + (Vector3.right * this.facingSign * (this.chargeDistance * 0.5f))
                        + this.chargeHitboxOffset;
                    var size = new Vector3(this.chargeDistance, this.chargeHitboxSize.y, this.chargeHitboxSize.z);
                    this.telegraph.Show(mid, size);
                    break;
                }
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
                        this.slashDamage);
                    break;
                case BossAttackKind.Slam:
                    this.ApplyHits(this.slamCenter, this.slamHitboxSize, this.slamDamage);
                    break;
                case BossAttackKind.Charge:
                    this.chargeElapsed += deltaTime;
                    var t = Mathf.Clamp01(this.chargeElapsed / Mathf.Max(0.01f, this.chargeActiveDuration));
                    this.transform.position = Vector3.Lerp(this.chargeStart, this.chargeEnd, t);
                    this.ApplyHits(
                        this.transform.position + this.chargeHitboxOffset,
                        this.chargeHitboxSize,
                        this.chargeDamage);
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
