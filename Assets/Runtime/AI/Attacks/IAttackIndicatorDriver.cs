using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Attacks
{
    /// <summary>
    /// Shows and retargets pooled indicators. Pools stay plain objects on <c>AttackTelegraphVisual</c>.
    /// </summary>
    public interface IAttackIndicatorDriver
    {
        IAttackIndicator Active { get; set; }

        void Show(
            IAttackHitShape shape,
            float telegraphDuration,
            AttackIndicatorOrigin origin,
            float defenseWindowDuration = 0f);

        void TickTelegraph(
            IAttackHitShape shape,
            bool canTrackPlayer,
            float telegraphDuration,
            AttackIndicatorOrigin origin,
            float defenseWindowDuration = 0f);

        void OnActiveEnter();

        void Release();
    }
}
