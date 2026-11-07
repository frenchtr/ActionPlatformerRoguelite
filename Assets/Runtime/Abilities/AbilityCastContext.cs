using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public readonly struct AbilityCastContext
    {
        public Vector3 Origin { get; init; }
        public Vector3 Direction { get; init; }
        public IHasHealth SelfHealth { get; init; }
        public IAbilityWorld World { get; init; }
        public object Caster { get; init; }
    }
}
