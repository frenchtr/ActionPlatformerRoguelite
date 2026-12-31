using TravisRFrench.ActionPlatformerRoguelite.Domain.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    /// <summary>
    /// Vitals owner over a body. Health, Mana, and Sustain stay in Vitals.
    /// </summary>
    public sealed class VitalsOwner : IVitals
    {
        private readonly HealthBehaviour health;
        private readonly ManaBehaviour mana;

        public VitalsOwner(HealthBehaviour health, ManaBehaviour mana = null)
        {
            this.health = health;
            this.mana = mana;
        }

        public IHealth Health => this.health != null ? this.health.Health : null;

        public IMana Mana => this.mana != null ? this.mana.Mana : null;

        public void ResetForNewRun()
        {
            this.health?.Health?.Reset();
            this.mana?.Mana?.Reset();
        }

        public static IVitals FromPlayer(IPlayer player)
        {
            var root = player != null ? player.Root : null;
            return FromRoot(root);
        }

        public static IVitals FromRoot(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            var health = root.GetComponent<HealthBehaviour>()
                ?? root.GetComponentInChildren<HealthBehaviour>(true);
            var mana = root.GetComponent<ManaBehaviour>()
                ?? root.GetComponentInChildren<ManaBehaviour>(true);
            return health != null ? new VitalsOwner(health, mana) : null;
        }
    }
}
