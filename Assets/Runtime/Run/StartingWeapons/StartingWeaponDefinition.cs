using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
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

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.Id : this.displayName;

        public string Description => this.description ?? string.Empty;

        public GameObject Prefab => this.prefab;
    }
}
