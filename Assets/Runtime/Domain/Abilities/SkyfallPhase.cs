namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Readable stages of a Skyfall cast, from vanishing to the held landing.
    /// </summary>
    public enum SkyfallPhase
    {
        Idle = 0,
        Leap = 1,
        Aim = 2,
        Plunge = 3,
        Land = 4,
    }
}
