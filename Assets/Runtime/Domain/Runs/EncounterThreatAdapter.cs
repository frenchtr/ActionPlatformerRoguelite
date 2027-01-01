using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// The single adapter between <see cref="EncounterThreat"/> and Unity enemies.
    /// The module holder on a LevelModule root stores the room multipliers.
    /// Spawn applies them to a new enemy, room stamp applies them to the module's enemies,
    /// and hit reads <see cref="DamageMultiplier"/> through <see cref="Of"/>.
    /// </summary>
    public sealed class EncounterThreatAdapter : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Off for the boss, whose health is authored at the end-of-run total.")]
        private bool scaleHealth = true;

        private HealthBehaviour healthBehaviour;
        private float baseHealth = -1f;
        private bool captured;

        public float HealthMultiplier { get; private set; } = 1f;

        public float DamageMultiplier { get; private set; } = 1f;

        public bool ScaleHealth => this.scaleHealth;

        public void SetScaleHealth(bool value)
        {
            this.scaleHealth = value;
        }

        /// <summary>Damage multiplier of the nearest adapter on the host or its parents.</summary>
        public static float Of(Component host)
        {
            if (host == null)
            {
                return 1f;
            }

            var adapter = host.GetComponentInParent<EncounterThreatAdapter>();
            return adapter != null ? adapter.DamageMultiplier : 1f;
        }

        public void Apply(EncounterThreatMultipliers multipliers)
        {
            this.Apply(multipliers.Health, multipliers.Damage);
        }

        public void Apply(float healthMultiplier, float damageMultiplier)
        {
            this.HealthMultiplier = Mathf.Max(0f, healthMultiplier);
            this.DamageMultiplier = Mathf.Max(0f, damageMultiplier);
            if (!this.scaleHealth)
            {
                return;
            }

            this.CaptureBase();
            var health = this.healthBehaviour != null ? this.healthBehaviour.Health : null;
            if (!this.captured || health == null)
            {
                return;
            }

            health.Maximum.Base = this.baseHealth * this.HealthMultiplier;
            health.Reset();
        }

        /// <summary>
        /// Room stamp: records the module multipliers on the module root and applies them
        /// to every adapter under the module, including inactive enemies.
        /// </summary>
        public static EncounterThreatAdapter Stamp(GameObject moduleRoot, EncounterThreatMultipliers multipliers)
        {
            if (moduleRoot == null)
            {
                return null;
            }

            var holder = moduleRoot.GetComponent<EncounterThreatAdapter>();
            if (holder == null)
            {
                holder = moduleRoot.AddComponent<EncounterThreatAdapter>();
            }

            var adapters = moduleRoot.GetComponentsInChildren<EncounterThreatAdapter>(true);
            for (var i = 0; i < adapters.Length; i++)
            {
                adapters[i].Apply(multipliers);
            }

            return holder;
        }

        /// <summary>
        /// Spawn: applies the room multipliers stored by the module stamp to a newly spawned enemy.
        /// A missing module adapter leaves the enemy at its authored stats.
        /// </summary>
        public static void ApplySpawn(GameObject enemy, EncounterThreatAdapter moduleThreat)
        {
            if (enemy == null)
            {
                return;
            }

            var target = enemy.GetComponent<EncounterThreatAdapter>();
            if (target == null)
            {
                target = enemy.AddComponent<EncounterThreatAdapter>();
            }

            if (moduleThreat == null)
            {
                return;
            }

            target.Apply(moduleThreat.HealthMultiplier, moduleThreat.DamageMultiplier);
        }

        private void CaptureBase()
        {
            if (this.captured)
            {
                return;
            }

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.healthBehaviour == null || this.healthBehaviour.Health == null)
            {
                return;
            }

            this.baseHealth = this.healthBehaviour.Health.Maximum.Base;
            this.captured = true;
        }
    }
}
