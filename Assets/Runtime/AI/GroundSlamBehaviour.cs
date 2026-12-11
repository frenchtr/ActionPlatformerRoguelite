using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Telegraphs a ground shockwave zone at the player's X position, locks before detonation,
    /// and deals AoE damage on the active phase.
    /// </summary>
    public sealed class GroundSlamBehaviour : AICombatBehaviourBase
    {
        [Header("Ground Slam Tuning")]
        [SerializeField]
        private float telegraphDuration = 0.9f;

        [SerializeField]
        private float activeDuration = 0.25f;

        [SerializeField]
        private float recoveryDuration = 0.6f;

        [SerializeField]
        private float damage = 20f;

        [SerializeField]
        private Vector3 hitboxSize = new(3.5f, 1.2f, 1.5f);

        [SerializeField]
        private float slamHeight = 0.6f;

        private Vector3 slamCenter;

        protected override CombatMoveId MoveId => CombatMoveId.GroundSlam;

        public override float PotentialDamage => Mathf.Max(0f, this.damage * this.DamageScale);

        public override bool Begin()
        {
            if (!this.CanRun)
            {
                return false;
            }

            this.FaceTarget();
            var target = this.PlayerTarget;
            var targetX = target != null ? target.position.x : this.transform.position.x;
            this.slamCenter = this.ComputeCenter(targetX);

            this.BeginScheduledAttack(
                this.telegraphDuration * this.TempoScale,
                this.activeDuration,
                this.recoveryDuration * this.TempoScale);

            this.ShowTelegraph(this.slamCenter, this.hitboxSize);
            return true;
        }

        protected override void OnTelegraphTick(float deltaTime, bool canTrackPlayer)
        {
            if (!canTrackPlayer)
            {
                return;
            }

            var target = this.PlayerTarget;
            if (target != null)
            {
                this.slamCenter = this.ComputeCenter(target.position.x);
                this.MoveShownDamageZone(this.slamCenter);
            }
        }

        protected override void OnActiveEnter()
        {
            this.attackFeedback?.ShowActive(this.slamCenter, this.hitboxSize, CombatMoveId.GroundSlam);
        }

        protected override void OnActiveTick(float deltaTime)
        {
            this.ApplyDamageBox(this.slamCenter, this.hitboxSize, this.damage * this.DamageScale);
        }

        private Vector3 ComputeCenter(float x)
        {
            if (this.arenaBoundsSensor != null)
            {
                x = Mathf.Clamp(x, this.arenaBoundsSensor.ArenaMinX, this.arenaBoundsSensor.ArenaMaxX);
            }

            return new Vector3(x, this.transform.position.y + this.slamHeight, this.transform.position.z);
        }
    }
}
