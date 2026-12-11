using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Chaff shot. A facing lane shows during the windup, then one arrow leaves on impact.
    /// A parry in the late telegraph cancels the verb before the arrow spawns.
    /// </summary>
    public sealed class RangedShotBehaviour : AICombatBehaviourBase
    {
        [Header("Shot Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.4f;

        [SerializeField]
        private float activeDuration = 0.15f;

        [SerializeField]
        private float recoveryDuration = 0.7f;

        [SerializeField]
        private float damage = 12f;

        [SerializeField]
        private float projectileSpeed = 12f;

        [SerializeField]
        private float projectileLifetime = 3f;

        [SerializeField]
        private Vector3 projectileHitbox = new(0.4f, 0.4f, 0.6f);

        [Header("Lane")]
        [SerializeField]
        private Vector3 laneSize = new(8f, 0.35f, 0.5f);

        [SerializeField]
        private Vector3 laneOffset = new(4.2f, 1f, 0f);

        [SerializeField]
        private Vector3 muzzleOffset = new(0.75f, 1f, 0f);

        [Header("Shot Presentation")]
        [SerializeField]
        private GameObject arrowVisual;

        [SerializeField]
        private SoundCue impactCue;

        [SerializeField]
        private SoundCue surfaceCue;

        private FacingBoxShape shape;
        private SingleIndicatorDriver indicators;
        private int shotsFired;

        protected override CombatMoveId MoveId => CombatMoveId.RangedShot;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        protected override AttackIndicatorOrigin IndicatorGrowthOrigin =>
            AttackIndicatorGrowth.FromHorizontalFacing(this.FacingSign);

        internal AttackExecutionPhase Phase => this.scheduler.Phase;

        internal int ShotsFired => this.shotsFired;

        protected override void Reset()
        {
            base.Reset();
            this.isParryable = true;
        }

        protected override void Awake()
        {
            base.Awake();
            this.shape = new FacingBoxShape(
                () => this.ReadAttackSpace(),
                this.laneSize,
                this.laneOffset,
                () => this.FaceTarget());
            this.indicators = new SingleIndicatorDriver(
                () => this.telegraphVisual,
                () => this.MoveId,
                IndicatorTracking.LayoutRefresh);
            this.shape.ApplyTuning(this.laneSize, this.laneOffset);
            this.Timeline.SetParts(this.shape, this.indicators, null, new ShotDelivery(this));
        }

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            this.shape.ApplyTuning(this.laneSize, this.laneOffset);
            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);
            return true;
        }

        private void Fire()
        {
            this.shotsFired++;
            var sign = this.FacingSign >= 0 ? 1 : -1;
            var origin = this.transform.position + new Vector3(
                sign * this.muzzleOffset.x,
                this.muzzleOffset.y,
                this.muzzleOffset.z);
            ArrowProjectile.Spawn(new ArrowLaunch
            {
                Origin = origin,
                Direction = new Vector3(sign, 0f, 0f),
                Speed = this.projectileSpeed,
                Lifetime = this.projectileLifetime,
                Damage = Mathf.Max(0f, this.damage * this.DamageScale),
                HitboxSize = this.projectileHitbox,
                HitMask = this.hitMask,
                Owner = this.transform.root,
                Source = this,
                ImpactCue = this.impactCue,
                SurfaceCue = this.surfaceCue,
                Audio = ApplicationManager.Instance?.Service?.Audio,
                Visual = this.arrowVisual,
            });
        }

        private sealed class ShotDelivery : IAttackDelivery
        {
            private readonly RangedShotBehaviour shot;

            public ShotDelivery(RangedShotBehaviour shot)
            {
                this.shot = shot;
            }

            public void OnActiveEnter(IAttackHitShape shape, System.Collections.Generic.HashSet<int> hitTargetsThisSwing)
            {
                this.shot.Fire();
            }

            public void OnActiveTick(float deltaTime, IAttackHitShape shape, System.Collections.Generic.HashSet<int> hitTargetsThisSwing)
            {
            }
        }
    }
}
