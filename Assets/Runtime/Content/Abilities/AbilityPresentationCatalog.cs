using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Abilities
{
    /// <summary>
    /// Loads authored Ability presentation assets. Gameplay code does not read this catalog.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Ability Presentation Catalog",
        menuName = "Action Platformer/Ability/Ability Presentation Catalog")]
    public sealed class AbilityPresentationCatalog : ScriptableObject
    {
        public const string ResourceName = "Ability Presentation Catalog";

        [SerializeField]
        private AbilityPresentation[] presentations = System.Array.Empty<AbilityPresentation>();

        public AbilityPresentation[] Presentations =>
            this.presentations ?? System.Array.Empty<AbilityPresentation>();
    }
}
