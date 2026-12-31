using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Optional body motion for a verb. Attacks with no displacement leave this unset.
    /// </summary>
    public interface IAttackMotion
    {
        void OnTelegraphTick(
            float deltaTime,
            bool canTrackPlayer,
            IAttackHitShape shape,
            float telegraphRemaining,
            IAttackIndicator indicator);

        void OnActiveEnter(IAttackHitShape shape, float activeDuration);

        void OnActiveTick(float deltaTime, IAttackHitShape shape);

        void OnRecoveryEnter();

        void OnCancel();
    }
}
