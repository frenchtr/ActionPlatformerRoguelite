using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [CreateAssetMenu(
        fileName = "StartingWeapon",
        menuName = "Action Platformer/Run/Starting Weapon")]
    public sealed class StartingWeaponDefinition : ScriptableObject
    {
        [SerializeField]
        private string id = "starter_weapon";

        [SerializeField]
        private string displayName;

        [SerializeField]
        [TextArea]
        private string description;

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.Id : this.displayName;

        public string Description => this.description ?? string.Empty;
    }
}
