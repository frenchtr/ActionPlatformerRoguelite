using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Abilities
{
    /// <summary>
    /// Authored Ability card text with live value bindings. Gameplay code does not read this asset.
    /// </summary>
    [CreateAssetMenu(
        fileName = "AbilityPresentation",
        menuName = "Action Platformer/Ability/Ability Presentation")]
    public sealed class AbilityPresentation : ScriptableObject
    {
        [SerializeField]
        private string abilityId;

        [SerializeField]
        [TextArea]
        private string description;

        [SerializeField]
        private CardValueBinding[] bindings = System.Array.Empty<CardValueBinding>();

        [SerializeField]
        private float authoredRadius;

        [SerializeField]
        private int baseCount;

        public string AbilityId => this.abilityId ?? string.Empty;

        public string Description => this.description ?? string.Empty;

        public IReadOnlyList<CardValueBinding> Bindings =>
            this.bindings ?? System.Array.Empty<CardValueBinding>();

        public float AuthoredRadius => this.authoredRadius;

        public int BaseCount => this.baseCount;

        public AbilityScaling FindScaling(SignatureAbilityCatalog catalog)
        {
            if (catalog == null || !catalog.TryGet(this.abilityId, out var entry) || entry.AbilityPrefab == null)
            {
                return null;
            }

            return AbilityScaling.Find(entry.AbilityPrefab.transform);
        }
    }
}
