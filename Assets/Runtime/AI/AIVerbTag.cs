using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Open, asset-defined identifier for an AI verb slot. Entities declare capability
    /// by owning an enabled <see cref="IAIVerb"/> whose <see cref="IAIVerb.VerbTag"/> matches this tag.
    /// </summary>
    [CreateAssetMenu(fileName = "NewVerbTag", menuName = "AI/Verb Tag")]
    public sealed class AIVerbTag : ScriptableObject
    {
        [SerializeField]
        private string id = string.Empty;

        [SerializeField]
        private string displayName = string.Empty;

        [SerializeField]
        private Color defaultTelegraphColor = new(1f, 0.35f, 0.25f, 1f);

        public string Id => string.IsNullOrEmpty(this.id) ? this.name : this.id;

        public string DisplayName => string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public Color DefaultTelegraphColor => this.defaultTelegraphColor;

        public void Configure(string verbId, string verbDisplayName, Color telegraphColor)
        {
            this.id = verbId ?? string.Empty;
            this.displayName = verbDisplayName ?? string.Empty;
            this.defaultTelegraphColor = telegraphColor;
        }
    }
}
