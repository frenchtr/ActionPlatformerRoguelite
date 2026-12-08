using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// Typed wrapper around an atomic <see cref="AimShapeAttackIndicator"/> with a fixed family color.
    /// </summary>
    public abstract class BoxAttackIndicator : IAttackIndicator
    {
        private readonly AimShapeAttackIndicator indicator;
        private readonly Color color;

        protected BoxAttackIndicator(AimShapeAttackIndicator indicator, Color color)
        {
            this.indicator = indicator;
            this.color = color;
        }

        public bool IsShowing => this.indicator.IsShowing;

        public float Progress => this.indicator.Progress;

        public Color Color => this.color;

        public void Show(
            Vector3 worldCenter,
            Vector3 size,
            float telegraphDuration,
            AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center,
            float defenseWindowDuration = 0f)
        {
            this.indicator.Show(worldCenter, size, this.color, telegraphDuration, origin, defenseWindowDuration);
        }

        public void ShowOuterPreview(Vector3 worldCenter, Vector3 size)
        {
            this.indicator.ShowOuterPreview(worldCenter, size, this.color);
        }

        public void UpdateLayout(Vector3 worldCenter, Vector3 size)
        {
            this.indicator.UpdateLayout(worldCenter, size);
        }

        public void MoveTo(Vector3 worldCenter)
        {
            this.indicator.MoveTo(worldCenter);
        }

        public void HoldAtFullSize()
        {
            this.indicator.HoldAtFullSize();
        }

        public void PlayImpactAndHide()
        {
            this.indicator.PlayImpactAndHide();
        }

        public void Hide()
        {
            this.indicator.Hide();
        }

        internal void SetSettings(AttackIndicatorPresentationSettings settings)
        {
            this.indicator.SetSettings(settings);
        }

        internal void Dispose()
        {
            this.indicator.Dispose();
        }
    }
}
