using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// One wave after the budget has been spent: how many enemies, and which prefab each one is.
    /// </summary>
    [Serializable]
    public struct WaveDefinition
    {
        [Min(0)]
        public int Count;

        public GameObject[] Prefabs;
    }
}
