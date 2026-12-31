using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons
{
    public enum StartingWeaponAttack
    {
        Melee = 0,
        Bow = 1,
    }

    [CreateAssetMenu(
        fileName = "StartingWeapon",
        menuName = "Action Platformer/Run/Starting Weapon")]
    public sealed class StartingWeaponDefinition : ScriptableObject
    {
        [SerializeField]
        private string id = "shortsword";

        [SerializeField]
        private string displayName;

        [SerializeField]
        [TextArea]
        private string description;

        [SerializeField]
        private GameObject prefab;

        [SerializeField]
        private StartingWeaponAttack attack = StartingWeaponAttack.Melee;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.Id : this.displayName;

        public string Description => this.description ?? string.Empty;

        public GameObject Prefab => this.prefab;

        public StartingWeaponAttack Attack => this.attack;
    }
}
