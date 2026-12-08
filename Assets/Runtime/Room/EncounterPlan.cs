using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// The waves in a fight and how much of the wallet each one may spend.
    /// A wave with <see cref="EncounterWave.SpendRemainder"/> takes whatever is left,
    /// so the last wave can empty the wallet before the clear fills it again.
    /// </summary>
    [CreateAssetMenu(
        fileName = "EncounterPlan",
        menuName = "Action Platformer/Room/Encounter Plan")]
    public sealed class EncounterPlan : ScriptableObject
    {
        [SerializeField]
        private EncounterWave[] waves = Array.Empty<EncounterWave>();

        public int WaveCount => this.waves != null ? this.waves.Length : 0;

        public bool SpendsRemainder(int waveIndex)
        {
            return this.TryWave(waveIndex, out var wave) && wave.SpendRemainder;
        }

        public int CeilingAt(int waveIndex)
        {
            if (!this.TryWave(waveIndex, out var wave) || wave.Budget <= 0)
            {
                return 0;
            }

            return wave.Budget;
        }

        /// <summary>
        /// How much of <paramref name="walletCurrent"/> this wave may spend.
        /// A remainder wave takes the wallet. Any other wave stops at its ceiling.
        /// </summary>
        public int Resolve(int waveIndex, int walletCurrent)
        {
            var available = walletCurrent > 0 ? walletCurrent : 0;
            if (!this.TryWave(waveIndex, out var wave))
            {
                return 0;
            }

            if (wave.SpendRemainder)
            {
                return available;
            }

            var ceiling = wave.Budget > 0 ? wave.Budget : 0;
            return ceiling < available ? ceiling : available;
        }

        private bool TryWave(int waveIndex, out EncounterWave wave)
        {
            if (this.waves == null || waveIndex < 0 || waveIndex >= this.waves.Length)
            {
                wave = default;
                return false;
            }

            wave = this.waves[waveIndex];
            return true;
        }
    }
}
