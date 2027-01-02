using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Loads authored boon presentation assets. Gameplay code does not read this catalog.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Boon Presentation Catalog",
        menuName = "Action Platformer/Boons/Boon Presentation Catalog")]
    public sealed class BoonPresentationCatalog : ScriptableObject
    {
        public const string ResourceName = "Boon Presentation Catalog";

        [SerializeField]
        private BoonPresentation[] presentations = System.Array.Empty<BoonPresentation>();

        public BoonPresentation[] Presentations =>
            this.presentations ?? System.Array.Empty<BoonPresentation>();
    }
}
