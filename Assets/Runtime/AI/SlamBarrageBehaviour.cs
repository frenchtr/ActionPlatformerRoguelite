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

        private float[] zoneXs = System.Array.Empty<float>();

        protected override CombatMoveId MoveId => CombatMoveId.SlamBarrage;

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

            if (this.telegraphVisual != null && this.zoneXs.Length > 0)
            {
                this.telegraphVisual.Show(this.ZoneCenter(0), this.zoneSize, CombatMoveId.SlamBarrage);
                var color = this.telegraphVisual.GetColor(CombatMoveId.SlamBarrage);
                for (var i = 1; i < this.zoneXs.Length; i++)
                {
                    this.telegraphVisual.ShowExtra(i - 1, this.ZoneCenter(i), this.zoneSize, color);
                }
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
            this.telegraphVisual?.MoveTo(this.ZoneCenter(0));
        }

        protected override void OnActiveEnter()
        {
            if (this.zoneXs.Length == 0)
            {
                return;
            }

            this.attackFeedback?.ShowActive(this.ZoneCenter(0), this.zoneSize, CombatMoveId.SlamBarrage);
            if (this.telegraphVisual != null)
            {
                var flashColor = Color.Lerp(this.telegraphVisual.GetColor(CombatMoveId.SlamBarrage), Color.white, 0.5f);
                flashColor.a = 0.9f;
                for (var i = 1; i < this.zoneXs.Length; i++)
                {
                    this.telegraphVisual.ShowExtra(i - 1, this.ZoneCenter(i), this.zoneSize, flashColor);
                }
            }
        }

        protected override void OnActiveTick(float deltaTime)
        {
            var scaledDamage = this.damage * this.DamageScale;
            for (var i = 0; i < this.zoneXs.Length; i++)
            {
                this.ApplyDamageBox(this.ZoneCenter(i), this.zoneSize, scaledDamage);
            }
        }

        protected override void OnRecoveryEnter()
        {
            this.telegraphVisual?.HideExtras();
        }

        protected override void OnCancelled()
        {
            this.telegraphVisual?.HideExtras();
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
