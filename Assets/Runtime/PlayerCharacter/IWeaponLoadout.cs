using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IWeaponLoadout
    {
        IStat Damage { get; }

        bool IsEvolved { get; }

        bool HasVolumeTrade { get; }

        float RecoveryDuration { get; }

        void AddDamageBonus(float amount);

        void Evolve(float damageBonus);

        /// <summary>
        /// Halves primary-attack recovery and weapon damage for the rest of the run (APR-86).
        /// Idempotent.
        /// </summary>
        void EnableVolumeTrade();

        void Reset();
    }
}
