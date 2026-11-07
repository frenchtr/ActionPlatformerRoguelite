using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [CreateAssetMenu(
        fileName = "StarterKit",
        menuName = "Action Platformer/Run/Starter Kit")]
    public sealed class StarterKitDefinition : ScriptableObject
    {
        [SerializeField]
        private string weaponId = "starter_weapon";

        [SerializeField]
        private string abilityId = "starter_ability";

        public string WeaponId => this.weaponId;

        public string AbilityId => this.abilityId;
    }
}
