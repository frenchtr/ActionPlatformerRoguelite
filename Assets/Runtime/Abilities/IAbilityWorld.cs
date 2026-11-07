using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    /// <summary>
    /// World-facing operations abilities need. Keeps ability logic free of Physics APIs
    /// so EditMode tests can supply a fake.
    /// </summary>
    public interface IAbilityWorld
    {
        void OverlapBox(Vector3 center, Vector3 halfExtents, List<IHasHealth> results);

        void Teleport(Vector3 position);

        void SpawnFireball(in FireballSpawnRequest request);
    }

    public readonly struct FireballSpawnRequest
    {
        public Vector3 Origin { get; init; }
        public Vector3 Direction { get; init; }
        public float Speed { get; init; }
        public float Damage { get; init; }
        public float Lifetime { get; init; }
        public float Radius { get; init; }
        public IDamageSource Source { get; init; }
        public IDamageType DamageType { get; init; }
        public object Caster { get; init; }
    }
}
