using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [CreateAssetMenu(
        fileName = "EncounterChain",
        menuName = "Action Platformer/Run/Encounter Chain Definition")]
    public sealed class EncounterChainDefinition : ScriptableObject, ISerializationCallbackReceiver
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
