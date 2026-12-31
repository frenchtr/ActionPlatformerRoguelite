using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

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
