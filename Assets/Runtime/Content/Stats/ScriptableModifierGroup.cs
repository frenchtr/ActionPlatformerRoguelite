using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Stats
{
    /// <summary>
    /// Humble ScriptableObject key for a modifier group. Forwards serialized priority only.
    /// </summary>
    [CreateAssetMenu(
        fileName = "ModifierGroup",
        menuName = "Action Platformer/Stats/Modifier Group")]
    public sealed class ScriptableModifierGroup : ScriptableObject, IModifierGroup
    {
        [SerializeField]
        private string displayName;
        [SerializeField]
        private int priority;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.name : this.displayName;

        public int Priority => this.priority;
    }
}
