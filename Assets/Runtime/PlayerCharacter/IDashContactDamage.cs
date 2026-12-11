namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Host capability for the dash contact-damage relic rule.
    /// Pass-through during dash is baseline movement; this only enables damage.
    /// </summary>
    public interface IDashContactDamage
    {
        bool IsEnabled { get; }

        float Damage { get; }

        void Enable(float damage);

        void AddDamage(float amount);

        void Disable();
    }
}
