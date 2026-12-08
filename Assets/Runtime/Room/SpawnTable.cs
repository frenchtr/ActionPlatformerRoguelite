using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Enemies a wave can buy. Each row is a prefab, its cost, and its priority.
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
