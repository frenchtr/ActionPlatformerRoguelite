using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Abilities
{
    public sealed class FakeAbilityWorld : IAbilityWorld
    {
        public List<IHasHealth> OverlapTargets { get; } = new();
        public Vector3? LastTeleport { get; private set; }
        public FireballSpawnRequest? LastFireball { get; private set; }
        public int OverlapCallCount { get; private set; }
        public int TeleportCallCount { get; private set; }
        public int FireballCallCount { get; private set; }

        public void OverlapBox(Vector3 center, Vector3 halfExtents, List<IHasHealth> results)
        {
            this.OverlapCallCount++;
            results.Clear();
            results.AddRange(this.OverlapTargets);
        }

        public void Teleport(Vector3 position)
        {
            this.TeleportCallCount++;
            this.LastTeleport = position;
        }

        public void SpawnFireball(in FireballSpawnRequest request)
        {
            this.FireballCallCount++;
            this.LastFireball = request;
        }
    }
}
