using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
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
