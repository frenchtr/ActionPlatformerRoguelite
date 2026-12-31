using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Attacks
{
    /// <summary>
    /// Applies damage for one verb. The shell stays the <c>IDamageSource</c>.
    /// Chain policy does not live here.
    /// </summary>
    public interface IAttackDelivery
    {
        void OnActiveEnter(IAttackHitShape shape, HashSet<int> hitTargetsThisSwing);

        void OnActiveTick(float deltaTime, IAttackHitShape shape, HashSet<int> hitTargetsThisSwing);
    }
}
