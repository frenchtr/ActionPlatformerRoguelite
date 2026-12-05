using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IWeaponLoadout
    {
        IStat Damage { get; }

        bool IsEvolved { get; }

        void AddDamageBonus(float amount);

        void Evolve(float damageBonus);

        void Reset();
    }
}
