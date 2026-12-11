using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Places one slam zone on the player and spreads remaining zones across arena slots
    /// via <see cref="BarrageLayout"/>, telegraphing and detonating all zones simultaneously.
    /// </summary>
    public sealed class SlamBarrageBehaviour : AICombatBehaviourBase
    {
        [Header("Slam Barrage Tuning")]
        [SerializeField]
        private float telegraphDuration = 1.3f;

        [SerializeField]
        private float activeDuration = 0.35f;

        [SerializeField]
        private float recoveryDuration = 0.9f;

        [SerializeField]
        private float damage = 18f;

        [SerializeField]
        private Vector3 zoneSize = new(2.6f, 1.2f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        [Min(2)]
        [SerializeField]
        private int defaultZoneCount = 4;

        [SerializeField]
        private bool usePhaseZoneCount = true;

        private readonly List<SlamAttackIndicator> barrageZones = new();
        private float[] zoneXs = System.Array.Empty<float>();

        protected override CombatMoveId MoveId => CombatMoveId.SlamBarrage;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        public override int ActiveDamageZoneCount
        {
            get
            {
                if (this.zoneXs == null || this.zoneXs.Length == 0)
                {
                    return 0;
                }

                var phase = this.scheduler.Phase;
                return phase == AttackExecutionPhase.Telegraph || phase == AttackExecutionPhase.Active
                    ? this.zoneXs.Length
                    : 0;
            }
        }

        public override bool TryCopyActiveDamageZone(int index, out Vector3 center, out Vector3 size)
        {
            if (index < 0 || index >= this.ActiveDamageZoneCount)
            {
                center = default;
                size = default;
                return false;
            }

            center = this.ZoneCenter(index);
            size = this.zoneSize;
            return true;
        }

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            var count = this.usePhaseZoneCount && this.phaseProfile != null
                ? this.phaseProfile.BarrageZones
                : this.defaultZoneCount;

            var minX = this.arenaBoundsSensor != null ? this.arenaBoundsSensor.ArenaMinX : this.transform.position.x - 12f;
            var maxX = this.arenaBoundsSensor != null ? this.arenaBoundsSensor.ArenaMaxX : this.transform.position.x + 12f;
            var target = this.PlayerTarget;
            var playerX = target != null ? target.position.x : this.transform.position.x;

            this.zoneXs = BarrageLayout.Build(minX, maxX, count, playerX, () => Random.value);

            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);

            this.barrageZones.Clear();
            this.ActiveAttackIndicator = null;
            if (this.zoneXs.Length > 0 && this.telegraphVisual != null)
            {
                var duration = this.scheduler.TelegraphDuration;
                for (var i = 0; i < this.zoneXs.Length; i++)
                {
                    var slam = this.telegraphVisual.AcquireSlam();
                    slam.Show(this.ZoneCenter(i), this.zoneSize, duration, AttackIndicatorOrigin.Center);
                    this.barrageZones.Add(slam);
                }

                this.ActiveAttackIndicator = this.barrageZones[0];
            }

            return true;
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (!canTrackPlayer || this.zoneXs.Length == 0)
            {
                return;
            }

            var target = this.PlayerTarget;
            if (target == null)
            {
                return;
            }

            var minX = this.arenaBoundsSensor != null ? this.arenaBoundsSensor.ArenaMinX : this.transform.position.x - 12f;
            var maxX = this.arenaBoundsSensor != null ? this.arenaBoundsSensor.ArenaMaxX : this.transform.position.x + 12f;
            this.zoneXs[0] = Mathf.Clamp(target.position.x, minX, maxX);
            if (this.barrageZones.Count > 0)
            {
                this.barrageZones[0].MoveTo(this.ZoneCenter(0));
            }
            else
            {
                this.ActiveAttackIndicator?.MoveTo(this.ZoneCenter(0));
            }
        }

        protected override void OnActiveEnter()
        {
            if (this.zoneXs.Length == 0)
            {
                return;
            }

            this.attackFeedback?.ShowActive(this.ZoneCenter(0), this.zoneSize, CombatMoveId.SlamBarrage);
        }

        protected override void OnActiveTick(float deltaTime)
        {
            var scaledDamage = this.damage * this.DamageScale;
            for (var i = 0; i < this.zoneXs.Length; i++)
            {
                this.ApplyDamageBox(this.ZoneCenter(i), this.zoneSize, scaledDamage);
            }
        }

        protected override void OnCancelled()
        {
            this.barrageZones.Clear();
        }

        private Vector3 ZoneCenter(int index)
        {
            return new Vector3(
                this.zoneXs[index],
                this.transform.position.y + this.slamHeight,
                this.transform.position.z);
        }
    }
}
