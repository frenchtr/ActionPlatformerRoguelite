using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Telegraphed attack that can be parried during its pre-impact window.
    /// Successful <see cref="TryDeflect"/> cancels the attack and deals no damage.
    /// </summary>
    public interface IParryableAttack : IPreImpactDefenseWindowSource
    {
        /// <summary>
        /// True when Attack pressed now should attempt a deflect against this attack.
        /// </summary>
        bool IsParryWindowOpen { get; }

        Vector3 WorldPosition { get; }

        CombatMoveId MoveId { get; }

        /// <summary>
        /// Cancels this attack (deflect) when the parry window is open.
        /// Publishes <see cref="AttackDeflectedSignal"/> for APR-146 riposte arming.
        /// </summary>
        /// <param name="parrier">Player component that performed the parry.</param>
        /// <returns>True if the attack was deflected.</returns>
        bool TryDeflect(Component parrier);
    }
}
