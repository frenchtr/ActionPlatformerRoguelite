namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Host capability for the mana-barrier relic. While enabled, incoming damage
    /// spends mana before health.
    /// </summary>
    public interface IManaBarrier
    {
        bool IsEnabled { get; }

        void Enable();

        void Disable();
    }
}
