using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    [CreateAssetMenu(menuName = "Abilities/Blink", fileName = "BlinkAbility")]
    public sealed class BlinkAbility : AbilityDefinition
    {
        [SerializeField]
        private float distance = 4f;

        public float Distance => this.distance;

        public override AbilityCastResult TryCast(in AbilityCastContext context)
        {
            if (context.World == null)
            {
                return AbilityCastResult.InvalidContext;
            }

            var direction = context.Direction.sqrMagnitude > 0.0001f
                ? context.Direction.normalized
                : Vector3.right;

            var destination = context.Origin + direction * this.distance;
            context.World.Teleport(destination);
            Debug.Log($"[Abilities] Blink from {context.Origin} to {destination}.");
            return AbilityCastResult.Success;
        }
    }
}
