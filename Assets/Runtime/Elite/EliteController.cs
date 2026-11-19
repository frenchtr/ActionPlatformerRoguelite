using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// Elite spotlight combat: one telegraphed slash on a timer (reuses boss scheduler/telegraph).
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class EliteController : MonoBehaviour, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [Header("Timing")]
        [SerializeField]
        private float gapBetweenAttacks = 1.75f;

        [SerializeField]
        private float initialDelay = 1.25f;

        [SerializeField]
        private float telegraphDuration = 0.7f;

        [SerializeField]
        private float slashActiveDuration = 0.2f;

        [SerializeField]
        private float recoveryDuration = 0.35f;

        [Header("Damage")]
        [SerializeField]
        private float slashDamage = 12f;

        [Header("Hitboxes")]
        [SerializeField]
        private Vector3 slashHitboxSize = new(2f, 1.6f, 1.2f);

        [SerializeField]
        private Vector3 slashHitboxOffset = new(1.2f, 1f, 0f);

        [SerializeField]
        private LayerMask hitMask = ~0;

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

        private BossAttackScheduler scheduler;
        private readonly HashSet<int> hitThisSwing = new();
        private int facingSign = 1;
        private float gapRemaining;
        private bool hasStarted;

        public BossAttackPhase Phase => this.scheduler?.Phase ?? BossAttackPhase.Idle;

        public bool IsBusy => this.scheduler != null && this.scheduler.IsBusy;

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

            this.scheduler = new BossAttackScheduler();
            this.gapRemaining = this.initialDelay;
        }

        /// <summary>
        /// Injects the player transform. Prefer SerializeField wiring or encounter-director injection over scene search.
        /// </summary>
        public void SetPlayer(Transform playerRoot)
        {
            if (playerRoot != null)
            {
                this.player = playerRoot;
            }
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

            if (this.scheduler.JustEnteredTelegraph)
            {
                this.ShowTelegraph();
            }

            if (this.scheduler.JustEnteredActive)
            {
                this.telegraph?.Hide();
                this.hitThisSwing.Clear();
                this.ShowActiveFeedback();
            }

            if (this.scheduler.Phase == BossAttackPhase.Active)
            {
                this.ApplySlashHits();
            }

            if (this.scheduler.JustEnteredRecovery || this.scheduler.JustCompleted)
            {
                this.telegraph?.Hide();
                this.attackFeedback?.HideActive();
            }

            if (this.scheduler.JustCompleted)
            {
                this.gapRemaining = this.gapBetweenAttacks;
            }

            if (this.scheduler.IsBusy)
            {
                return;
            }

            this.gapRemaining -= dt;
            if (this.gapRemaining > 0f)
            {
                return;
            }

            this.BeginSlash();
        }

        public bool BeginSlash()
        {
            if (this.scheduler.IsBusy)
            {
                return false;
            }

            this.hasStarted = true;
            this.UpdateFacingTowardPlayer();
            this.scheduler.Begin(this.telegraphDuration, this.slashActiveDuration, this.recoveryDuration);
            this.ShowTelegraph();
            Debug.Log($"[EliteController] Begin Slash facing={this.facingSign}", this);
            return true;
        }

        private void ShowTelegraph()
        {
            if (this.telegraph == null)
            {
                return;
            }

            var center = this.transform.position
                + (Vector3.up * this.slashHitboxOffset.y)
                + (Vector3.right * this.facingSign * this.slashHitboxOffset.x);
            this.telegraph.Show(center, this.slashHitboxSize, BossAttackKind.Slash);
        }

        private void ShowActiveFeedback()
        {
            if (this.attackFeedback == null)
            {
                return;
            }

            var center = this.transform.position
                + (Vector3.up * this.slashHitboxOffset.y)
                + (Vector3.right * this.facingSign * this.slashHitboxOffset.x);
            this.attackFeedback.ShowActive(center, this.slashHitboxSize, BossAttackKind.Slash);
        }

        private void ApplySlashHits()
        {
            var center = this.transform.position
                + (Vector3.up * this.slashHitboxOffset.y)
                + (Vector3.right * this.facingSign * this.slashHitboxOffset.x);
            var halfExtents = this.slashHitboxSize * 0.5f;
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

                target.Health.TakeDamage(this, this.slashDamage, null);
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
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.35f);
            Gizmos.DrawCube(
                this.transform.position
                + (Vector3.up * this.slashHitboxOffset.y)
                + (Vector3.right * this.slashHitboxOffset.x),
                this.slashHitboxSize);
        }
    }
}
