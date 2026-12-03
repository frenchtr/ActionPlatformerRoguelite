using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Everything the boss knows about the fight at the moment it decides what to do.
    /// Produced by <see cref="BossSensor"/> and consumed by <see cref="BossAttackSelector"/>.
    /// Each field maps one-to-one onto a Unity Behavior blackboard variable.
    /// </summary>
    public struct BossSituation
    {
        public const float ElevatedOffset = 2f;

        public bool HasPlayer;
        public float BossX;
        public float PlayerX;
        public float HorizontalDistance;
        public float VerticalOffset;
        public float HealthRatio;
        public int PhaseIndex;
        public float ArenaMinX;
        public float ArenaMaxX;

        public bool PlayerElevated => this.VerticalOffset >= ElevatedOffset;

        /// <summary>
        /// 0 when the player stands at the arena center, 1 when pinned against a wall.
        /// </summary>
        public float PlayerCorneredness
        {
            get
            {
                var half = (this.ArenaMaxX - this.ArenaMinX) * 0.5f;
                if (half <= 0.01f)
                {
                    return 0f;
                }

                var center = (this.ArenaMaxX + this.ArenaMinX) * 0.5f;
                return Mathf.Clamp01(Mathf.Abs(this.PlayerX - center) / half);
            }
        }
    }
}
