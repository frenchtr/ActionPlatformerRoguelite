using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Applies spawn multipliers to a spawned or armed enemy.
    /// Each one is that stat's endless room factor times the shared player-level surplus.
    /// Endless damage grows slower than health. The surplus raises both, and never softens a room.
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
            var healthMultiplier = controller != null ? controller.CurrentEnemyHealthMultiplier : 1f;
            var damageMultiplier = controller != null ? controller.CurrentEnemyDamageMultiplier : 1f;
            Apply(enemy, healthMultiplier, damageMultiplier);
        }

        /// <summary>
        /// Applies one factor to health and damage together. Level-surplus checks use this
        /// when they are proving a shared multiplier.
        /// </summary>
        public static void Apply(GameObject enemy, float multiplier)
        {
            Apply(enemy, multiplier, multiplier);
        }

        public static void Apply(GameObject enemy, float healthMultiplier, float damageMultiplier)
        {
            if (enemy == null)
            {
                return;
            }

            if (healthMultiplier > 1.0001f)
            {
                var healthBehaviour = enemy.GetComponentInChildren<HealthBehaviour>(true);
                if (healthBehaviour != null && healthBehaviour.Health != null)
                {
                    var health = healthBehaviour.Health;
                    health.Maximum.AddModifier(new StatModifier(
                        EncounterScaleGroup.Instance,
                        ModifierStackingMode.PercentAdditive,
                        healthMultiplier - 1f,
                        enemy));

                    var deficit = health.Maximum.Value - health.Current.Value;
                    if (deficit > 0.01f)
                    {
                        health.Heal(null, deficit);
                    }
                }
            }

            if (damageMultiplier <= 1.0001f)
            {
                return;
            }

            var damage = enemy.GetComponent<EncounterDamageScale>();
            if (damage == null)
            {
                damage = enemy.AddComponent<EncounterDamageScale>();
            }

            damage.SetMultiplier(damageMultiplier);
        }
    }
}
