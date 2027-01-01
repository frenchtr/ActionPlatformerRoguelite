using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Authored fixed damage a card can read after the damage type layer.
    /// </summary>
    public interface IFixedDamageCard
    {
        float Magnitude { get; }

        IDamageType DamageType { get; }

        float CardValue { get; }
    }
}
