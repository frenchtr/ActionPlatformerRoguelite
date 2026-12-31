using System;
using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Room
{
    /// <summary>
    /// Price catalog for enemy prefabs. A room does not pick from this list;
    /// its formations do, and each prefab has one cost.
    /// </summary>
    [CreateAssetMenu(
        fileName = "SpawnTable",
        menuName = "Action Platformer/Room/Spawn Table")]
    public sealed class SpawnTable : ScriptableObject
    {
        [SerializeField]
        private SpawnTableEntry[] entries = Array.Empty<SpawnTableEntry>();

        public IReadOnlyList<SpawnTableEntry> Entries =>
            this.entries ?? Array.Empty<SpawnTableEntry>();
    }
}
