using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Runs
{
    [CreateAssetMenu(
        fileName = "RunSequence",
        menuName = "Action Platformer/Run/Encounter Chain Definition")]
    public sealed class EncounterChainDefinition : ScriptableObject, ISerializationCallbackReceiver, IRunSequenceSource
    {
        [SerializeField]
        private EncounterChainEntry[] entries = System.Array.Empty<EncounterChainEntry>();

        public int Count => this.entries != null ? this.entries.Length : 0;

        public EncounterChainEntry GetEntry(int index)
        {
            if (this.entries == null || index < 0 || index >= this.entries.Length)
            {
                return default;
            }

            return this.entries[index];
        }

        /// <summary>Editor / agent tooling: replace the full chain list.</summary>
        public void SetEntries(EncounterChainEntry[] newEntries)
        {
            this.entries = newEntries ?? System.Array.Empty<EncounterChainEntry>();
        }

        /// <summary>Patch a single chain slot (e.g. Crossroads commit of the next combat room).</summary>
        public bool TrySetEntry(int index, EncounterChainEntry entry)
        {
            if (this.entries == null || index < 0 || index >= this.entries.Length)
            {
                return false;
            }

            this.entries[index] = entry;
            return true;
        }

        public void OnBeforeSerialize()
        {
            this.MigrateEntries();
        }

        public void OnAfterDeserialize()
        {
            this.MigrateEntries();
        }

        private void MigrateEntries()
        {
            if (this.entries == null)
            {
                return;
            }

            for (var i = 0; i < this.entries.Length; i++)
            {
                this.entries[i] = this.entries[i].Migrated();
            }
        }
    }
}
