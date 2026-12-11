using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IWeaponLoadout
    {
        IStat Damage { get; }

        bool IsEvolved { get; }

        void AddDamageBonus(float amount);

        void Evolve(float damageBonus);

        void ReduceRecoveryDuration(float amount);

        void ReduceWindupDuration(float amount);

        void AddActiveDuration(float amount);

        void AddHitboxSize(float additive);

        void AddForwardReach(float amount);

        void AddRiposteMultiplier(float amount);

        void Reset();
    }
}
