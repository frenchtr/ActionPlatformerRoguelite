namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// Kind of Hand Offerings can earn. Level-up Hands stay pending; Horde, Elite, and Boss Hands
    /// open when the Offering Window is idle.
    /// </summary>
    public enum OfferingHandKind
    {
        LevelUp = 0,
        Elite = 1,
        Boss = 2,
        Horde = 3,
    }
}
