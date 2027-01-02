using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    [Serializable]
    public sealed class SignatureAbilityEntry
    {
        [SerializeField]
        private string id;

        [SerializeField]
        private string displayName;

        [SerializeField]
        private string description;

        [SerializeField]
        private GameObject abilityPrefab;

        [SerializeField]
        private Sprite icon;

        [SerializeField]
        private Sprite stageTwoIcon;

        public string Id => this.id;

        public string DisplayName =>
            string.IsNullOrEmpty(this.displayName) ? this.id : this.displayName;

        public string Description => this.description ?? string.Empty;

        public GameObject AbilityPrefab => this.abilityPrefab;

        public Sprite Icon => this.icon;

        /// <summary>Stage 2 HUD icon. Empty uses <see cref="Icon"/>.</summary>
        public Sprite StageTwoIcon => this.stageTwoIcon != null ? this.stageTwoIcon : this.icon;

        public Sprite IconForStage(int stage)
        {
            return stage >= 2 ? this.StageTwoIcon : this.icon;
        }
    }

    /// <summary>
    /// Every Ability Home can list. Adding a prefab here is what makes it equippable.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Signature Ability Catalog",
        menuName = "Action Platformer/Ability/Signature Ability Catalog")]
    public sealed class SignatureAbilityCatalog : ScriptableObject
    {
        [SerializeField]
        private SignatureAbilityEntry[] entries = Array.Empty<SignatureAbilityEntry>();

        public IReadOnlyList<SignatureAbilityEntry> Entries =>
            this.entries ?? Array.Empty<SignatureAbilityEntry>();

        public bool TryGet(string abilityId, out SignatureAbilityEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(abilityId) || this.entries == null)
            {
                return false;
            }

            for (var i = 0; i < this.entries.Length; i++)
            {
                var candidate = this.entries[i];
                if (candidate == null || !string.Equals(candidate.Id, abilityId, StringComparison.Ordinal))
                {
                    continue;
                }

                entry = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Known catalog ids pass through. Empty, unknown, and retired ids resolve to the default Loadout Ability.
        /// </summary>
        public string ResolveId(string abilityId)
        {
            if (this.TryGet(abilityId, out _))
            {
                return abilityId;
            }

            if (this.TryGet(SignatureAbilityIds.Default, out _))
            {
                return SignatureAbilityIds.Default;
            }

            var entries = this.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry != null && !string.IsNullOrEmpty(entry.Id))
                {
                    return entry.Id;
                }
            }

            return SignatureAbilityIds.Default;
        }
    }
}
