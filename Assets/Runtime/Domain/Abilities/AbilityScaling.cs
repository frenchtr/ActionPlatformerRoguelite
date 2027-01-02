using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Per-Ability ratios and flats. The Ability reads current Attack Power and
    /// Ability Power when it acts. Radius uses authored size plus Ability Radius.
    /// Ability Power does not raise radius. Height stays authored.
    /// </summary>
    public sealed class AbilityScaling : MonoBehaviour
    {
        [SerializeField]
        private float attackPowerRatio;

        [SerializeField]
        private float abilityPowerRatio = 1f;

        [SerializeField]
        private float flat;

        [SerializeField]
        [Tooltip("How much of the Ability Radius delta from its base is added to authored radius.")]
        private float abilityRadiusRatio = 1f;

        [SerializeField]
        [Tooltip("Ability Power radius ratio. Settled at 0: Ability Power does not affect radius.")]
        private float abilityPowerRadiusRatio;

        [SerializeField]
        [Tooltip("Ability Power ratio for a scaled count. Only Flickering Waltz uses a non-zero value.")]
        private float abilityPowerCountRatio;

        [SerializeField]
        private float countFlat;

        public float AttackPowerRatio
        {
            get => this.attackPowerRatio;
            set => this.attackPowerRatio = value;
        }

        public float AbilityPowerRatio
        {
            get => this.abilityPowerRatio;
            set => this.abilityPowerRatio = value;
        }

        public float Flat
        {
            get => this.flat;
            set => this.flat = value;
        }

        public float AbilityRadiusRatio
        {
            get => this.abilityRadiusRatio;
            set => this.abilityRadiusRatio = value;
        }

        public float AbilityPowerRadiusRatio
        {
            get => this.abilityPowerRadiusRatio;
            set => this.abilityPowerRadiusRatio = value;
        }

        public float AbilityPowerCountRatio
        {
            get => this.abilityPowerCountRatio;
            set => this.abilityPowerCountRatio = value;
        }

        public float CountFlat
        {
            get => this.countFlat;
            set => this.countFlat = value;
        }

        public static AbilityScaling Find(Component host)
        {
            if (host == null)
            {
                return null;
            }

            return host.GetComponent<AbilityScaling>()
                ?? host.GetComponentInParent<AbilityScaling>();
        }

        public bool TryResolveDamage(GameObject owner, out float damage)
        {
            damage = 0f;
            if (!TryReadPowers(owner, out var attackPower, out var abilityPower))
            {
                return false;
            }

            damage = AbilityScalingMath.ResolveDamage(
                attackPower,
                abilityPower,
                this.attackPowerRatio,
                this.abilityPowerRatio,
                this.flat);
            return true;
        }

        public float ResolveRadius(GameObject owner, float authoredRadius)
        {
            if (!TryReadRadius(owner, out var abilityRadius, out var abilityRadiusBase, out var abilityPower))
            {
                return Mathf.Max(0f, authoredRadius);
            }

            return AbilityScalingMath.ResolveRadius(
                authoredRadius,
                abilityRadius,
                abilityRadiusBase,
                this.abilityRadiusRatio,
                abilityPower,
                this.abilityPowerRadiusRatio);
        }

        public int ResolveCount(GameObject owner, int baseCount)
        {
            if (!TryReadPowers(owner, out _, out var abilityPower))
            {
                return Mathf.Max(1, baseCount);
            }

            return AbilityScalingMath.ResolveCount(
                baseCount,
                abilityPower,
                this.abilityPowerCountRatio,
                this.countFlat);
        }

        public static bool TryReadPowers(GameObject owner, out float attackPower, out float abilityPower)
        {
            attackPower = 0f;
            abilityPower = 0f;
            var stats = ResolveStats(owner);
            if (stats?.AttackPower == null || stats.AbilityPower == null)
            {
                return false;
            }

            attackPower = stats.AttackPower.Value;
            abilityPower = stats.AbilityPower.Value;
            return true;
        }

        private static bool TryReadRadius(
            GameObject owner,
            out float abilityRadius,
            out float abilityRadiusBase,
            out float abilityPower)
        {
            abilityRadius = 0f;
            abilityRadiusBase = 0f;
            abilityPower = 0f;
            var stats = ResolveStats(owner);
            if (stats?.AbilityRadius == null || stats.AbilityPower == null)
            {
                return false;
            }

            abilityRadius = stats.AbilityRadius.Value;
            abilityRadiusBase = stats.AbilityRadius.Base;
            abilityPower = stats.AbilityPower.Value;
            return true;
        }

        private static IPlayerStats ResolveStats(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            var stats = owner.GetComponent<IPlayerStats>()
                ?? owner.GetComponentInParent<IPlayerStats>();
            if (stats != null)
            {
                return stats;
            }

            var graph = owner.GetComponent<PlayerStatGraphBehaviour>()
                ?? owner.GetComponentInParent<PlayerStatGraphBehaviour>();
            return graph;
        }
    }
}
