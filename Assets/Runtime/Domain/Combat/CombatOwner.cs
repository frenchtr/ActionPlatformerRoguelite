using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat
{
    /// <summary>
    /// Combat owner. Damage, defense, and feel.
    /// </summary>
    public sealed class CombatOwner : ICombat
    {
        public static readonly CombatOwner Shared = new();

        public void ApplyDamage(IHasHealth target, IDamageSource source, float amount, IDamageType type)
        {
            target?.Health?.TakeDamage(source, amount, type);
        }
    }
}
