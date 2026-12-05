namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Host capability for the dash contact-damage relic rule.
    /// </summary>
    public interface IDashContactDamage
    {
        bool IsEnabled { get; }

        float Damage { get; }

        void Enable(float damage);
    }
}
