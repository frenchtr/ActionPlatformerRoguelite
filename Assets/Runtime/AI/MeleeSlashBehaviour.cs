using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Telegraphed directional melee slash supporting single hits (Horde) and multi-swipe lunging combos (Elite/Boss).
    /// Melee slash is the v1 parryable telegraph (APR-135).
    /// </summary>
    public sealed class MeleeSlashBehaviour : AICombatBehaviourBase
    {
        [Header("Slash Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.55f;

        [SerializeField]
        private float activeDuration = 0.2f;

        [SerializeField]
        private float recoveryDuration = 0.35f;

        [SerializeField]
        private float damage = 15f;

        [SerializeField]
        private Vector3 hitboxSize = new(2f, 1.6f, 1.2f);

        [SerializeField]
        private Vector3 hitboxOffset = new(1.2f, 1f, 0f);

        [Header("Combo & Lunge")]
        [SerializeField]
        private float lungeDistance;

        [SerializeField]
        private bool lungeOnFirstSwipe;

        [Min(1)]
        [SerializeField]
        private int baseSwipeCount = 1;

        [SerializeField]
        private bool usePhaseSwipeCount;

        [SerializeField]
        private float comboTelegraphScale = 0.45f;

        [SerializeField]
        private float comboRecoveryScale = 0.4f;

        private int currentSwipeIndex;
        private int totalSwipes;

        protected override CombatMoveId MoveId => CombatMoveId.MeleeSlash;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        protected override void Reset()
        {
            base.Reset();
            this.isParryable = true;
        }

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.totalSwipes = this.usePhaseSwipeCount && this.phaseProfile != null
                ? this.phaseProfile.ComboSwipes
                : this.baseSwipeCount;
            this.currentSwipeIndex = 0;

            this.StartCurrentSwipe();
            return true;
        }

        private void StartCurrentSwipe()
        {
            this.FaceTarget();

            var isFirst = this.currentSwipeIndex == 0;
            var isLast = this.currentSwipeIndex >= this.totalSwipes - 1;
            var telegraphScale = isFirst ? 1f : this.comboTelegraphScale;
            var recoveryScale = isLast ? 1f : this.comboRecoveryScale;

            this.BeginScheduledAttack(
                this.telegraphDuration * telegraphScale * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * recoveryScale * this.TempoScale);

            this.ShowTelegraph(this.GetSlashCenter(), this.hitboxSize);
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (canTrackPlayer && this.FaceTarget())
            {
                this.UpdateTelegraphLayout(this.GetSlashCenter(), this.hitboxSize);
            }
        }

        protected override void OnActiveEnter()
        {
            var shouldLunge = this.lungeDistance > 0f && (this.currentSwipeIndex > 0 || this.lungeOnFirstSwipe);
            if (shouldLunge && this.motionModule != null)
            {
                var target = this.PlayerTarget;
                var gap = target != null ? Mathf.Abs(target.position.x - this.transform.position.x) - 1.2f : 0f;
                var dist = Mathf.Clamp(gap, 0f, this.lungeDistance);
                if (dist > 0.05f)
                {
                    var speed = dist / Mathf.Max(0.01f, this.activeDuration);
                    this.motionModule.StartHorizontalBurst(this.FacingSign, speed, this.activeDuration, stopOnWall: true);
                }
            }

            this.attackFeedback?.ShowActive(this.GetSlashCenter(), this.hitboxSize, CombatMoveId.MeleeSlash);
        }

        protected override void OnActiveTick(float deltaTime)
        {
            var center = this.GetSlashCenter();
            this.attackFeedback?.ShowActive(center, this.hitboxSize, CombatMoveId.MeleeSlash);
            this.ApplyDamageBox(center, this.hitboxSize, this.damage * this.DamageScale);
        }

        protected override void OnRecoveryEnter()
        {
            this.motionModule?.CancelMotion();
        }

        protected override void OnCompleted()
        {
            this.currentSwipeIndex++;
            if (this.currentSwipeIndex < this.totalSwipes)
            {
                this.StartCurrentSwipe();
            }
        }

        protected override void OnCancelled()
        {
            this.currentSwipeIndex = 0;
            this.totalSwipes = 0;
        }

        private Vector3 GetSlashCenter()
        {
            return this.transform.position
                + (Vector3.up * this.hitboxOffset.y)
                + (Vector3.right * this.FacingSign * this.hitboxOffset.x);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.15f, 0.35f);
            Gizmos.DrawWireCube(this.GetSlashCenter(), this.hitboxSize);
        }
    }
}
