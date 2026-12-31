using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatImpact
{
    /// <summary>
    /// Published for defense successes and other non-damage impacts that still need feel feedback
    /// (screen shake, hitstop, etc.).
    /// </summary>
    public readonly struct CombatImpactSignal
    {
        public CombatImpactKind Kind { get; init; }

        /// <summary>
        /// Attacker / attack verb involved in the impact, when known.
        /// </summary>
        public IDamageSource Source { get; init; }

        /// <summary>
        /// Entity that experienced the impact (usually the player for defense successes).
        /// </summary>
        public IHasHealth Target { get; init; }

        /// <summary>
        /// Reference magnitude for intensity (e.g. pre-mitigation damage for a timed block).
        /// </summary>
        public float Amount { get; init; }

        public Vector3 WorldPosition { get; init; }
    }
}
