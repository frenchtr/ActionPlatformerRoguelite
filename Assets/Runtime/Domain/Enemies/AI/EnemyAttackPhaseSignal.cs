using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Published when a telegraphed enemy attack enters Telegraph or Active.
    /// </summary>
    public readonly struct EnemyAttackPhaseSignal
    {
        public CombatMoveId MoveId { get; init; }

        public AttackExecutionPhase Phase { get; init; }

        public Vector3 WorldPosition { get; init; }

        /// <summary>
        /// Attacker that entered the phase, when known. Used to tell a boss slam from an elite slam.
        /// </summary>
        public Component Source { get; init; }
    }
}
