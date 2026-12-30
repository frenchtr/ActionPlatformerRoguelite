using System;
using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons
{
    [CreateAssetMenu(
        fileName = "StartingWeaponCatalog",
        menuName = "Action Platformer/Run/Starting Weapon Catalog")]
    public sealed class StartingWeaponCatalog : ScriptableObject
    {
        [SerializeField]
        private StartingWeaponDefinition[] weapons = Array.Empty<StartingWeaponDefinition>();

        public IReadOnlyList<StartingWeaponDefinition> Weapons =>
            this.weapons ?? Array.Empty<StartingWeaponDefinition>();
    }
}
