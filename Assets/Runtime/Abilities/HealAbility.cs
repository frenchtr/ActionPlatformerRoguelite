using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    [CreateAssetMenu(menuName = "Abilities/Heal", fileName = "HealAbility")]
    public sealed class HealAbility : AbilityDefinition, IHealingSource
    {
        [SerializeField]
        private float amount = 30f;

        public float Amount => this.amount;

        public override AbilityCastResult TryCast(in AbilityCastContext context)
        {
            if (context.SelfHealth?.Health == null)
            {
                return AbilityCastResult.FailedPreconditions;
            }

            var health = context.SelfHealth.Health;
            if (health.Current.Value >= health.Maximum.Value)
            {
                return AbilityCastResult.FailedPreconditions;
            }

            health.Heal(this, this.amount);
            Debug.Log($"[Abilities] Heal restored up to {this.amount} health.");
            return AbilityCastResult.Success;
        }
    }
}
