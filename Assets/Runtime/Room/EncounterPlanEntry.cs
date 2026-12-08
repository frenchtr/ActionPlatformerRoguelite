using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// One enemy the encounter planner can buy. Guaranteed entries are reserved
    /// only when the director asks for guarantees; they are never random filler.
    /// </summary>
    [Serializable]
    public struct EncounterPlanEntry
    {
        public GameObject Prefab;

        [Min(1)]
        public int Cost;

        public bool GuaranteeSpawn;
    }
}
