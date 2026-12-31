using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// The price of one enemy prefab. <see cref="Priority"/> is unused.
    /// </summary>
    [Serializable]
    public struct SpawnTableEntry
    {
        public GameObject Prefab;

        [Min(1)]
        public int Cost;

        public int Priority;
    }
}
