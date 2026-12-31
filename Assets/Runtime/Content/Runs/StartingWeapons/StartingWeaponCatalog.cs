using System;
using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons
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
