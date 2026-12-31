using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatVfx
{
    /// <summary>
    /// Melee telegraph that plays a slash crescent instead of a box.
    /// <see cref="PlayImpactAndHide"/> is the strike. <see cref="Hide"/> is a cancel.
    /// </summary>
    public sealed class SlashStrikeIndicator : IAttackIndicator
    {
        private readonly SlashStrikeVfx vfx;
        private Vector3 center;
        private Vector3 size;
        private int facing = 1;
        private bool showing;

        public SlashStrikeIndicator(SlashStrikeVfx vfx)
        {
            this.vfx = vfx;
        }

        public bool IsShowing => this.showing;

        public float Progress => 0f;

        public void Show(
            Vector3 worldCenter,
            Vector3 size,
            float telegraphDuration,
            AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center)
        {
            this.center = worldCenter;
            this.size = size;
            this.facing = origin == AttackIndicatorOrigin.Right ? -1 : 1;
            if (this.showing)
            {
                this.vfx?.Move(worldCenter, this.facing, size);
                return;
            }

            this.vfx?.Begin(worldCenter, this.facing, size, telegraphDuration);
            this.showing = this.vfx != null && this.vfx.IsPlaying;
        }

        public void UpdateLayout(Vector3 worldCenter, Vector3 size)
        {
            this.center = worldCenter;
            this.size = size;
            if (this.showing)
            {
                this.vfx?.Move(worldCenter, this.facing, size);
            }
        }

        public void MoveTo(Vector3 worldCenter)
        {
            this.center = worldCenter;
            if (this.showing)
            {
                this.vfx?.Move(worldCenter, this.facing, this.size);
            }
        }

        public void HoldAtFullSize()
        {
        }

        public void PlayImpactAndHide()
        {
            if (!this.showing)
            {
                return;
            }

            this.showing = false;
            this.vfx?.EndApproach();
        }

        public void Hide()
        {
            if (!this.showing)
            {
                return;
            }

            this.showing = false;
            this.vfx?.Cancel();
        }
    }
}
