using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// One prefab in a formation. Required members are the core and are placed
    /// <see cref="Ratio"/> times before anyone else. The other members repeat in order.
    /// </summary>
    [Serializable]
    public struct FormationMember
    {
        public GameObject Prefab;

        public bool Required;

        [Min(1)]
        public int Ratio;
    }
}
