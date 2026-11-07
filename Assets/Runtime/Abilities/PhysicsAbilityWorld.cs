using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public sealed class PhysicsAbilityWorld : IAbilityWorld
    {
        private readonly Transform subject;
        private readonly KinematicCharacterMotor motor;
        private readonly LayerMask hitMask;
        private readonly FireballProjectile fireballPrefab;
        private readonly Collider[] overlapBuffer = new Collider[16];

        public PhysicsAbilityWorld(
            Transform subject,
            KinematicCharacterMotor motor,
            LayerMask hitMask,
            FireballProjectile fireballPrefab)
        {
            this.subject = subject;
            this.motor = motor;
            this.hitMask = hitMask;
            this.fireballPrefab = fireballPrefab;
        }

        public void OverlapBox(Vector3 center, Vector3 halfExtents, List<IHasHealth> results)
        {
            results.Clear();
            var count = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                this.overlapBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Collide);

            for (var i = 0; i < count; i++)
            {
                var collider = this.overlapBuffer[i];
                if (collider == null)
                {
                    continue;
                }

                var hasHealth = collider.GetComponentInParent<IHasHealth>();
                if (hasHealth == null || results.Contains(hasHealth))
                {
                    continue;
                }

                results.Add(hasHealth);
            }
        }

        public void Teleport(Vector3 position)
        {
            if (this.motor != null)
            {
                this.motor.SetPosition(position);
                return;
            }

            if (this.subject != null)
            {
                this.subject.position = position;
            }
        }

        public void SpawnFireball(in FireballSpawnRequest request)
        {
            FireballProjectile projectile;
            if (this.fireballPrefab != null)
            {
                projectile = Object.Instantiate(this.fireballPrefab, request.Origin, Quaternion.identity);
            }
            else
            {
                var go = new GameObject("Fireball");
                go.transform.position = request.Origin;
                go.AddComponent<SphereCollider>();
                projectile = go.AddComponent<FireballProjectile>();
            }

            projectile.Initialize(in request);
        }
    }
}
