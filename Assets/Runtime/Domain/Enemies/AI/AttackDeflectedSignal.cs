using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Published when a telegraphed attack is successfully parried and deflected.
    /// APR-146 (riposte) arms its vulnerability / bonus Attack window from this signal.
    /// </summary>
    public readonly struct AttackDeflectedSignal
    {
        /// <summary>
        /// Player (or other agent) that performed the parry.
        /// </summary>
        public Component Parrier { get; init; }

        /// <summary>
        /// Enemy combat verb whose attack was cancelled.
        /// </summary>
        public Component AttackSource { get; init; }

        public CombatMoveId MoveId { get; init; }

        public Vector3 WorldPosition { get; init; }
    }
}
