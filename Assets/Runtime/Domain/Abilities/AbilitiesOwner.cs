using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Abilities owner over the equipped Ability on a body.
    /// </summary>
    public sealed class AbilitiesOwner : IAbilities
    {
        private readonly IAbilityLoadout loadout;

        public AbilitiesOwner(IAbilityLoadout loadout)
        {
            this.loadout = loadout;
        }

        public IAbilityLoadout Loadout => this.loadout;

        public IAbilityCooldown Cooldown => this.loadout != null ? this.loadout.Cooldown : null;

        public static IAbilities FromRoot(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            var loadout = root.GetComponent<IAbilityLoadout>()
                ?? root.GetComponentInChildren<IAbilityLoadout>(true);
            return loadout != null ? new AbilitiesOwner(loadout) : null;
        }
    }
}
