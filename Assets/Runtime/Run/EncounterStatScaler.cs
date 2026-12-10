using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Applies the spawn multiplier to a spawned or armed enemy.
    /// That multiplier is the endless room factor times the player-level surplus.
    /// </summary>
    public static class EncounterStatScaler
    {
        private sealed class EncounterScaleGroup : IModifierGroup
        {
            public static readonly EncounterScaleGroup Instance = new();

            public int Priority => 50;
        }

        public static void ApplyTo(GameObject enemy)
        {
            if (enemy == null)
            {
                return;
            }

            var controller = Object.FindAnyObjectByType<RunController>();
            var multiplier = controller != null ? controller.CurrentEnemyStatMultiplier : 1f;
            Apply(enemy, multiplier);
        }

        public static void Apply(GameObject enemy, float multiplier)
        {
            if (enemy == null || multiplier <= 1.0001f)
            {
                return;
            }

            var healthBehaviour = enemy.GetComponentInChildren<HealthBehaviour>(true);
            if (healthBehaviour != null && healthBehaviour.Health != null)
            {
                var health = healthBehaviour.Health;
                health.Maximum.AddModifier(new StatModifier(
                    EncounterScaleGroup.Instance,
                    ModifierStackingMode.PercentAdditive,
                    multiplier - 1f,
                    enemy));

                var deficit = health.Maximum.Value - health.Current.Value;
                if (deficit > 0.01f)
                {
                    health.Heal(null, deficit);
                }
            }

            var damage = enemy.GetComponent<EncounterDamageScale>();
            if (damage == null)
            {
                damage = enemy.AddComponent<EncounterDamageScale>();
            }

            damage.SetMultiplier(multiplier);
        }
    }
}
