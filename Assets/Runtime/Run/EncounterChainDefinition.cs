using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [CreateAssetMenu(
        fileName = "EncounterChainDefinition",
        menuName = "Action Platformer/Run/Encounter Chain Definition")]
    public sealed class EncounterChainDefinition : ScriptableObject
    {
        [SerializeField]
        private EncounterChainEntry[] entries = Array.Empty<EncounterChainEntry>();

        public IReadOnlyList<EncounterChainEntry> Entries => this.entries;

        public int Count => this.entries?.Length ?? 0;

        public EncounterChainEntry GetEntry(int index)
        {
            if (this.entries == null || index < 0 || index >= this.entries.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return this.entries[index];
        }

        public void SetEntries(EncounterChainEntry[] nextEntries)
        {
            this.entries = nextEntries ?? Array.Empty<EncounterChainEntry>();
        }
    }
}
