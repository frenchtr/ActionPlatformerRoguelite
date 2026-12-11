using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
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

        private Vector3 slamCenter;
        private int currentJumpIndex;
        private int totalJumps;
        private bool arcStarted;
        private float scheduledArcDuration;

        protected override CombatMoveId MoveId => CombatMoveId.LeapSlam;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        internal bool ArcLaunched => this.arcStarted;

        internal float ScheduledArcDuration => this.scheduledArcDuration;

        internal float LaunchedArcDuration { get; private set; }

        internal float ScheduledTelegraphDuration => this.scheduler.TelegraphDuration;

        internal int LandingHits { get; private set; }

        internal Vector3 LandingCenter => this.slamCenter;

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.totalJumps = this.usePhaseJumpCount && this.phaseProfile != null
                ? this.phaseProfile.JumpSlams
                : 1;
            this.currentJumpIndex = 0;

            this.StartCurrentJump();
            return true;
        }

        private void StartCurrentJump()
        {
            this.FaceTarget();
            var target = this.PlayerTarget;
            var targetX = target != null ? target.position.x : this.transform.position.x;
            this.slamCenter = this.ComputeLandingCenter(targetX);

            var isLast = this.currentJumpIndex >= this.totalJumps - 1;
            var telegraphScale = this.currentJumpIndex == 0 ? 1f : 0.65f;
            var recoveryScale = isLast ? 1f : this.chainRecoveryScale;

            this.arcStarted = false;
            this.LaunchedArcDuration = 0f;

            this.BeginScheduledAttack(
                this.telegraphDuration * telegraphScale * this.TempoScale,
                LandingActiveDuration,
                this.recoveryDuration * recoveryScale * this.TempoScale);

            this.scheduledArcDuration = LeapSlamTiming.ArcDuration(this.airDuration, this.scheduler.TelegraphDuration);
            this.ShowTelegraph(this.slamCenter, this.landingHitboxSize);
        }

        private void LateUpdate()
        {
            this.PinLandingMarker();
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (LeapSlamTiming.ShouldLaunch(this.arcStarted, this.scheduler.Remaining, this.scheduledArcDuration))
            {
                this.LaunchArc();
            }

            if (!LeapSlamTiming.ShouldTrackLanding(this.arcStarted, canTrackPlayer))
            {
                return;
            }

            var target = this.PlayerTarget;
            if (target != null)
            {
                this.slamCenter = this.ComputeLandingCenter(target.position.x);
                this.MoveShownDamageZone(this.slamCenter);
            }
        }

        protected override void OnActiveEnter()
        {
            this.motionModule?.CancelMotion();
            this.hitTargetsThisSwing.Clear();
            this.ApplyDamageBox(this.slamCenter, this.landingHitboxSize, this.damage * this.DamageScale);
            this.LandingHits++;
            this.attackFeedback?.ShowActive(this.slamCenter, this.landingHitboxSize, CombatMoveId.LeapSlam);
        }

        protected override void OnCompleted()
        {
            this.currentJumpIndex++;
            if (this.currentJumpIndex < this.totalJumps)
            {
                this.StartCurrentJump();
            }
        }

        protected override void OnCancelled()
        {
            this.arcStarted = false;
            this.LaunchedArcDuration = 0f;
            this.scheduledArcDuration = 0f;
            this.currentJumpIndex = 0;
            this.totalJumps = 0;
        }

        private void LaunchArc()
        {
            this.arcStarted = true;
            this.LaunchedArcDuration = Mathf.Max(0.05f, this.scheduler.Remaining);
            this.motionModule?.StartLeapArc(this.slamCenter.x, this.jumpHeight, this.LaunchedArcDuration);
            this.PinLandingMarker();
        }

        /// <summary>
        /// The marker is parented to the body, so a leap would carry it. Put it back on the frozen landing point.
        /// </summary>
        internal void PinLandingMarker()
        {
            if (!this.arcStarted || this.ActiveAttackIndicator == null || !this.ActiveAttackIndicator.IsShowing)
            {
                return;
            }

            this.MoveShownDamageZone(this.slamCenter);
        }

        internal void AssignIndicator(IAttackIndicator indicator)
        {
            this.ActiveAttackIndicator = indicator;
        }

        private Vector3 ComputeLandingCenter(float x)
        {
            if (this.arenaBoundsSensor != null)
            {
                x = Mathf.Clamp(x, this.arenaBoundsSensor.ArenaMinX, this.arenaBoundsSensor.ArenaMaxX);
            }

            return new Vector3(x, this.transform.position.y + this.slamHeight, this.transform.position.z);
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
