using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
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
        [Range(0f, 1f)]
        private float charge = 1f;

        [SerializeField]
        private GameObject bowPrefab;

        [Header("Lane")]
        [SerializeField]
        private Vector3 laneSize = new(8f, 0.35f, 0.5f);

        [SerializeField]
        private Vector3 laneOffset = new(4.2f, 1f, 0f);

        private FacingBoxShape shape;
        private SingleIndicatorDriver indicators;
        private BowLooseEffect loose;
        private bool presented;
        private int shotsFired;

        protected override CombatMoveId MoveId => CombatMoveId.RangedShot;

        public override float PotentialDamage
        {
            get
            {
                var shot = this.Bow;
                if (shot == null)
                {
                    return 0f;
                }

                var fraction = Mathf.Lerp(shot.MinDamageFraction, 1f, Mathf.Clamp01(this.charge));
                return Mathf.Max(0f, shot.FullDamage * fraction * this.DamageScale);
            }
        }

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
            this.EnsureBow();
        }

        private void OnEnable()
        {
            this.EnsureBow();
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

        private BowShot Bow => this.loose != null
            ? this.loose.GetComponent<BowShot>()
            : this.bowPrefab != null
                ? this.bowPrefab.GetComponentInChildren<BowShot>(true)
                : this.GetComponentInChildren<BowShot>(true);

        private void EnsureBow()
        {
            if (this.loose == null)
            {
                this.loose = this.GetComponentInChildren<BowLooseEffect>(true);
            }

            if (this.loose == null && this.bowPrefab != null)
            {
                var instance = Object.Instantiate(this.bowPrefab, this.transform);
                instance.name = this.bowPrefab.name;
                this.loose = instance.GetComponentInChildren<BowLooseEffect>(true);
            }

            if (this.presented || this.loose == null)
            {
                return;
            }

            this.loose.GetComponentInParent<HeldPropLoadout>()?.Show(this.transform);
            this.presented = true;
        }

        private void Fire()
        {
            this.EnsureBow();
            if (this.loose == null)
            {
                return;
            }

            this.shotsFired++;
            var sign = this.FacingSign >= 0 ? 1 : -1;
            var aim = this.loose.GetComponent<FacingAim>();
            var height = aim != null ? aim.HeightOffset : 1f;
            var context = new AbilityContext
            {
                Owner = this.transform.root.gameObject,
                ChargeLevel = Mathf.Clamp01(this.charge),
                AimData = new AimData
                {
                    Origin = this.transform.position + (Vector3.up * height),
                    Direction = Vector3.right * sign,
                },
            };
            this.loose.Loose(context, this.DamageScale, this);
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
