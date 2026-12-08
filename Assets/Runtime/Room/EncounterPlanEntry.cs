using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// One enemy the encounter planner can buy. Higher <see cref="Priority"/> is spent first.
    /// Elite rooms lift prefabs that carry an elite marker above every authored priority.
    /// </summary>
    [Serializable]
    public struct EncounterPlanEntry
    {
        public GameObject Prefab;

        [Min(1)]
        public int Cost;

        public int Priority;
    }
}
