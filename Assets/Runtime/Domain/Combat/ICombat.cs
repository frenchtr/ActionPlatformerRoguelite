using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat
{
    /// <summary>
    /// Combat owner. Damage, defense, and feel.
    /// </summary>
    public interface ICombat
    {
        void ApplyDamage(IHasHealth target, IDamageSource source, float amount, IDamageType type);
    }
}
