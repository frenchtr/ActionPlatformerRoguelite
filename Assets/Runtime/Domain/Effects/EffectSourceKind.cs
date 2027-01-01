namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// What kind of object caused an effect. Boons, abilities, weapons, and
    /// conditions are the settled source kinds.
    /// </summary>
    public enum EffectSourceKind
    {
        None = 0,
        Boon = 1,
        Ability = 2,
        Weapon = 3,
        Condition = 4,
    }
}
