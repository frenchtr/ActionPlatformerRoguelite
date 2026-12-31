using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Shows and retargets pooled indicators. Pools stay plain objects on <c>AttackTelegraphVisual</c>.
    /// </summary>
    public interface IAttackIndicatorDriver
    {
        IAttackIndicator Active { get; set; }

        void Show(IAttackHitShape shape, float telegraphDuration, AttackIndicatorOrigin origin);

        void TickTelegraph(IAttackHitShape shape, bool canTrackPlayer, float telegraphDuration, AttackIndicatorOrigin origin);

        void OnActiveEnter();

        void Release();
    }
}
