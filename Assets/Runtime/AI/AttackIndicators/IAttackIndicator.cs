using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// One atomic telegraphed danger zone with dual-layer timing presentation.
    /// </summary>
    public interface IAttackIndicator
    {
        bool IsShowing { get; }

        float Progress { get; }

        void Show(
            Vector3 worldCenter,
            Vector3 size,
            float telegraphDuration,
            AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center,
            float defenseWindowDuration = 0f);

        /// <summary>
        /// Scheduler-driven. True while the shared parry / timed-block window is open.
        /// </summary>
        void SetDefenseWindowOpen(bool open);

        void UpdateLayout(Vector3 worldCenter, Vector3 size);

        void MoveTo(Vector3 worldCenter);

        void HoldAtFullSize();

        void PlayImpactAndHide();

        void Hide();
    }
}
