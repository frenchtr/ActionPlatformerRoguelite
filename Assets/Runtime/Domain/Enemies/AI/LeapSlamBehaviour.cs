using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Telegraphs a landing zone, launches along a KCC parabolic arc via <see cref="AIMotionModule"/>,
    /// and detonates a shockwave on touchdown.
    /// </summary>
    public sealed class LeapSlamBehaviour : AICombatBehaviourBase
    {
        [Header("Leap Slam Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.9f;

        [SerializeField]
        private float airDuration = 0.55f;

        [SerializeField]
        private float recoveryDuration = 0.9f;

        [SerializeField]
        private float jumpHeight = 3.5f;

        [SerializeField]
        private float damage = 22f;

        [SerializeField]
        private Vector3 landingHitboxSize = new(5f, 1.4f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        [SerializeField]
        private bool usePhaseJumpCount = true;

        [SerializeField]
        private float chainRecoveryScale = 0.5f;

        /// <summary>
        /// Detonation beat after touchdown. Flight time stays the serialized air duration, nested in the telegraph.
        /// </summary>
        internal const float LandingActiveDuration = 0.2f;

        private AnchoredBoxShape shape;
        private SingleIndicatorDriver indicators;
        private LeapArcMotion leap;
        private ImpactOnceDelivery delivery;
        private AttackChain chain;

        protected override CombatMoveId MoveId => CombatMoveId.LeapSlam;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        internal bool ArcLaunched => this.leap != null && this.leap.ArcLaunched;

        internal float ScheduledArcDuration => this.leap.ScheduledArcDuration;

        internal float LaunchedArcDuration => this.leap.LaunchedArcDuration;

        internal float ScheduledTelegraphDuration => this.scheduler.TelegraphDuration;

        internal int LandingHits => this.delivery.DetonationCount;

        internal Vector3 LandingCenter => this.shape.Center;

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        protected override void Awake()
        {
            this.EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (this.chain != null)
            {
                return;
            }

            base.Awake();
            this.chain = new AttackChain();
            this.leap = new LeapArcMotion(() => this.motionModule, () => this.jumpHeight);
            this.shape = new AnchoredBoxShape(
                () => this.ReadAttackSpace(),
                this.landingHitboxSize,
                this.slamHeight,
                () => this.leap.ArcLaunched);
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.MoveTo);
            this.delivery = new ImpactOnceDelivery(
                () => this.damage * this.DamageScale,
                () => this.hitMask,
                this,
                () => this.transform.root,
                () => this.attackFeedback,
                CombatMoveId.LeapSlam);
            this.shape.ApplyTuning(this.landingHitboxSize, this.slamHeight);
            this.Timeline.SetParts(this.shape, this.indicators, this.leap, this.delivery);
            this.Timeline.Host.OnCompleted = this.OnChainCompleted;
            this.Timeline.Host.OnCancelled = this.chain.Reset;
        }

        public override bool Begin()
        {
            this.EnsureInitialized();
            if (!this.CanRun)
            {
                return false;
            }

            var count = PhaseCounts.Resolve(
                PhaseCountSource.JumpSlams,
                this.usePhaseJumpCount,
                this.phaseProfile,
                1);
            this.chain.Start(count);
            this.StartCurrentJump();
            return true;
        }

        private void StartCurrentJump()
        {
            this.FaceTarget();
            this.shape.ApplyTuning(this.landingHitboxSize, this.slamHeight);
            this.leap.PrepareSwing();
            var telegraphScale = this.chain.IsFirst ? 1f : 0.65f;
            var recoveryScale = this.chain.IsLast ? 1f : this.chainRecoveryScale;
            this.BeginScheduledAttack(
                this.telegraphDuration * telegraphScale * this.TempoScale,
                LandingActiveDuration,
                this.recoveryDuration * recoveryScale * this.TempoScale);
            this.leap.ScheduledArcDuration = LeapSlamTiming.ArcDuration(this.airDuration, this.scheduler.TelegraphDuration);
        }

        private void LateUpdate()
        {
            this.PinLandingMarker();
        }

        internal void PinLandingMarker()
        {
            if (this.leap == null || this.shape == null)
            {
                return;
            }

            this.leap.Pin(this.ActiveAttackIndicator, this.shape.Center);
        }

        internal void AssignIndicator(IAttackIndicator indicator)
        {
            this.ActiveAttackIndicator = indicator;
        }

        private void OnChainCompleted()
        {
            if (this.chain.TryAdvance())
            {
                this.StartCurrentJump();
            }
        }
    }

    /// <summary>
    /// When a leap's arc starts relative to the telegraph that already ends on the landing hit.
    /// </summary>
    internal static class LeapSlamTiming
    {
        public static float ArcDuration(float airDuration, float telegraphDuration)
        {
            return Mathf.Min(Mathf.Max(0f, airDuration), Mathf.Max(0f, telegraphDuration));
        }

        public static bool ShouldLaunch(bool arcLaunched, float remaining, float arcDuration)
        {
            return !arcLaunched && arcDuration > 0f && remaining <= arcDuration;
        }

        public static bool ShouldTrackLanding(bool arcLaunched, bool canTrackPlayer)
        {
            return !arcLaunched && canTrackPlayer;
        }
    }
}
