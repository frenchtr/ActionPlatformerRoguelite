using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    [Serializable]
    public struct WaveDefinition
    {
        [Min(1)]
        public int Count;

        [Min(0f)]
        public float DelayBeforeSpawn;
    }
}
