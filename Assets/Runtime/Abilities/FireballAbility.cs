using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    [CreateAssetMenu(menuName = "Abilities/Fireball", fileName = "FireballAbility")]
    public sealed class FireballAbility : AbilityDefinition, IDamageSource
    {
        [SerializeField]
        private float damage = 40f;

        [SerializeField]
        private float speed = 12f;

        [SerializeField]
        private float lifetime = 3f;

        [SerializeField]
        private float radius = 0.35f;

        [SerializeField]
        private float spawnOffset = 0.75f;

        public float Damage => this.damage;

        public override AbilityCastResult TryCast(in AbilityCastContext context)
        {
            if (context.World == null)
            {
                return AbilityCastResult.InvalidContext;
            }

            var direction = context.Direction.sqrMagnitude > 0.0001f
                ? context.Direction.normalized
                : Vector3.right;

            var request = new FireballSpawnRequest
            {
                Origin = context.Origin + direction * this.spawnOffset,
                Direction = direction,
                Speed = this.speed,
                Damage = this.damage,
                Lifetime = this.lifetime,
                Radius = this.radius,
                Source = this,
                DamageType = FireDamageType.Instance,
                Caster = context.Caster,
            };

            context.World.SpawnFireball(in request);
            Debug.Log($"[Abilities] Fireball spawned from {request.Origin} toward {direction}.");
            return AbilityCastResult.Success;
        }
    }
}
