using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    [CreateAssetMenu(menuName = "Abilities/Slash", fileName = "SlashAbility")]
    public sealed class SlashAbility : AbilityDefinition, IDamageSource
    {
        [SerializeField]
        private float damage = 25f;

        [SerializeField]
        private float range = 1.5f;

        [SerializeField]
        private float height = 1.2f;

        [SerializeField]
        private float width = 1.0f;

        private static readonly List<IHasHealth> Hits = new(8);

        public float Damage => this.damage;

        public float Range => this.range;

        public override AbilityCastResult TryCast(in AbilityCastContext context)
        {
            if (context.World == null)
            {
                return AbilityCastResult.InvalidContext;
            }

            var direction = context.Direction.sqrMagnitude > 0.0001f
                ? context.Direction.normalized
                : Vector3.right;

            var center = context.Origin + direction * (this.range * 0.5f);
            var halfExtents = new Vector3(this.range * 0.5f, this.height * 0.5f, this.width * 0.5f);

            Hits.Clear();
            context.World.OverlapBox(center, halfExtents, Hits);

            for (var i = 0; i < Hits.Count; i++)
            {
                var target = Hits[i];
                if (target == null || ReferenceEquals(target, context.SelfHealth))
                {
                    continue;
                }

                target.Health.TakeDamage(this, this.damage, PhysicalDamageType.Instance);
            }

            Hits.Clear();
            Debug.Log($"[Abilities] Slash cast at {context.Origin} facing {direction} for {this.damage} damage.");
            return AbilityCastResult.Success;
        }
    }
}
