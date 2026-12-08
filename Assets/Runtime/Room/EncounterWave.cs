using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// How much of the shared wallet one wave may spend.
    /// <see cref="SpendRemainder"/> takes whatever is still in the wallet.
    /// </summary>
    [Serializable]
    public struct EncounterWave
    {
        [Min(0)]
        public int Budget;

        public bool SpendRemainder;
    }
}
